# Compile the actual bridge with an isolated root and a console player fixture.
$ErrorActionPreference='Stop'
$dir=Join-Path $env:TEMP ('chaoxi-test-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path "$dir\player" | Out-Null
$csc="$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
@"
using System;
using System.IO;
class Player {
    static int Main(string[] args){
        File.WriteAllLines("../args",args);
        if(args[0]=="--yard")return 0;
        string file="../"+args[0].Substring(7,32)+".txt";
        string input=File.ReadAllText(file);
        if(input=="1/")return 17;
        if(input=="2/")File.WriteAllText(file,"3/");
        if(input=="0/")File.WriteAllText(file,"0/北");
        return 0;
    }
}
"@ | Set-Content "$dir\player.cs" -Encoding utf8BOM
& $csc /nologo "/out:$dir\player\Chaoxi.exe" "$dir\player.cs"
if($LASTEXITCODE){throw 'player compile'}
[IO.Compression.ZipFile]::CreateFromDirectory("$dir\player","$dir\bundle.zip")
$source=Get-Content "$PSScriptRoot/Voyage.cs" -Raw
$source=$source.Replace('Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)','AppDomain.CurrentDomain.BaseDirectory').Replace('Local\Chaoxi.Voyages',('Local\'+(Split-Path $dir -Leaf)))
$source | Set-Content "$dir\Voyage.cs" -Encoding utf8BOM
@"
using System;
using System.IO;
using System.Threading;
using Cabinet;
class Test {
    static void Check(string request,string expected){
        if(Voyage.Play(request)!=expected)throw new Exception(request);
        if(Directory.Exists("Chaoxi/Voyages")&&Directory.GetFiles("Chaoxi/Voyages","*.txt").Length!=0)throw new Exception("temp");
    }
    static int Main(){
        try {
            using(var mutex=new Mutex(true,@"Local\$(Split-Path $dir -Leaf)")){
                var job=System.Threading.Tasks.Task.Run(()=>Voyage.Play("yard:0"));
                if(!job.Wait(3000)||job.Result!="busy")throw new Exception("mutex");
                mutex.ReleaseMutex();
            }
            Check("yard:101","error");
            Check("yard-night:0:22:40:100:12","yard");
            if(String.Join(" ",File.ReadAllLines("Chaoxi/Voyages/args"))!="--yard --volume=0 --night --ui=0 --bgm=22 --ambient=40 --tts=100 --steps=12")throw new Exception("mix");
            Check("0/:78","0/北");
            Check("1/:0","exit");
            Check("2/:78","error");
            Check("yard:70","yard");
            Console.WriteLine("Mutex, legacy, mix, return, nonzero exit, bad seed, cleanup and retry passed");
            return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
"@ | Set-Content "$dir\test.cs" -Encoding utf8BOM
& $csc /nologo /r:System.IO.Compression.dll "/resource:$dir\bundle.zip,voyage.zip" "/out:$dir\test.exe" "$dir\test.cs" "$dir\Voyage.cs"
if($LASTEXITCODE){throw 'test compile'}
Push-Location $dir
try{ & "$dir\test.exe"; if($LASTEXITCODE){throw 'bridge tests'} }finally{Pop-Location}

