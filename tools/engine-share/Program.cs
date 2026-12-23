using System;
using System.IO;
using CardCleaner.Tests.Architecture.DependencyGate;

var root = new DirectoryInfo(Directory.GetCurrentDirectory());
while (root != null && !File.Exists(Path.Combine(root.FullName, "project.godot"))) root = root.Parent;
if (root == null)
{
    Console.Error.WriteLine("engine-share: run this inside a checkout; no project.godot here or above");
    return 1;
}

Console.WriteLine(EngineShare.Measure(root.FullName));
return 0;
