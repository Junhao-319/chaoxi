param([switch]$Smoke, [switch]$QuickUI, [switch]$RoomUI)
if ($QuickUI -or $RoomUI) { $Smoke = $true }
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$web = (Resolve-Path (Join-Path $PSScriptRoot '..\web')).Path
$output = Join-Path $PSScriptRoot '..\release'
if ($Smoke) { $output = Join-Path $env:TEMP 'chaoxi-smoke' }
New-Item -ItemType Directory -Force -Path $output | Out-Null
$options = @('/nologo', '/target:winexe', '/platform:x64', '/optimize+',
    "/out:$output\潮汐-2.8.3.exe", "/win32icon:$PSScriptRoot\app.ico",
    "/r:$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Speech\v4.0_4.0.0.0__31bf3856ad364e35\System.Speech.dll",
    '/r:System.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll')
foreach ($assembly in @('Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll')) {
    $options += "/r:$PSScriptRoot\$assembly"
    $options += "/resource:$PSScriptRoot\$assembly,$assembly"
}
foreach ($file in @('WebView2Loader.dll', 'app.ico')) {
    $options += "/resource:$PSScriptRoot\$file,$file"
}
foreach ($file in Get-ChildItem -LiteralPath $web -File -Recurse) {
    $resource = [IO.Path]::GetRelativePath($web, $file.FullName) -replace '[\\/]', '.'
    $options += "/resource:$($file.FullName),web.$resource"
}
if ($RoomUI) { $options += '/define:CHAOXI_ROOM_UI' }
if ($QuickUI) { $options += '/define:CHAOXI_QUICK_UI' }
if ($Smoke) { $options += '/define:CHAOXI_SMOKE', "/resource:$PSScriptRoot\smoke.js,qa.smoke.js" }
& $compiler @options "$PSScriptRoot\Program.cs"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
