param([string]$ManagedPath)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$output = Join-Path $workspace 'build\ModelTests.exe'
New-Item -ItemType Directory -Path (Split-Path $output) -Force | Out-Null
$managed = if ($ManagedPath) { $ManagedPath } else { 'E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice_Data\Managed' }
$args = @('/nologo','/noconfig','/nostdlib+')
$args += @('mscorlib.dll','System.dll','System.Core.dll','netstandard.dll') | ForEach-Object { "/reference:$(Join-Path $managed $_)" }
$args += "/out:$output", (Join-Path $workspace 'src\Localization.cs'), (Join-Path $workspace 'src\LibraryModel.cs'), (Join-Path $workspace 'src\LevelStats.cs'), (Join-Path $workspace 'src\ReferenceLayout.cs'), (Join-Path $workspace 'src\CardTextLayout.cs'), (Join-Path $workspace 'src\CarouselMotion.cs'), (Join-Path $PSScriptRoot 'ModelTests.cs')
& $compiler @args
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $output
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$modDll = Join-Path $workspace 'build\LFLibrary\LFLibrary.dll'
if (Test-Path -LiteralPath $modDll) {
    $settingsOutput = Join-Path $workspace 'build\SettingsTests.exe'
    & $compiler /nologo "/out:$settingsOutput" (Join-Path $PSScriptRoot 'SettingsTests.cs')
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & $settingsOutput $managed $modDll
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    $descriptionOutput = Join-Path $workspace 'build\DescriptionTests.exe'
    & $compiler /nologo "/out:$descriptionOutput" (Join-Path $PSScriptRoot 'DescriptionTests.cs')
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & $descriptionOutput $managed $modDll
}
exit $LASTEXITCODE
