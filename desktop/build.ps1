param([switch]$Smoke)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$web = (Resolve-Path (Join-Path $PSScriptRoot '..\web')).Path
$output = Join-Path $PSScriptRoot '..\release'
if ($Smoke) { $output = Join-Path $env:TEMP 'chaoxi-smoke' }
New-Item -ItemType Directory -Force -Path $output | Out-Null
$options = @('/nologo', '/target:winexe', '/platform:x64', '/optimize+',
    "/out:$output\潮汐-2.5.14.exe", "/win32icon:$PSScriptRoot\app.ico",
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
if ($Smoke) { $options += '/define:CHAOXI_SMOKE', "/resource:$PSScriptRoot\smoke.js,qa.smoke.js" }
& $compiler @options "$PSScriptRoot\Program.cs"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
