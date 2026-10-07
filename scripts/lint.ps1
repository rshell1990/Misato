$ErrorActionPreference = "Stop"

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$projectFile = Join-Path $projectRoot "Assembly-CSharp.csproj"
$sourceRoot = Join-Path $projectRoot "Assets\Script"
$dotnetCommand = Get-Command "dotnet" -ErrorAction SilentlyContinue
$dotnetPath = if ($dotnetCommand) {
    $dotnetCommand.Source
}
else {
    Join-Path $env:ProgramFiles "dotnet\dotnet.exe"
}

if (-not (Test-Path $projectFile)) {
    throw "Unity project file not found: $projectFile. Open the project in Unity to generate it."
}

if (-not (Test-Path $dotnetPath)) {
    throw ".NET SDK not found. Install the .NET SDK or add dotnet to PATH."
}

$sourceFiles = @(
    Get-ChildItem -Path $sourceRoot -Filter "*.cs" -File -Recurse |
        ForEach-Object { $_.FullName.Substring($projectRoot.Length + 1) }
)

if ($sourceFiles.Count -eq 0) {
    throw "No C# source files found under $sourceRoot."
}

foreach ($format in @("whitespace", "analyzers")) {
    $arguments = @(
        "format"
        $format
        $projectFile
        "--verify-no-changes"
        "--no-restore"
        "--include"
    ) + $sourceFiles

    & $dotnetPath @arguments
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
