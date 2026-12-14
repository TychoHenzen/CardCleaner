[CmdletBinding()]
param(
    [Parameter()]
    [string]$GodotBinary = $env:GODOT_BIN,

    # The pull-request tier: every suite but the Daily ones (a class tagged [TestCategory("Daily")]), which run once
    # a day on master. Without it every suite runs.
    [Parameter()]
    [switch]$SkipDaily,

    # Seconds without new GdUnit output before Godot counts as stalled. Healthy suites print a line every few
    # seconds and the slowest single cases take about 3 s; the upper bound keeps a typo from disabling the watchdog.
    # The runner fixture uses a few seconds, mostly on its own clock (-ClockFile); real runs keep the default.
    [Parameter()]
    [ValidateRange(2, 3600)]
    [int]$StallSeconds = 180,

    # How many times one run may restart Godot on the unfinished suites after a stall or a crash. More than a
    # handful means the run is not converging, so the bound stops a broken run from looping for hours.
    [Parameter()]
    [ValidateRange(0, 10)]
    [int]$MaxResumes = 3,

    # Run only these suite files (res:// paths of [TestSuite] files) instead of the Unit or full set.
    [Parameter()]
    [string[]]$Suite = @(),

    # Report and log folder, relative to the repository root and inside reports/. CI uses the default.
    [Parameter()]
    [string]$ReportDirectory = 'reports\ci',

    # Import even when no file the import reads changed since the last import here, for example after the imported
    # files were damaged by hand.
    [Parameter()]
    [switch]$ForceImport,

    # For the runner fixture only: a file whose last write time is the runner's clock, so the fixture decides when time
    # passes and its results do not depend on how fast the machine is. Real runs leave it empty and measure real time.
    [Parameter()]
    [string]$ClockFile = ''
)

$ErrorActionPreference = 'Stop'

# Runs on Windows PowerShell 5.1 (local) and PowerShell 7 (CI). PowerShell 5.1 has no backtick-e escape for
# the ESC character, so ESC is written as [char]27 below, and it has no Split-Path -LeafBase.
# Output growth is checked this often: a quarter of the stall timeout, at most 5 s. The wait returns as soon as the
# process exits, so a short run pays no part of it.
$PollMilliseconds = [Math]::Min(5000, $StallSeconds * 250)
# One line per interruption lands in this file of the report folder (see the marker below).
$InterruptionMarkerName = 'interruptions.txt'
# After taskkill, wait this long for the killed tree to exit and release its log files.
$KillWaitMilliseconds = 15000
# Attempts, one second apart, to read a log the killed tree may still hold open.
$ReadRetries = 10
# Exit codes gdUnit returns itself (GdUnitTestSessionRunner.gd). Any other exit code from an attempt that wrote no
# results report is a Godot crash, for example the Windows NTSTATUS 0xC000001D (illegal instruction).
$GdUnitExitCodes = @(0, 100, 101, 103, 104, 105)
$AnsiEscape = [regex]::new([string][char]27 + '\[[0-9;]*m')
$SuiteStartPattern = [regex]::new('^\s*Run Test Suite: (?<suite>res://\S+)')
$StatisticsPattern = [regex]::new(
    '^\s*Statistics: (?<cases>\d+) test cases \| (?<errors>\d+) errors \| (?<failures>\d+) failures' +
    '(?:.*\| (?<orphans>\d+) orphans)?')
# Only GdUnit's own result shapes: a test's PASSED/FAILED line and a suite's Statistics line. Tests print their
# own lines too (for example "Atlas Mapping Statistics:"), which must not be reported as results.
$ResultLinePattern = [regex]::new('^\s*res://\S+ > .+ (PASSED|FAILED)\b|^\s*Statistics: \d+ test cases')
# A test's own result line, which names the test, and the orphan-node report that gdUnit prints for a test that leaves
# nodes behind.
# ASSUMPTION: gdUnit4.api prints a test's result line before its orphan report; only the names rest on this.
$TestLinePattern = [regex]::new('^\s*(?<test>res://\S+ > .+?) (PASSED|FAILED)\b')
$OrphanPattern = [regex]::new('^\s*Detected <(?<nodes>\d+)> orphan nodes')
# The heading of a suite's own reports, such as an orphan report for [Before]: gdUnit prints them after the last test,
# and its "Report:" lands on the same line.
$SuiteFinalizePattern = [regex]::new('^\s*\S+ > finalize\(\)(\s+Report:)?\s*$')
# Suite detection, shared with Tests/TestSuiteNamingTest.cs. Test-RunGdUnit.ps1 fails when either copy changes alone.
$SuiteAttributePattern = '^\s*\[(?:GdUnit4\.)?TestSuite(?:Attribute)?(?:\(\s*\))?\]'
# Comments and literals, in the same alternation order as the C# pattern. Known gaps: strings nested in an interpolation
# hole, and #if false blocks.
$CodeNoisePattern =
    '//[^\n]*|/\*[\s\S]*?\*/|("{3,})[\s\S]*?\1|@\$?"(?:[^"]|"")*"|"(?:[^"\\\n]|\\.)*"|''(?:[^''\\\n]|\\.)+'''
# The Daily tag, matched after comments are blanked. Shared with Tests/TestSuiteNamingTest.cs like the two above.
$DailyCategoryPattern = '\[TestCategory\("Daily"\)\]'
# An MSBuild error line, which dotnet build writes to stdout: "<origin>: error <code>: <text>", or "error :" with no
# code. MSBuild writes "error" in lower case, and the match is case-sensitive.
$BuildErrorPattern = [regex]::new(':\s*error(\s+[A-Za-z]+[0-9]+)?\s*:')
# A failed build's message names at most this many distinct error lines. The first ones name the cause.
$BuildErrorLineCount = 10
# The environment variable that tells Tests/UserDataSandboxTest.cs which folder the runner gave Godot as its user data
# folder. The test holds the same name.
$UserDataVariable = 'CARDCLEANER_GDUNIT_USERDATA'

function Resolve-GodotConsole {
    param([string]$Binary)

    $path = (Get-Item -LiteralPath $Binary).FullName
    $name = [IO.Path]::GetFileNameWithoutExtension($path)
    $console = Join-Path (Split-Path -Parent $path) "${name}_console.exe"
    if ((Test-Path -LiteralPath $console -PathType Leaf) -and $path -ne $console) {
        return (Get-Item -LiteralPath $console).FullName
    }
    return $path
}

function ConvertTo-ResPath {
    param([string]$RepositoryRoot, [string]$Path)

    return 'res://' + $Path.Substring($RepositoryRoot.Length).TrimStart('\').Replace('\', '/')
}

# Blanks every comment and literal to spaces, keeping newlines, so only code can match a suite attribute. With
# -KeepStrings only comments are blanked, so string literals such as the "Daily" in [TestCategory("Daily")] survive.
function Remove-CodeNoise {
    param([string]$Source, [switch]$KeepStrings)

    # ASSUMPTION: PowerShell 7, which runs this in CI, converts these scriptblocks to MatchEvaluator as 5.1 does.
    $blankAll = [System.Text.RegularExpressions.MatchEvaluator] {
        param($match)
        return ($match.Value -replace '[^\r\n]', ' ')
    }
    $blankComments = [System.Text.RegularExpressions.MatchEvaluator] {
        param($match)
        if ($match.Value.StartsWith('//') -or $match.Value.StartsWith('/*')) {
            return ($match.Value -replace '[^\r\n]', ' ')
        }
        return $match.Value
    }
    $evaluator = if ($KeepStrings) { $blankComments } else { $blankAll }
    return [regex]::Replace($Source, $CodeNoisePattern, $evaluator)
}

# Suite files gdUnit is expected to run: a suite attribute at the start of a code line, in any spelling that
# TestSuiteNamingTest accepts. Comments and literals are blanked first, so a suite named only inside them
# is not expected.
function Get-ExpectedSuites {
    param([string]$RepositoryRoot)

    $suiteLine = [regex]::new($SuiteAttributePattern, [System.Text.RegularExpressions.RegexOptions]::Multiline)
    $files = Get-ChildItem -LiteralPath (Join-Path $RepositoryRoot 'Tests') -Filter '*.cs' -File -Recurse |
        Where-Object { $suiteLine.IsMatch((Remove-CodeNoise -Source ([IO.File]::ReadAllText($_.FullName)))) }
    return @($files | ForEach-Object { ConvertTo-ResPath -RepositoryRoot $RepositoryRoot -Path $_.FullName } | Sort-Object)
}

# The suites among these res:// paths whose class is tagged [TestCategory("Daily")]. Only comments are blanked: the
# "Daily" literal must survive, and a commented-out category must not count. TestSuiteNamingTest keeps the tag on the
# suite class, so a file is Daily as a whole or not at all.
function Get-DailySuites {
    param([string]$RepositoryRoot, [string[]]$Suites)

    $dailyCategory = [regex]::new($DailyCategoryPattern)
    return @($Suites | Where-Object {
        $file = Join-Path $RepositoryRoot ($_.Substring('res://'.Length) -replace '/', '\')
        $dailyCategory.IsMatch((Remove-CodeNoise -Source ([IO.File]::ReadAllText($file)) -KeepStrings))
    })
}

# Pure log reading: which suites started, which finished (printed Statistics), their error and failure totals.
function Read-SuiteProgress {
    param([string]$LogText)

    $progress = [pscustomobject]@{
        Started = New-Object System.Collections.Generic.List[string]
        Finished = New-Object System.Collections.Generic.List[string]
        Results = New-Object System.Collections.Generic.List[object]
        Leaks = New-Object System.Collections.Generic.List[object]
        Errors = 0
        Failures = 0
        LastResultLine = '<none>'
    }
    $current = $null
    # What an orphan report belongs to: the test the log last named, or the suite before its first test line and again
    # under its finalize heading.
    $test = $null
    foreach ($line in ($AnsiEscape.Replace($LogText, '') -split "`r?`n")) {
        $start = $SuiteStartPattern.Match($line)
        if ($start.Success) {
            $current = $start.Groups['suite'].Value
            $test = $current
            $progress.Started.Add($current)
            continue
        }
        $testLine = $TestLinePattern.Match($line)
        if ($testLine.Success) {
            $test = $testLine.Groups['test'].Value
        }
        elseif ($SuiteFinalizePattern.IsMatch($line)) {
            $test = $current
        }
        $orphan = $OrphanPattern.Match($line)
        if ($orphan.Success) {
            $progress.Leaks.Add([pscustomobject]@{ Test = $test; Nodes = [int]$orphan.Groups['nodes'].Value })
        }
        if ($ResultLinePattern.IsMatch($line)) {
            $progress.LastResultLine = $line.Trim()
        }
        $statistics = $StatisticsPattern.Match($line)
        if ($statistics.Success -and $null -ne $current) {
            $progress.Finished.Add($current)
            $progress.Results.Add([pscustomobject]@{
                Suite = $current
                Cases = [int]$statistics.Groups['cases'].Value
                Errors = [int]$statistics.Groups['errors'].Value
                Failures = [int]$statistics.Groups['failures'].Value
                Orphans = [int]$statistics.Groups['orphans'].Value
            })
            $progress.Errors += [int]$statistics.Groups['errors'].Value
            $progress.Failures += [int]$statistics.Groups['failures'].Value
            $current = $null
        }
    }
    return $progress
}

function Get-ParentResPath {
    param([string]$ResPath)

    return $ResPath.Substring(0, $ResPath.LastIndexOf('/'))
}

function Test-AllPending {
    param([string]$Directory, [string[]]$AllSuites, $PendingSet)

    foreach ($suite in $AllSuites) {
        if ($suite.StartsWith("$Directory/", [StringComparison]::OrdinalIgnoreCase) -and -not $PendingSet.Contains($suite)) {
            return $false
        }
    }
    return $true
}

# Shortest -a list for a resume, so the command line stays far below the Windows limit as the suite grows:
# the highest directory whose suites are all unfinished, otherwise the single suite file.
function Get-ResumeTargets {
    param([string[]]$Pending, [string[]]$AllSuites)

    $pendingSet = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    foreach ($suite in $Pending) {
        [void]$pendingSet.Add($suite)
    }
    $targets = New-Object System.Collections.Generic.List[string]
    foreach ($suite in $Pending) {
        $target = $suite
        $directory = Get-ParentResPath -ResPath $suite
        while ($directory -ne 'res://Tests' -and (Test-AllPending -Directory $directory -AllSuites $AllSuites -PendingSet $pendingSet)) {
            $target = $directory
            $directory = Get-ParentResPath -ResPath $directory
        }
        if (-not $targets.Contains($target)) {
            $targets.Add($target)
        }
    }
    return , $targets.ToArray()
}

# The suite GdUnit was running when it was interrupted, or $null when that came between suites or before the first.
function Get-UnfinishedSuite {
    param($Progress)

    if ($Progress.Started.Count -eq 0) {
        return $null
    }
    $last = $Progress.Started[$Progress.Started.Count - 1]
    if ($Progress.Finished.Contains($last)) {
        return $null
    }
    return $last
}

function Get-InterruptionPoint {
    param($Progress)

    $unfinished = Get-UnfinishedSuite -Progress $Progress
    if ($null -ne $unfinished) {
        return "in $unfinished"
    }
    if ($Progress.Finished.Count -gt 0) {
        return "after $($Progress.Finished[$Progress.Finished.Count - 1])"
    }
    return 'before the first suite'
}

# Kills Godot's whole process tree and confirms the root process is gone, so a resume never overlaps a survivor.
function Stop-ProcessTree {
    param([System.Diagnostics.Process]$Process)

    $ErrorActionPreference = 'Continue'
    & taskkill.exe /PID $Process.Id /T /F *> $null
    $taskkillExit = $LASTEXITCODE
    if (-not $Process.WaitForExit($KillWaitMilliseconds)) {
        throw "Could not stop Godot (PID $($Process.Id)); taskkill exit code $taskkillExit"
    }
}

# A just-killed Godot can still hold its log open for a moment, so read with shared access and retry briefly.
function Read-SharedText {
    param([string]$Path)

    for ($try = 1; ; $try++) {
        try {
            $stream = [IO.File]::Open($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]'ReadWrite, Delete')
            try {
                return (New-Object IO.StreamReader($stream)).ReadToEnd()
            }
            finally {
                $stream.Dispose()
            }
        }
        catch {
            if ($try -ge $ReadRetries) {
                throw
            }
            Start-Sleep -Seconds 1
        }
    }
}

# The clock the stall watchdog and the phase times read, in seconds; only the difference between two readings means
# anything.
function Get-ClockSeconds {
    if ($ClockFile) {
        return [IO.File]::GetLastWriteTimeUtc($ClockFile).Ticks / [TimeSpan]::TicksPerSecond
    }
    return [Diagnostics.Stopwatch]::GetTimestamp() / [Diagnostics.Stopwatch]::Frequency
}

# Starts Godot and waits for it, killing the whole process tree once its stdout stops growing for $StallSeconds.
function Invoke-GodotWatched {
    param(
        [string]$GodotPath, [string[]]$Arguments, [string]$WorkingDirectory, [string]$StdoutPath, [string]$StderrPath,
        [string]$UserDataRoot = ''
    )

    # Start-Process hands the child this process's environment, so the two variables are set only around the start and
    # put back at once: the build, the import and the rest of this script keep the real APPDATA.
    $savedAppData = $env:APPDATA
    $savedVariable = [Environment]::GetEnvironmentVariable($UserDataVariable)
    try {
        if ($UserDataRoot) {
            $env:APPDATA = $UserDataRoot
            [Environment]::SetEnvironmentVariable($UserDataVariable, $UserDataRoot)
        }
        $process = Start-Process -WindowStyle Hidden -FilePath $GodotPath -ArgumentList $Arguments `
            -WorkingDirectory $WorkingDirectory -RedirectStandardOutput $StdoutPath -RedirectStandardError $StderrPath `
            -PassThru
    }
    finally {
        $env:APPDATA = $savedAppData
        [Environment]::SetEnvironmentVariable($UserDataVariable, $savedVariable)
    }
    $null = $process.Handle # keeps ExitCode readable after exit
    $lastLength = -1
    $quietSince = Get-ClockSeconds
    while (-not $process.WaitForExit($PollMilliseconds)) {
        $length = (Get-Item -LiteralPath $StdoutPath).Length
        if ($length -ne $lastLength) {
            $lastLength = $length
            $quietSince = Get-ClockSeconds
        }
        elseif ((Get-ClockSeconds) - $quietSince -ge $StallSeconds) {
            Stop-ProcessTree -Process $process
            return [pscustomobject]@{ Stalled = $true; ExitCode = $null }
        }
    }
    $process.WaitForExit()
    return [pscustomobject]@{ Stalled = $false; ExitCode = $process.ExitCode }
}

# Process.ExitCode is a signed Int32, so a Windows NTSTATUS such as 0xC000001D arrives negative. Int32.ToString('X8')
# prints its two's-complement bits, which is the form Windows shows.
function Format-ExitCode {
    param([int]$ExitCode)

    return '0x' + $ExitCode.ToString('X8')
}

# Reports written at or after $Since. A crashed attempt writes none, so this tells a crash from a clean exit.
function Get-ReportsSince {
    param([string]$ReportRoot, [datetime]$Since)

    return @(Get-ChildItem -LiteralPath $ReportRoot -Filter results.xml -File -Recurse |
        Where-Object { $_.LastWriteTimeUtc -ge $Since })
}

# Why an attempt ended before Godot exited on its own, or $null when it did. A stall is the watchdog's kill. A crash is
# an exit code gdUnit does not return, from an attempt that wrote no report. Only reports from that attempt count.
function Get-Interruption {
    param($Run, [string]$ReportRoot, [datetime]$AttemptStartedAt)

    if ($Run.Stalled) {
        return [pscustomobject]@{ Kind = 'stall'; Exit = $null }
    }
    if ($GdUnitExitCodes -contains $Run.ExitCode) {
        return $null
    }
    if (@(Get-ReportsSince -ReportRoot $ReportRoot -Since $AttemptStartedAt).Count -gt 0) {
        return $null
    }
    $exitHex = Format-ExitCode -ExitCode $Run.ExitCode
    return [pscustomobject]@{ Kind = 'crash'; Exit = $exitHex }
}

# Words one interruption for every message the runner prints about it. Kind alone picks the wording, so no call site
# branches on Kind or Text to build a sentence. $Point says where it happened: "in <suite>", "after <suite>" or
# "before the first suite". $Earlier is the interruption already recorded for $Suite, when there is one, and the repeat
# sentence names both causes. It builds the text and returns it with the cause fields; the caller decides whether to
# warn, throw or record.
function Format-Interruption {
    param($Cause, [string]$Point, [string]$LastResult, $Earlier = $null, [string]$Suite = '')

    if ($Cause.Kind -eq 'stall') {
        $label = 'stall'
        $verb = 'stalled'
        $detail = "no output for $StallSeconds s"
        $resumeVerb = 'stalled'
    }
    else {
        $label = "crash $($Cause.Exit)"
        $verb = 'crashed'
        $detail = "exit $($Cause.Exit), no results report"
        $resumeVerb = "crashed (exit $($Cause.Exit))"
    }
    $repeat = $null
    if ($null -ne $Earlier) {
        if ($Earlier.Kind -eq 'stall' -and $Cause.Kind -eq 'stall') {
            $repeat = "GdUnit stalled twice in $Suite"
        }
        else {
            $repeat = "GdUnit was interrupted twice in $Suite ($($Earlier.Label), then $label)"
        }
    }
    return [pscustomobject]@{
        Kind = $Cause.Kind
        Label = $label
        Point = $Point
        Entry = "$label $Point"
        Warning = "GdUnit $verb $Point ($detail). Last result: $LastResult"
        ResumeVerb = $resumeVerb
        Repeat = $repeat
    }
}

# The closing line of a run that passed after interruptions. A run with only stalls keeps its original wording; once a
# crash is involved, one line names every cause.
function Format-InterruptionSummary {
    param($Interruptions)

    # Not @($Interruptions): Windows PowerShell 5.1 throws "Argument types do not match" when it wraps a List[object].
    $count = $Interruptions.Count
    $crashes = @($Interruptions | Where-Object { $_.Kind -eq 'crash' })
    if ($crashes.Count -eq 0) {
        $points = @($Interruptions | ForEach-Object { $_.Point })
        return "GdUnit passed after $count stall(s): " + ($points -join '; ')
    }
    $entries = @($Interruptions | ForEach-Object { $_.Entry })
    return "GdUnit passed after $count interruption(s): " + ($entries -join '; ')
}

# Text from a report on one line: each line trimmed, empty ones dropped, the rest joined with one space, and cut after
# 300 characters.
function Join-ReportText {
    param([string]$Text)

    $lines = @($Text -split "`r?`n" | ForEach-Object { $_.Trim() } | Where-Object { $_.Length -gt 0 })
    $joined = $lines -join ' '
    if ($joined.Length -gt 300) { $joined = $joined.Substring(0, 300) + '...' }
    return $joined
}

# gdUnit writes a failure's or error's location into its message attribute ("FAILED: res://...:32") and the reason
# into its text, so a FAILED line prints the reason first and the location after it in brackets.
function Format-ProblemMessage {
    param([System.Xml.XmlElement]$Problem)

    $reason = Join-ReportText -Text $Problem.InnerText
    $location = Join-ReportText -Text $Problem.GetAttribute('message')
    if ($reason.Length -gt 0 -and $location.Length -gt 0) { return "$reason ($location)" }
    if ($reason.Length -gt 0) { return $reason }
    if ($location.Length -gt 0) { return $location }
    return '<no message>'
}

function Read-ReportTotals {
    param([string]$ReportRoot, [datetime]$Since)

    $reports = @(Get-ReportsSince -ReportRoot $ReportRoot -Since $Since)
    $totals = [pscustomobject]@{ Files = $reports.Count; Errors = 0; Failures = 0; FailedCases = New-Object System.Collections.Generic.List[object] }
    foreach ($report in $reports) {
        try {
            [xml]$xml = Get-Content -LiteralPath $report.FullName -Raw
        }
        catch {
            throw "GdUnit report is not valid XML: $($report.FullName)"
        }
        if ($null -eq $xml.testsuites) {
            throw "GdUnit report has no testsuites root: $($report.FullName)"
        }
        $totals.Failures += @($xml.SelectNodes('//failure')).Count
        $totals.Errors += @($xml.SelectNodes('//error')).Count
        foreach ($case in @($xml.SelectNodes('//testcase[failure or error]'))) {
            $suiteName = $case.GetAttribute('classname')
            if ([string]::IsNullOrWhiteSpace($suiteName)) { $suiteName = $case.ParentNode.GetAttribute('name') }
            foreach ($problem in @($case.SelectNodes('failure | error'))) {
                $message = Format-ProblemMessage -Problem $problem
                $totals.FailedCases.Add([pscustomobject]@{
                        Suite = $suiteName; Case = $case.GetAttribute('name'); Message = $message
                    })
            }
        }
    }
    return $totals
}

# Orphan nodes are nodes a test or a suite hook left outside the tree. gdUnit prints a report for them, counts them in
# the suite's Statistics line and exits with 101, and any one of the three fails the run: the leaks are printed, and
# the run never passes on a green report alone. Every attempt counts, so a report printed by an interrupted attempt
# fails a resumed run even when that suite never reached its Statistics line there.
function Assert-NoOrphans {
    param($SuiteResults, $Leaks, $ExitCode, [string]$ReportRoot)

    $leaking = @($SuiteResults | Where-Object { $_.Orphans -gt 0 })
    if ($ExitCode -ne 101 -and $leaking.Count -eq 0 -and $Leaks.Count -eq 0) {
        return
    }
    # Not @($Leaks): Windows PowerShell 5.1 throws "Argument types do not match" when it wraps a List[object].
    foreach ($leak in $Leaks) {
        Write-Host "ORPHANS $($leak.Test): $($leak.Nodes) node(s)"
    }
    foreach ($suite in $leaking) {
        Write-Host "ORPHANS $($suite.Suite): $($suite.Orphans) node(s) in the whole suite"
    }
    throw "GdUnit run is not green: orphan nodes were left behind, reports under $ReportRoot. A test whose action " +
        'queues a free ends with await BoundedWait.ForQueuedFrees(), see docs/TESTING.md.'
}

# Every attempt log of this run (godot.stdout.log, godot.resume<n>.stdout.log), in attempt order. Other godot*.log files
# in the folder are ignored: they are leftovers from direct runs with stale numbers.
function Get-GateLines {
    param([string[]]$StdoutPaths)

    $lines = New-Object System.Collections.Generic.List[string]
    foreach ($path in $StdoutPaths) {
        foreach ($line in ($AnsiEscape.Replace((Read-SharedText -Path $path), '') -split "`r?`n")) {
            if ($line.Contains('dependency gate: ') -and -not $lines.Contains($line.Trim())) {
                $lines.Add($line.Trim())
            }
        }
    }
    return @($lines.ToArray())
}

# The text a failed build's message carries after its exit code. dotnet build writes its errors to stdout, each once
# where it happens and again in its closing summary, so the first distinct error lines name the cause. Without an error
# line (a dotnet host that stopped before MSBuild ran) the last 40 lines of stdout stand in. The last 40 lines of
# stderr follow in both cases.
function Format-BuildFailure {
    param([string[]]$StdoutLines, [string[]]$StderrLines)

    $named = New-Object System.Collections.Generic.List[string]
    foreach ($line in $StdoutLines) {
        $text = $line.Trim()
        $isNewError = $BuildErrorPattern.IsMatch($text) -and -not $named.Contains($text)
        if ($isNewError -and $named.Count -lt $BuildErrorLineCount) {
            $named.Add($text)
        }
    }
    if ($named.Count -eq 0) {
        $named.AddRange([string[]]@($StdoutLines | Select-Object -Last 40))
    }
    $named.AddRange([string[]]@($StderrLines | Select-Object -Last 40))
    $shown = @($named | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    if ($shown.Count -eq 0) {
        return 'the build printed nothing to stdout or stderr'
    }
    return $shown -join [Environment]::NewLine
}

# Prints how long one phase of the run took, in whole seconds, on a line of its own: Build, Import (the check whether to
# import, plus the import when it runs) and Suite (every Godot test attempt). CLAUDE.md's pull-request tier budget is
# the Suite time line. Whole seconds print no decimal separator, so the line reads the same in every culture.
function Write-PhaseTime {
    param([string]$Phase, [double]$StartedAt)

    $seconds = [int][Math]::Round((Get-ClockSeconds) - $StartedAt)
    Write-Host "$Phase time: $seconds s"
}

function Invoke-Build {
    param([string]$RepositoryRoot, [string]$ReportRoot)

    $stdout = Join-Path $ReportRoot 'dotnet-debug.stdout.log'
    $stderr = Join-Path $ReportRoot 'dotnet-debug.stderr.log'
    # PATH can hold more than one dotnet.exe; take the first, as the shell would.
    $dotnet = (Get-Command dotnet -CommandType Application | Select-Object -First 1).Source
    $arguments = @('build', 'CardCleaner.csproj', '--configuration', 'Debug', '--no-restore')
    # Not -Wait: that also waits for every process the build leaves running, such as an MSBuild node kept for reuse,
    # until its idle timeout. Only dotnet itself is waited on, as Invoke-GodotWatched waits on Godot.
    $build = Start-Process -WindowStyle Hidden -FilePath $dotnet -ArgumentList $arguments -WorkingDirectory $RepositoryRoot -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru
    $null = $build.Handle # keeps ExitCode readable after exit
    $build.WaitForExit()
    if ($build.ExitCode -ne 0) {
        # A missing log reads as no lines. Each is cast to an array, so an empty log is an empty list, never $null.
        $stdoutLines = [string[]]@(Get-Content -LiteralPath $stdout -ErrorAction SilentlyContinue)
        $stderrLines = [string[]]@(Get-Content -LiteralPath $stderr -ErrorAction SilentlyContinue)
        $cause = Format-BuildFailure -StdoutLines $stdoutLines -StderrLines $stderrLines
        throw "Godot test solution build failed with exit code $($build.ExitCode): $cause"
    }
}

# A silent import is stopped by the watchdog and tried once more, as a stalled suite is resumed: a loaded machine can be
# silent for the whole stall limit while it converts files, and Godot keeps what the first try imported, so the retry
# has less left to do. The retry writes its own logs, the first try's stay as they were, and the stall is added to the
# interruption marker so CI keeps the logs of a run whose retry passed. A second silent stretch fails the run.
function Invoke-Import {
    param([string]$GodotPath, [string]$RepositoryRoot, [string]$ReportRoot)

    $stdout = Join-Path $ReportRoot 'godot-import.stdout.log'
    $stderr = Join-Path $ReportRoot 'godot-import.stderr.log'
    $arguments = @('--headless', '--editor', '--recovery-mode', '--import', '--path', '.', '--quit')
    $import = Invoke-GodotWatched -GodotPath $GodotPath -Arguments $arguments -WorkingDirectory $RepositoryRoot -StdoutPath $stdout -StderrPath $stderr
    if ($import.Stalled) {
        $firstLogs = "$(Split-Path -Leaf $stdout), $(Split-Path -Leaf $stderr)"
        Write-Warning "Godot project import stalled (no output for $StallSeconds s); trying it once more (logs of the first try: $firstLogs)"
        $marker = Join-Path $ReportRoot $InterruptionMarkerName
        [IO.File]::AppendAllText($marker, "import stall (logs: $firstLogs)" + [Environment]::NewLine)
        $stdout = Join-Path $ReportRoot 'godot-import.retry.stdout.log'
        $stderr = Join-Path $ReportRoot 'godot-import.retry.stderr.log'
        $import = Invoke-GodotWatched -GodotPath $GodotPath -Arguments $arguments -WorkingDirectory $RepositoryRoot -StdoutPath $stdout -StderrPath $stderr
    }
    if ($import.Stalled) {
        throw "Godot project import stalled (no output for $StallSeconds s) again on the retry; see $stdout"
    }
    if ($import.ExitCode -ne 0) {
        $tail = if (Test-Path -LiteralPath $stderr) { (Get-Content -LiteralPath $stderr -Tail 40) -join [Environment]::NewLine } else { '<missing>' }
        throw "Godot project import failed with exit code $($import.ExitCode): $tail"
    }
}

# What an import reads: every file Godot's filesystem scan sees, with its size and write time, and the Godot executable.
# Like the scan, the walk skips names that start with '.' and folders that hold a .gdignore (reports/ has one, so the
# logs this runner writes never count).
# ASSUMPTION: an import reads no C# source or Markdown. On Godot 4.7.1 (--recovery-mode) an import after a .cs body
# edit, and one after removing a [GlobalClass] attribute, changed nothing a test run reads: not the class cache, not
# .godot/imported, not a .uid sidecar. So those files count by path alone: a new or deleted script still imports.
function Get-ImportInputs {
    param([string]$RepositoryRoot, [string]$GodotPath)

    $root = [IO.Path]::GetFullPath($RepositoryRoot).TrimEnd([char[]]@('\', '/'))
    $godot = New-Object IO.FileInfo $GodotPath
    $entries = New-Object System.Collections.Generic.List[string]
    $entries.Add('godot|' + $godot.FullName + '|' + $godot.Length + '|' + $godot.LastWriteTimeUtc.Ticks)
    $pending = New-Object System.Collections.Generic.Stack[IO.DirectoryInfo]
    $pending.Push((New-Object IO.DirectoryInfo $root))
    while ($pending.Count -gt 0) {
        foreach ($item in $pending.Pop().GetFileSystemInfos()) {
            if ($item.Name.StartsWith('.')) {
                continue
            }
            $relative = $item.FullName.Substring($root.Length + 1)
            if ($item -is [IO.DirectoryInfo]) {
                if (-not [IO.File]::Exists([IO.Path]::Combine($item.FullName, '.gdignore'))) {
                    $pending.Push($item)
                }
            }
            elseif ($item.Extension -eq '.cs' -or $item.Extension -eq '.md') {
                $entries.Add($relative)
            }
            else {
                $entries.Add($relative + '|' + $item.Length + '|' + $item.LastWriteTimeUtc.Ticks)
            }
        }
    }
    $sorted = $entries.ToArray()
    [Array]::Sort($sorted, [StringComparer]::Ordinal)
    return , $sorted
}

function Get-ImportStamp {
    param([string[]]$Inputs)

    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $bytes = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($Inputs -join "`n"))
    }
    finally {
        $sha.Dispose()
    }
    return ([BitConverter]::ToString($bytes) -replace '-', '').ToLowerInvariant()
}

# True when the import only added sidecars (a .uid for a new script, a .import for a new asset), so the tree it left
# is the tree it imported. Anything else, such as a file edited while the import ran, keeps the stamp of the tree
# before the import, which costs at most one more import.
function Test-OnlySidecarsAdded {
    param([string[]]$Before, [string[]]$After)

    $beforeSet = [Collections.Generic.HashSet[string]]::new($Before, [StringComparer]::Ordinal)
    $afterSet = [Collections.Generic.HashSet[string]]::new($After, [StringComparer]::Ordinal)
    foreach ($entry in $Before) {
        if (-not $afterSet.Contains($entry)) {
            return $false
        }
    }
    foreach ($entry in $After) {
        $path = $entry.Split('|')[0]
        $sidecar = $path.EndsWith('.uid', [StringComparison]::OrdinalIgnoreCase) -or
            $path.EndsWith('.import', [StringComparison]::OrdinalIgnoreCase)
        if (-not $beforeSet.Contains($entry) -and -not $sidecar) {
            return $false
        }
    }
    return $true
}

# Imports only when a file the import reads changed since the last import that succeeded in this checkout. The stamp
# lives in .godot, so a fresh checkout (every CI run) or a wiped .godot always imports.
function Invoke-ImportWhenChanged {
    param([string]$GodotPath, [string]$RepositoryRoot, [string]$ReportRoot, [bool]$Force)

    $stampPath = Join-Path $RepositoryRoot '.godot\gdunit-import.stamp'
    $before = Get-ImportInputs -RepositoryRoot $RepositoryRoot -GodotPath $GodotPath
    $stamp = Get-ImportStamp -Inputs $before
    $imported = Test-Path -LiteralPath (Join-Path $RepositoryRoot '.godot\imported') -PathType Container
    $previous = ''
    if (Test-Path -LiteralPath $stampPath -PathType Leaf) {
        $previous = [IO.File]::ReadAllText($stampPath).Trim()
    }
    if (-not $Force -and $imported -and $previous -eq $stamp) {
        Write-Host 'Godot import skipped: no file it reads changed since the last import (-ForceImport imports).'
        return
    }
    $reason = 'files it reads changed since the last import'
    if ($Force) {
        $reason = '-ForceImport'
    }
    elseif ($previous.Length -eq 0 -or -not $imported) {
        $reason = 'no earlier import in this checkout'
    }
    Write-Host "Godot import runs: $reason."
    # A failed import must not leave a stamp that matches the tree it failed on.
    if (Test-Path -LiteralPath $stampPath -PathType Leaf) {
        Remove-Item -LiteralPath $stampPath -Force
    }
    Invoke-Import -GodotPath $GodotPath -RepositoryRoot $RepositoryRoot -ReportRoot $ReportRoot
    $after = Get-ImportInputs -RepositoryRoot $RepositoryRoot -GodotPath $GodotPath
    if (Test-OnlySidecarsAdded -Before $before -After $after) {
        $stamp = Get-ImportStamp -Inputs $after
    }
    New-Item -ItemType Directory -Path (Split-Path -Parent $stampPath) -Force | Out-Null
    [IO.File]::WriteAllText($stampPath, $stamp)
}

function Remove-StaleAttemptLogs {
    param([string]$ReportRoot)

    $directorySeparator = [IO.Path]::DirectorySeparatorChar
    $alternateSeparator = [IO.Path]::AltDirectorySeparatorChar
    $reportRootPath = [IO.Path]::GetFullPath($ReportRoot).TrimEnd([char[]]@($directorySeparator, $alternateSeparator)) +
        $directorySeparator
    $attemptLogs = @(Get-ChildItem -LiteralPath $ReportRoot -File -Force | Where-Object {
            $_.Name -eq 'godot.stdout.log' -or
            $_.Name -eq 'godot.stderr.log' -or
            $_.Name -like 'godot.resume*.stdout.log' -or
            $_.Name -like 'godot.resume*.stderr.log' -or
            $_.Name -eq 'godot-import.retry.stdout.log' -or
            $_.Name -eq 'godot-import.retry.stderr.log'
        })
    foreach ($attemptLog in $attemptLogs) {
        $target = [IO.Path]::GetFullPath($attemptLog.FullName)
        if (-not $target.StartsWith($reportRootPath, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing to delete attempt log outside $ReportRoot`: $target"
        }
        Remove-Item -LiteralPath $target -Force
    }
}

# Each -ReportDirectory name leaves its own folder directly under reports/, and nothing else removes them, so this
# keeps the newest $Keep folders, the current run's included, and removes the rest. It never touches a file directly
# under reports/ (.gdignore), reports/e2e (the e2e tool prunes its own sessions) or a junction or symbolic link.
function Remove-OldReportFolders {
    param([string]$ReportsRoot, [string]$CurrentFolder, [int]$Keep)

    $directorySeparator = [IO.Path]::DirectorySeparatorChar
    $alternateSeparator = [IO.Path]::AltDirectorySeparatorChar
    $rootPath = [IO.Path]::GetFullPath($ReportsRoot).TrimEnd([char[]]@($directorySeparator, $alternateSeparator))
    # ASSUMPTION: a folder's write time is about when a run last wrote into it, because every run adds a report_<n>
    # folder and attempt logs directly inside its report folder, and that updates the folder's own write time.
    $older = @(Get-ChildItem -LiteralPath $rootPath -Directory -Force | Where-Object {
            $_.Name -ne 'e2e' -and $_.Name -ne $CurrentFolder -and
            -not ($_.Attributes -band [IO.FileAttributes]::ReparsePoint)
        } | Sort-Object LastWriteTimeUtc -Descending | Select-Object -Skip ([Math]::Max(0, $Keep - 1)))
    foreach ($folder in $older) {
        $target = [IO.Path]::GetFullPath($folder.FullName)
        $parent = [IO.Path]::GetDirectoryName($target)
        if (-not [string]::Equals($parent, $rootPath, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing to delete report folder outside $rootPath`: $target"
        }
        # Report folders hold paths longer than 260 characters, which Remove-Item reaches only through \\?\. Remove-Item
        # deletes a junction inside the folder as a link and leaves what it points at (Test-RunGdUnit.ps1 checks it).
        $longTarget = if ($target -match '^[A-Za-z]:\\') { '\\?\' + $target } else { $target }
        try {
            Remove-Item -LiteralPath $longTarget -Recurse -Force -ErrorAction Stop
            Write-Host "Removed old report folder: reports/$($folder.Name)"
        } catch {
            Write-Warning "Could not remove old report folder $target`: $($_.Exception.Message)"
        }
    }
}

# Godot's user:// is %APPDATA%\Godot\app_userdata\<project name>, the folder the game itself saves to, so a test that
# composes the shop would read and rewrite the player's save slots and settings. Every test attempt therefore runs with
# APPDATA pointed at this folder, which sits in the report folder as the e2e driver's does
# (reports/e2e/<session>/appdata) and is emptied at the start of each run, so a suite sees what CI's fresh runner shows
# it: no save. A resume attempt of the same run reuses it. It is the only folder this function removes: the leaf is the
# literal name below, it is a direct child of the report folder, and a link is refused.
function Reset-UserDataSandbox {
    param([string]$ReportRoot)

    $directorySeparator = [IO.Path]::DirectorySeparatorChar
    $alternateSeparator = [IO.Path]::AltDirectorySeparatorChar
    $rootPath = [IO.Path]::GetFullPath($ReportRoot).TrimEnd([char[]]@($directorySeparator, $alternateSeparator))
    $sandbox = Join-Path $rootPath 'userdata'
    if (Test-Path -LiteralPath $sandbox) {
        $item = Get-Item -LiteralPath $sandbox -Force
        $parent = [IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($item.FullName))
        $isLink = [bool]($item.Attributes -band [IO.FileAttributes]::ReparsePoint)
        if (-not $item.PSIsContainer -or $isLink -or $item.Name -ne 'userdata' -or
            -not [string]::Equals($parent, $rootPath, [StringComparison]::OrdinalIgnoreCase)) {
            throw ('Refusing to remove the user data folder, which is not a plain folder directly under ' +
                "$rootPath`: $($item.FullName)")
        }
        # Paths under it can pass 260 characters, which Remove-Item reaches only through \\?\.
        $longTarget = if ($item.FullName -match '^[A-Za-z]:\\') { '\\?\' + $item.FullName } else { $item.FullName }
        Remove-Item -LiteralPath $longTarget -Recurse -Force -ErrorAction Stop
    }
    New-Item -ItemType Directory -Path $sandbox -Force | Out-Null
    return $sandbox
}

if ([string]::IsNullOrWhiteSpace($GodotBinary)) {
    throw 'Godot executable is required. Pass -GodotBinary or set GODOT_BIN.'
}
if (-not (Test-Path -LiteralPath $GodotBinary -PathType Leaf)) {
    throw "Godot executable was not found: $GodotBinary"
}

$godotPath = Resolve-GodotConsole -Binary $GodotBinary
$repositoryRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path
$reportRelative = ($ReportDirectory -replace '/', '\').Trim('\')
$reportSegments = @($reportRelative -split '\\')
if ([IO.Path]::IsPathRooted($ReportDirectory) -or $reportSegments -contains '..' -or $reportSegments -contains '.' -or
    $reportSegments.Count -lt 2 -or $reportSegments[0] -ne 'reports') {
    throw "-ReportDirectory must be a relative folder below reports/ without '..': $ReportDirectory"
}
# powershell -File passes a comma-joined -Suite list as one string, so each value may name several suites.
$Suite = @($Suite | ForEach-Object { $_ -split ',' })
if ($SkipDaily -and $Suite.Count -gt 0) {
    throw '-Suite and -SkipDaily cannot be combined; -Suite already names the suites to run.'
}
$reportRoot = Join-Path $repositoryRoot $reportRelative
New-Item -ItemType Directory -Path $reportRoot -Force | Out-Null
# One line per interruption. CI uploads reports/ci whenever this file exists, so a run that resumes to green still
# keeps the logs of the attempt that crashed or stalled.
$interruptionMarker = Join-Path $reportRoot $InterruptionMarkerName
# ASSUMPTION: a marker in reports/ci comes from an earlier run in this checkout (CI starts from a fresh checkout), so
# it is removed here; otherwise a clean local rerun would still look interrupted. Only this one file is removed.
if (Test-Path -LiteralPath $interruptionMarker -PathType Leaf) {
    Remove-Item -LiteralPath $interruptionMarker -Force
}
Remove-StaleAttemptLogs -ReportRoot $reportRoot
Write-Host "Using Godot executable: $godotPath"

$allSuites = Get-ExpectedSuites -RepositoryRoot $repositoryRoot
# A blank -Suite value must fail here, not fall through to the full set below.
if (@($Suite | Where-Object { $_.Trim().Length -eq 0 }).Count -gt 0) {
    throw 'Empty -Suite value; a suite is a res:// path of a [TestSuite] file, for example res://Tests/Architecture/DependencyGateTest.cs'
}
$requested = @($Suite | ForEach-Object { $_.Trim() } | Where-Object { $_.Length -gt 0 })
$unknown = @($requested | Where-Object { $allSuites -notcontains $_ })
if ($unknown.Count -gt 0) {
    throw "Unknown -Suite value(s): $($unknown -join ', '); a suite is a res:// path of a [TestSuite] file, for example res://Tests/Architecture/DependencyGateTest.cs"
}
# Daily suites are skipped by name on every attempt, so a resume that compacts to a folder still leaves them out.
$skipped = @(if ($SkipDaily) { Get-DailySuites -RepositoryRoot $repositoryRoot -Suites $allSuites })
$expected = if ($requested.Count -gt 0) { @($requested | Sort-Object -Unique) } else { @($allSuites | Where-Object { $skipped -notcontains $_ }) }
# A run of the whole set says what it does with the Daily suites. A -Suite run names its own suites, so it says nothing.
if ($SkipDaily) {
    Write-Host "Skipping $($skipped.Count) Daily suite(s): $($skipped -join ' ')"
}
elseif ($requested.Count -eq 0) {
    $included = @(Get-DailySuites -RepositoryRoot $repositoryRoot -Suites $expected)
    Write-Host "Including $($included.Count) Daily suite(s): $($included -join ' ')"
}
if ($expected.Count -eq 0) {
    throw 'GdUnit found no [TestSuite] files to run.'
}
# After every argument check, so a mistyped -Suite removes nothing.
Remove-OldReportFolders -ReportsRoot (Join-Path $repositoryRoot 'reports') -CurrentFolder $reportSegments[1] -Keep 10

$buildStarted = Get-ClockSeconds
Invoke-Build -RepositoryRoot $repositoryRoot -ReportRoot $reportRoot
Write-PhaseTime -Phase 'Build' -StartedAt $buildStarted
$importStarted = Get-ClockSeconds
Invoke-ImportWhenChanged -GodotPath $godotPath -RepositoryRoot $repositoryRoot -ReportRoot $reportRoot `
    -Force $ForceImport.IsPresent
Write-PhaseTime -Phase 'Import' -StartedAt $importStarted
# Every test attempt keeps its user:// here (see Reset-UserDataSandbox); the import above ran with the real environment.
$userDataRoot = Reset-UserDataSandbox -ReportRoot $reportRoot
Write-Host ("Godot user data for the tests: $userDataRoot " +
    "(APPDATA and $UserDataVariable point there; the player's own user folder is not used)")

# Without -rc, gdUnit keeps the newest 20 report_<n> folders in the report folder and removes older ones (6.2.3 cleans
# a relative -rd folder correctly). One run writes at most MaxResumes + 1 of them, 11 at the limit, so the cleanup
# never removes a report of the current run.
$baseArguments = @(
    '--headless', '--path', '.', '-s', 'res://addons/gdUnit4/bin/GdUnitCmdTool.gd', '-c', '--ignoreHeadlessMode',
    '-rd', ($reportRelative -replace '\\', '/')
)
$finished = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
$interruptions = New-Object System.Collections.Generic.List[object]
# Suite -> the first interruption's formatted record, so a second interruption in the same suite fails the run.
$causeMapType = 'System.Collections.Generic.Dictionary[string,object]'
$interruptedSuites = New-Object $causeMapType ([StringComparer]::OrdinalIgnoreCase)
$lastFinished = 'none'
$lastInterruption = $null
$errors = 0
$failures = 0
$runStartedAt = [DateTime]::UtcNow
$finalExitCode = $null
# A full or -SkipDaily run starts from the Tests folder, -Suite names its suite files, and a resume names its compact
# targets.
$targets = if ($requested.Count -gt 0) { $expected } else { @('res://Tests') }
$suiteResults = New-Object System.Collections.Generic.List[object]
$leaks = New-Object System.Collections.Generic.List[object]
$attemptLogs = New-Object System.Collections.Generic.List[string]

# The suite time counts every Godot test attempt: Godot's start, suite discovery, the suites, and the stall wait before
# a resume. finally prints it even when an interruption fails the run inside the loop.
$suiteStarted = Get-ClockSeconds
try {
    for ($attempt = 0; ; $attempt++) {
        $suffix = if ($attempt -eq 0) { '' } else { ".resume$attempt" }
        $stdoutPath = Join-Path $reportRoot "godot$suffix.stdout.log"
        $attemptLogs.Add($stdoutPath)
        $stderrPath = Join-Path $reportRoot "godot$suffix.stderr.log"
        $suiteArguments = @($targets | ForEach-Object { '-a', $_ }) + @($skipped | ForEach-Object { '-i', $_ })

        $attemptStartedAt = [DateTime]::UtcNow
        $run = Invoke-GodotWatched -GodotPath $godotPath -Arguments ($baseArguments + $suiteArguments) `
            -WorkingDirectory $repositoryRoot -StdoutPath $stdoutPath -StderrPath $stderrPath -UserDataRoot $userDataRoot
        $progress = Read-SuiteProgress -LogText (Read-SharedText -Path $stdoutPath)
        foreach ($suite in $progress.Finished) {
            [void]$finished.Add($suite)
        }
        foreach ($result in $progress.Results) {
            Write-Host "Suite result: $($result.Suite) cases=$($result.Cases) errors=$($result.Errors) failures=$($result.Failures)"
            $suiteResults.Add($result)
        }
        foreach ($leak in $progress.Leaks) {
            $leaks.Add($leak)
        }

        $interruption = Get-Interruption -Run $run -ReportRoot $reportRoot -AttemptStartedAt $attemptStartedAt
        if ($null -eq $interruption) {
            $finalExitCode = $run.ExitCode
            break
        }

        # A killed or crashed Godot normally writes no results.xml (GdUnit writes it when the session shuts down), so the
        # suites it finished are judged from their Statistics lines. A report it did write is still read below; counting a
        # failure from both sources only matters when it is already non-zero.
        $errors += $progress.Errors
        $failures += $progress.Failures
        $point = Get-InterruptionPoint -Progress $progress
        $unfinished = Get-UnfinishedSuite -Progress $progress
        $earlier = $null
        if ($null -ne $unfinished -and $interruptedSuites.ContainsKey($unfinished)) {
            $earlier = $interruptedSuites[$unfinished]
        }
        $formatArgs = @{
            Cause = $interruption
            Point = $point
            LastResult = $progress.LastResultLine
            Earlier = $earlier
            Suite = $unfinished
        }
        $formatted = Format-Interruption @formatArgs
        Write-Warning $formatted.Warning
        $interruptions.Add($formatted)
        # Written before any of the throws below, so the interruption that fails a run is recorded too. [IO.File] writes
        # the same bytes under Windows PowerShell 5.1 and PowerShell 7.
        $markerLine = "$($formatted.Entry) (logs: $(Split-Path -Leaf $stdoutPath), $(Split-Path -Leaf $stderrPath))"
        [IO.File]::AppendAllText($interruptionMarker, $markerLine + [Environment]::NewLine)
        $lastInterruption = $formatted.Entry
        if ($null -ne $formatted.Repeat) {
            throw "$($formatted.Repeat); see $stdoutPath"
        }
        if ($null -ne $unfinished) {
            $interruptedSuites[$unfinished] = $formatted
        }
        # A resume that finishes no suite is not converging, whether it is interrupted in a suite, between suites or at
        # startup.
        if ($attempt -gt 0 -and $progress.Finished.Count -eq 0) {
            throw ("GdUnit $($formatted.ResumeVerb) $point again after resuming, without finishing any suite " +
                "(last finished: $lastFinished); see $stdoutPath")
        }
        if ($progress.Finished.Count -gt 0) {
            $lastFinished = $progress.Finished[$progress.Finished.Count - 1]
        }
        if ($attempt -ge $MaxResumes) {
            $count = $interruptions.Count
            throw "GdUnit was interrupted $count times (limit $MaxResumes resumes); last interruption: $lastInterruption"
        }
        $pending = @($expected | Where-Object { -not $finished.Contains($_) })
        if ($pending.Count -eq 0) {
            break
        }
        $targets = Get-ResumeTargets -Pending $pending -AllSuites $allSuites
        Write-Host "Resuming with $($pending.Count) unfinished suite(s): $($targets -join ' ')"
    }
}
finally {
    Write-PhaseTime -Phase 'Suite' -StartedAt $suiteStarted
}

foreach ($gateLine in (Get-GateLines -StdoutPaths $attemptLogs.ToArray())) {
    Write-Host $gateLine
}
$summaryCases = ($suiteResults | Measure-Object -Property Cases -Sum).Sum
$summaryErrors = ($suiteResults | Measure-Object -Property Errors -Sum).Sum
$summaryFailures = ($suiteResults | Measure-Object -Property Failures -Sum).Sum
Write-Host ("Run summary: suites=$($suiteResults.Count) cases=$([int]$summaryCases) " +
    "errors=$([int]$summaryErrors) failures=$([int]$summaryFailures) attempts=$($attemptLogs.Count)")

# Exit 105 (RETURN_ERROR_SCRIPT_ERRORS_DETECTED) is gdUnit's own answer to script errors found while it discovers the
# suites. It writes no report and a rerun finds the same errors, so the run fails here and is never resumed.
if ($finalExitCode -eq 105) {
    $stdoutTail = (Get-Content -LiteralPath $stdoutPath -Tail 40) -join [Environment]::NewLine
    throw "GdUnit detected script errors while discovering the test suites (exit code 105) and wrote no report under $reportRoot. Fix the script errors in the Godot log and rerun. stdout=$stdoutTail"
}

# Every report written since the run began counts, and at least one is required: a run whose last attempt was
# interrupted after its final suite printed Statistics still has to leave a report before it can pass.
$totals = Read-ReportTotals -ReportRoot $reportRoot -Since $runStartedAt
if ($totals.Files -eq 0) {
    $stdoutTail = (Get-Content -LiteralPath $stdoutPath -Tail 40) -join [Environment]::NewLine
    $exitText = if ($null -eq $finalExitCode) { "interrupted: $lastInterruption" } else { "exit=$finalExitCode" }
    throw "GdUnit did not produce a results.xml report under $reportRoot ($exitText). stdout=$stdoutTail"
}
$errors += $totals.Errors
$failures += $totals.Failures

if ($failures -gt 0 -or $errors -gt 0) {
    foreach ($case in $totals.FailedCases) {
        Write-Host "FAILED $($case.Suite) > $($case.Case): $($case.Message)"
    }
    throw "GdUnit run is not green: failures=$failures, errors=$errors, reports under $reportRoot"
}

$missing = @($expected | Where-Object { -not $finished.Contains($_) })
if ($missing.Count -gt 0) {
    throw "GdUnit never ran $($missing.Count) suite file(s); a class named differently from its file is skipped: $($missing -join ', ')"
}

if ($null -ne $finalExitCode -and @(0, 101) -notcontains $finalExitCode) {
    throw "Godot exited with code $finalExitCode after a green report under $reportRoot"
}
Assert-NoOrphans -SuiteResults $suiteResults -Leaks $leaks -ExitCode $finalExitCode -ReportRoot $reportRoot

if ($interruptions.Count -gt 0) {
    Write-Warning (Format-InterruptionSummary -Interruptions $interruptions)
}
Write-Host "GdUnit passed: $($finished.Count) of $($expected.Count) suite files ran."
