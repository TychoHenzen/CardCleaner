extends RefCounted
## What an export does with each project file: KEEP it or SKIP it.
## tools/export-check/export-check.mjs keeps the same folder list for the file table of an exported pck.

const KEEP := "keep"
const SKIP := "skip"

## Folders no exported game needs: test code and its fixtures, the in-engine test framework and this plugin. A folder
## name ends with a slash, so a folder that only starts with the same letters is kept.
const SKIPPED_FOLDERS := [
	"res://Tests/",
	"res://UnitTests/",
	"res://addons/gdUnit4/",
	"res://addons/export_guard/",
]


func decide(path: String) -> String:
	for folder in SKIPPED_FOLDERS:
		if path.begins_with(folder):
			return SKIP
	return KEEP
