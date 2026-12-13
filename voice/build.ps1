$ErrorActionPreference = 'Stop'
$release = Join-Path $PSScriptRoot '..\release'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler '/nologo' '/target:winexe' '/r:System.Windows.Forms.dll' "/out:$release\小鱼丸语音连接器.exe" "/resource:$PSScriptRoot\connector.py,connector.py" "$PSScriptRoot\Connector.cs"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
