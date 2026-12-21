$ErrorActionPreference = 'Stop'
# Run from project root with Roslyn and NUnit 3 console on PATH, or set CSC and NUNIT.
$compiler = if ($env:CSC) { $env:CSC } else { 'csc.exe' }
$runner = if ($env:NUNIT) { $env:NUNIT } else { 'nunit3-console.exe' }
$target = '.work/offline'
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item -LiteralPath $env:NUNIT_FRAMEWORK -Destination "$target/nunit.framework.dll"
& $compiler /nologo /target:library /define:CAMPUS_OFFLINE "/out:$target/Rules.Tests.dll" "/r:$target/nunit.framework.dll" Assets/CampusAccessibility/Scripts/Accessibility/AccessibilityEngine.cs Packages/edu.campus.splat/Runtime/PlyReader.cs Assets/CampusAccessibility/Tests/RuleTests.cs
if ($LASTEXITCODE) {throw 'Derleme hatası'}
& $runner "$target/Rules.Tests.dll" --noheader --inprocess "--work=$target" "--result=results.xml"
if ($LASTEXITCODE) {throw 'Test hatası'}
