param(
    [string]$GamePath,
    [switch]$Install,
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
$workspace = $PSScriptRoot

if (-not $GamePath -and (Test-Path (Join-Path $workspace 'GamePath.local.txt'))) {
    $GamePath = (Get-Content -LiteralPath (Join-Path $workspace 'GamePath.local.txt') -Raw).Trim()
}
if (-not $GamePath) {
    $steamRoots = @('E:\Steam\Steam', 'C:\Program Files (x86)\Steam')
    if (Test-Path 'HKCU:\Software\Valve\Steam') {
        $steamRoots += (Get-ItemProperty 'HKCU:\Software\Valve\Steam').SteamPath
    }
    foreach ($steamRoot in @($steamRoots)) {
        $vdf = Join-Path $steamRoot 'steamapps\libraryfolders.vdf'
        if (Test-Path $vdf) {
            foreach ($match in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $steamRoots += $match.Groups[1].Value.Replace('\\', '\')
            }
        }
    }
    foreach ($steamRoot in $steamRoots | Select-Object -Unique) {
        $candidate = Join-Path $steamRoot 'steamapps\common\A Dance of Fire and Ice'
        if (Test-Path (Join-Path $candidate 'A Dance of Fire and Ice_Data\Managed\Assembly-CSharp.dll')) {
            $GamePath = $candidate
            break
        }
    }
}
if (-not $GamePath) { throw '找不到游戏目录，请使用 -GamePath 指定。' }
$GamePath = (Resolve-Path -LiteralPath $GamePath).Path
$managed = Join-Path $GamePath 'A Dance of Fire and Ice_Data\Managed'
$umm = Join-Path $managed 'UnityModManager'
foreach ($dependency in @('Assembly-CSharp.dll', 'UnityEngine.UI.dll')) {
    if (-not (Test-Path (Join-Path $managed $dependency))) { throw "缺少游戏依赖 $dependency" }
}
foreach ($dependency in @('UnityModManager.dll', '0Harmony.dll')) {
    if (-not (Test-Path (Join-Path $umm $dependency))) { throw "请先使用 UMM 安装游戏加载器；缺少 $dependency" }
}
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $compiler)) { throw '需要 Windows .NET Framework 4.x C# 编译器。' }
$build = Join-Path $workspace 'build'
$dist = Join-Path $workspace 'dist'
$package = Join-Path $build 'LFLibrary'
if (Test-Path $package) {
    $resolvedPackage = (Resolve-Path -LiteralPath $package).Path
    $resolvedBuild = (Resolve-Path -LiteralPath $build).Path
    if (-not $resolvedPackage.StartsWith($resolvedBuild + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw '构建目录验证失败，停止清理。'
    }
    Remove-Item -LiteralPath $resolvedPackage -Recurse -Force
}
New-Item -ItemType Directory -Path $package, $dist -Force | Out-Null
$references = @('mscorlib.dll','System.dll','System.Core.dll','System.Xml.dll','netstandard.dll',
    'Assembly-CSharp.dll','Assembly-CSharp-firstpass.dll','RDTools.dll','DOTween.dll','DOTweenPro.dll',
    'UnityEngine.dll','UnityEngine.CoreModule.dll','UnityEngine.UI.dll','UnityEngine.UIModule.dll',
    'UnityEngine.TextRenderingModule.dll','UnityEngine.IMGUIModule.dll','UnityEngine.InputLegacyModule.dll',
    'UnityEngine.ImageConversionModule.dll',
    'UnityEngine.AudioModule.dll','UnityEngine.ParticleSystemModule.dll','UnityEngine.Physics2DModule.dll',
    'Unity.TextMeshPro.dll','Facepunch.Steamworks.Win64.dll','UniTask.dll')
$arguments = @('/nologo','/noconfig','/target:library','/optimize+','/debug:pdbonly','/nostdlib+',
    "/out:$package\LFLibrary.dll")
$arguments += $references | ForEach-Object { "/reference:$(Join-Path $managed $_)" }
$arguments += "/reference:$(Join-Path $umm 'UnityModManager.dll')", "/reference:$(Join-Path $umm '0Harmony.dll')"
$arguments += Get-ChildItem -LiteralPath (Join-Path $workspace 'src') -Filter '*.cs' | ForEach-Object { $_.FullName }
# Icon-colour comparison shots are embedded so the mod stays a single-folder drop-in.
$arguments += "/resource:$(Join-Path $workspace 'assets\icon-off.png'),LFLibrary.icon-off.png"
$arguments += "/resource:$(Join-Path $workspace 'assets\icon-on.png'),LFLibrary.icon-on.png"
$arguments += "/resource:$(Join-Path $workspace 'assets\wallpaper-mountain.png'),LFLibrary.wallpaper-mountain.png"
$arguments += "/resource:$(Join-Path $workspace 'assets\wallpaper-abstract.png'),LFLibrary.wallpaper-abstract.png"
$arguments += "/resource:$(Join-Path $workspace 'assets\crystal-stage.jpg'),LFLibrary.crystal-stage.jpg"
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码 $LASTEXITCODE" }
Copy-Item -LiteralPath (Join-Path $workspace 'Info.json') -Destination $package -Force
if (Test-Path (Join-Path $workspace 'README.md')) { Copy-Item -LiteralPath (Join-Path $workspace 'README.md') -Destination $package -Force }
$version = (Get-Content -LiteralPath (Join-Path $workspace 'Info.json') -Raw | ConvertFrom-Json).Version
$zip = Join-Path $dist "LFLibrary-$version.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
# Compress-Archive and .NET Framework's CreateFromDirectory both write backslash entry
# names, which is not a valid ZIP path. Build the archive entry by entry with '/'.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in Get-ChildItem -LiteralPath $package -Recurse -File) {
        $relative = $file.FullName.Substring($package.Length + 1).Replace('\', '/')
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, "LFLibrary/$relative", [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $archive.Dispose() }
if ($Test) {
    & (Join-Path $workspace 'tests\run.ps1') -ManagedPath $managed
    if ($LASTEXITCODE -ne 0) { throw '测试失败' }
}
if ($Install) {
    if (Get-Process -Name 'A Dance of Fire and Ice' -ErrorAction SilentlyContinue) {
        throw "安装包已构建：$zip。请退出游戏后再运行 -Install，以免游戏继续使用旧 DLL。"
    }
    $destination = Join-Path $GamePath 'Mods\LFLibrary'
    if (Test-Path $destination) {
        $backupDir = Join-Path $workspace ('backups\LFLibrary-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
        New-Item -ItemType Directory -Path (Split-Path $backupDir) -Force | Out-Null
        Copy-Item -LiteralPath $destination -Destination $backupDir -Recurse
        Write-Output "旧版本备份：$backupDir"
    }
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $package 'LFLibrary.dll'), (Join-Path $package 'Info.json') -Destination $destination -Force
    $oldWallpaper = Join-Path $destination 'wallpaper.png'
    if (Test-Path -LiteralPath $oldWallpaper) { Remove-Item -LiteralPath $oldWallpaper -Force }
    # Windows paths are case-insensitive: LFlibrary and LFLibrary are the same
    # directory, so never treat the newly installed destination as an old Mod.
    $previous = Join-Path $GamePath 'Mods\GlassLibrary'
    $oldSettings = Join-Path $previous 'Settings.xml'
    $newSettings = Join-Path $destination 'Settings.xml'
    if ((Test-Path $oldSettings) -and -not (Test-Path $newSettings)) {
        Copy-Item -LiteralPath $oldSettings -Destination $newSettings
        Write-Output '已迁移收藏与标签。'
    }
    if ((Test-Path $previous) -and ((Resolve-Path -LiteralPath $previous).Path -ne (Resolve-Path -LiteralPath $destination).Path)) {
        $resolvedOld = (Resolve-Path -LiteralPath $previous).Path
        $expectedOld = [IO.Path]::GetFullPath($previous)
        if ($resolvedOld -ne $expectedOld) { throw '旧 Mod 路径验证失败，未移动。' }
        $archive = Join-Path $workspace ('backups\LFLibrary-renamed-' + (Get-Date -Format 'yyyyMMdd-HHmmssfff'))
        New-Item -ItemType Directory -Path (Split-Path $archive) -Force | Out-Null
        # Move only the exact verified old Mod directory, preventing duplicate UMM entries.
        Move-Item -LiteralPath $resolvedOld -Destination $archive
        Write-Output "旧版已归档（避免重复加载）：$archive"
    }
    Write-Output "已安装：$destination"
}
Write-Output "游戏目录：$GamePath"
Write-Output "UMM 安装包：$zip"
