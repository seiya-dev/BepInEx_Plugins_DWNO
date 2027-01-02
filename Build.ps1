#Requires -Version 7.2
param(
    [string] $Repository = $PSScriptRoot,
    [string] $Output,
    [switch] $DebugLogs
)
$ErrorActionPreference = 'Stop'
if (!$Output) {
    $Output = Join-Path $Repository $(if ($DebugLogs) { '_DebugBuild' } else { '_ReleaseBuild' })
}
$parseOptions = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default
if ($DebugLogs) {
    $parseOptions = $parseOptions.WithPreprocessorSymbols([string[]]@('DEBUG_LOGS'))
}
$envFile = Join-Path $Repository '.env'
$gamePath = ''
if (Test-Path -LiteralPath $envFile -PathType Leaf) {
    foreach ($line in Get-Content -LiteralPath $envFile) {
        if ($line -match '^\s*GAME_PATH\s*=\s*(.*)$') {
            $gamePath = $Matches[1].Trim()
        }
    }
}

# Read paths literally, including spaces and Windows backslashes.
while ($true) {
    $gamePath = $gamePath.Trim().Trim('"', "'").Trim()
    if ($gamePath) {
        $exe = Join-Path $gamePath 'Digimon World Next Order.exe' -ErrorAction SilentlyContinue
        if ($exe -and (Test-Path -LiteralPath $exe -PathType Leaf)) { break }
        Write-Warning 'Digimon World Next Order.exe was not found in that folder.'
    }
    $gamePath = Read-Host 'Enter the Digimon World Next Order game folder'
    if ($null -eq $gamePath) { throw 'A game folder is required.' }
}
$gamePath = (Resolve-Path -LiteralPath $gamePath).Path
$b = Join-Path $GamePath 'BepInEx'
Add-Type -Path "$b/core/Mono.Cecil.dll"
$files = Get-ChildItem "$b/interop/UnityEngine.*.dll", "$b/interop/Il2Cppmscorlib.dll",
    "$b/interop/Il2CppSystem.dll", "$b/interop/Assembly-CSharp.dll", "$b/interop/Assembly-CSharp-firstpass.dll", "$GamePath/dotnet/*.dll",
    "$b/core/0Harmony.dll", "$b/core/BepInEx.Core.dll", "$b/core/BepInEx.Unity.IL2CPP.dll",
    "$b/core/Il2CppInterop.Runtime.dll"
$refs = foreach ($file in $files) {
    try { [void][Reflection.AssemblyName]::GetAssemblyName($file.FullName) }
    catch [BadImageFormatException] { continue }
    [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($file.FullName)
}
$options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new(
    [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary
).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
$builds = @{}
foreach ($project in Get-ChildItem "$Repository/*/*.csproj" -File) {
    $props = ([xml](Get-Content -LiteralPath $project.FullName -Raw)).Project.PropertyGroup
    $name = $props.AssemblyName
    $version = $props.Version
    if ($name -ne $project.BaseName -or $version -notmatch '^\d+\.\d+\.\d+$') { throw $project.FullName }
    $sources = foreach ($file in Get-ChildItem -LiteralPath $project.DirectoryName -Filter '*.cs' -File -Recurse | Sort-Object FullName) {
        $relative = [IO.Path]::GetRelativePath($project.DirectoryName, $file.FullName)
        if ($relative -match '(^|[\\/])(Backups|bin|obj)[\\/]') { continue }
        [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText(
            (Get-Content -LiteralPath $file.FullName -Raw), $parseOptions, $relative)
    }
    $metadata = @"
[assembly:System.Reflection.AssemblyVersion("$version.0")]
[assembly:System.Reflection.AssemblyFileVersion("$version.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("$version")]
"@
    $trees = @($sources) + [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($metadata)
    $assembly = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create(
        $name, [Microsoft.CodeAnalysis.SyntaxTree[]]$trees,
        [Microsoft.CodeAnalysis.MetadataReference[]]$refs, $options.WithAllowUnsafe($props.AllowUnsafeBlocks -eq 'true'))
    $stream = [IO.MemoryStream]::new()
    try {
        $result = $assembly.Emit($stream)
        if (!$result.Success) { throw "$name $($result.Diagnostics -join [Environment]::NewLine)" }
        $stream.Position = 0
        $dll = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($stream)
        try {
            $plugin = @($dll.MainModule.Types.CustomAttributes | Where-Object { $_.AttributeType.Name -eq 'BepInPlugin' })
            if ($plugin.Count -ne 1 -or $plugin[0].ConstructorArguments[2].Value -ne $version -or
                $dll.Name.Version.ToString() -ne "$version.0") { throw "Version mismatch in $name" }
            $builds.Add("$name-$version.dll", $stream.ToArray())
        } finally { $dll.Dispose() }
    } finally { $stream.Dispose() }
}
if (!$builds.Count) { throw 'No projects found' }
[void][IO.Directory]::CreateDirectory($Output)
foreach ($file in $builds.Keys | Sort-Object) {
    $target = Join-Path $Output $file
    [IO.File]::WriteAllBytes($target, $builds[$file])
    $file
}
