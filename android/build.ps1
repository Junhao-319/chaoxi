param([string]$Sdk = 'C:\android-sdk',
      [string]$Keystore = "$env:USERPROFILE\.android\debug.keystore",
      [string]$ServerBaseUrl = $env:CHAOXI_SERVER_URL)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$tools = Join-Path $Sdk 'build-tools\34.0.0'
$platform = Join-Path $Sdk 'platforms\android-34\android.jar'
$release = Join-Path $PSScriptRoot '..\release'
$build = Join-Path $env:TEMP ('chaoxi-apk-' + [Guid]::NewGuid().ToString('N'))
$classes = Join-Path $build 'classes'
New-Item -ItemType Directory -Force -Path $build,$classes,$release | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'app\src\main') -Destination $build -Recurse
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '..\web') -Destination $build -Recurse
$main = Join-Path $build 'main'
$web = Join-Path $build 'web'
$server = ''
if ($ServerBaseUrl) {
    $uri = $null
    if (![Uri]::TryCreate($ServerBaseUrl, [UriKind]::Absolute, [ref]$uri) -or
        $uri.Scheme -notin @('http','https') -or $uri.Query -or $uri.Fragment -or $uri.UserInfo) {
        throw 'ServerBaseUrl must be an absolute HTTP(S) base URL.'
    }
    $server = $uri.AbsoluteUri.TrimEnd('/') + '/'
}
$serverLiteral = ConvertTo-Json -InputObject $server -Compress
$configFile = Join-Path $main 'java/com/yg/cabinet/ServerConfig.java'
$configCode = 'package com.yg.cabinet; final class ServerConfig { static final String BASE_URL = ' + $serverLiteral + '; }'
[IO.File]::WriteAllText($configFile, $configCode)

$resources = Join-Path $build 'resources.zip'
$unsigned = Join-Path $build 'unsigned.apk'
$aligned = Join-Path $build 'aligned.apk'
$jar = Join-Path $build 'classes.jar'
$dex = Join-Path $build 'classes.dex.zip'
$output = Join-Path $build 'chaoxi.apk'
& "$tools\aapt2.exe" compile --dir "$main\res" -o $resources
& "$tools\aapt2.exe" link -I $platform --manifest "$main\AndroidManifest.xml" --min-sdk-version 24 --target-sdk-version 34 --version-code 17 --version-name 2.5.13 -o $unsigned $resources
$sources = @(Get-ChildItem "$main\java" -Filter '*.java' -Recurse | ForEach-Object FullName)
& "$env:JAVA_HOME\bin\javac.exe" -encoding UTF-8 -source 8 -target 8 -classpath $platform -d $classes @sources
& "$env:JAVA_HOME\bin\jar.exe" cf $jar -C $classes .
& "$tools\d8.bat" --lib $platform --min-api 24 --output $dex $jar
Add-Type -AssemblyName System.IO.Compression
$dexArchive = [IO.Compression.ZipFile]::OpenRead($dex)
$apk = [IO.Compression.ZipFile]::Open($unsigned, [IO.Compression.ZipArchiveMode]::Update, [Text.Encoding]::UTF8)
try {
    foreach ($file in $dexArchive.Entries) {
        $source = $file.Open()
        $target = $apk.CreateEntry($file.Name).Open()
        try { $source.CopyTo($target) } finally { $target.Dispose(); $source.Dispose() }
    }
    # Windows aapt2 cannot open the Live2D files with Chinese names.
    foreach ($file in Get-ChildItem -LiteralPath $web -File -Recurse) {
        $name = 'assets/' + ([IO.Path]::GetRelativePath($web, $file.FullName) -replace '\\','/')
        $compression = if ($file.Extension -in '.moc3','.webm','.webp','.png','.jpg','.jpeg','.mp3') { 'NoCompression' } else { 'Optimal' }
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($apk, $file.FullName, $name, $compression) | Out-Null
    }
} finally { $apk.Dispose(); $dexArchive.Dispose() }
& "$tools\zipalign.exe" -f 4 $unsigned $aligned
& "$tools\apksigner.bat" sign --ks $Keystore --ks-key-alias androiddebugkey --ks-pass pass:android --key-pass pass:android --out $output $aligned
& "$tools\apksigner.bat" verify --print-certs $output

Copy-Item -LiteralPath $output -Destination (Join-Path $release '潮汐-2.5.13-Android.apk') -Force
