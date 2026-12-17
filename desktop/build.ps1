param([switch]$Smoke, [switch]$QuickUI, [switch]$RoomUI)
if ($QuickUI -or $RoomUI) { $Smoke = $true }
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$web = (Resolve-Path (Join-Path $PSScriptRoot '..\web')).Path
$output = Join-Path $PSScriptRoot '..\release'
if ($Smoke) { $output = Join-Path $env:TEMP 'chaoxi-smoke' }
New-Item -ItemType Directory -Force -Path $output | Out-Null
$options = @('/nologo', '/target:winexe', '/platform:x64', '/optimize+',
    "/out:$output\潮汐-2.8.5.exe", "/win32icon:$PSScriptRoot\app.ico",
    "/r:$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Speech\v4.0_4.0.0.0__31bf3856ad364e35\System.Speech.dll",
    '/r:System.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll')
$options += '/r:System.IO.Compression.dll', "$PSScriptRoot\Voyage.cs"
$native = Join-Path $PSScriptRoot '../../ChaoxiNative/Builds/Windows'
if (!$Smoke) {
    foreach ($required in @('Chaoxi.exe','UnityPlayer.dll','Chaoxi_Data/globalgamemanagers',
                            'Chaoxi_Data/Managed/Assembly-CSharp.dll','MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll')) {
        if (!(Test-Path -LiteralPath "$native/$required" -PathType Leaf)) {
            throw "Unity 构建缺少 $required，请重新执行 ChartBuild.Windows。"
        }
    }
    $native = (Resolve-Path $native).Path
    $bundle = Join-Path $output ("voyage-"+[guid]::NewGuid().ToString("N")+".zip")
    $zip = [IO.Compression.ZipFile]::Open($bundle,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($item in Get-ChildItem $native -Recurse -File) {
            $name = [IO.Path]::GetRelativePath($native,$item.FullName).Replace('\','/')
            if ($name -match '(?:^|/)preview/|DontShipItWithYourGame|\.pdb$') { continue }
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$item.FullName,$name,[IO.Compression.CompressionLevel]::Fastest) | Out-Null
        }
    } finally { $zip.Dispose() }
    $options += "/resource:$bundle,voyage.zip"
}
foreach ($assembly in @('Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll')) {
    $options += "/r:$PSScriptRoot\$assembly"
    $options += "/resource:$PSScriptRoot\$assembly,$assembly"
}
foreach ($file in @('WebView2Loader.dll', 'app.ico')) {
    $options += "/resource:$PSScriptRoot\$file,$file"
}
foreach ($file in Get-ChildItem -LiteralPath $web -File -Recurse) {
    if ([IO.Path]::GetRelativePath($web,$file.FullName) -match '(?:^|[\\/])preview[\\/]') { continue }
    $resource = [IO.Path]::GetRelativePath($web, $file.FullName) -replace '[\\/]', '.'
    $options += "/resource:$($file.FullName),web.$resource"
}
if ($RoomUI) { $options += '/define:CHAOXI_ROOM_UI' }
if ($QuickUI) { $options += '/define:CHAOXI_QUICK_UI' }
if ($Smoke) { $options += '/define:CHAOXI_SMOKE', "/resource:$PSScriptRoot\smoke.js,qa.smoke.js" }
# Embedded assets can exceed the Windows process command line limit.
$response = [IO.Path]::GetTempFileName()
try {
    $arguments = @($options + "$PSScriptRoot\Program.cs" | ForEach-Object { '"' + $_ + '"' })
    [IO.File]::WriteAllLines($response, [string[]]$arguments, [Text.UTF8Encoding]::new($true))
    & $compiler "@$response"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} finally {
    Remove-Item -LiteralPath $response -Force
    if (!$Smoke) { Remove-Item -LiteralPath $bundle -Force }
}
