using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Cabinet {
    internal static class Voyage {
        static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Chaoxi","Voyages");
        static readonly Assembly Self = Assembly.GetExecutingAssembly();
        static readonly Regex Route = new Regex(@"\A(?:[0-9]|[12][0-9]|3[01])/[北东南西漂锚]{0,12}\z");
        static bool SameFile(ZipArchiveEntry item,string file){
            if(!File.Exists(file)||new FileInfo(file).Length!=item.Length)return false;
            using(var sha=SHA256.Create())
            using(var left=item.Open())
            using(var right=File.OpenRead(file))
                return Convert.ToBase64String(sha.ComputeHash(left))==Convert.ToBase64String(sha.ComputeHash(right));
        }
        static string Prepare(){
            string dir=Path.Combine(Root,Self.ManifestModule.ModuleVersionId.ToString("N"));
            using(var stream=Self.GetManifestResourceStream("voyage.zip"))
            using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)){
                foreach(var item in archive.Entries){
                    if(item.Name.Length==0)continue;
                    string file=Path.GetFullPath(Path.Combine(dir,item.FullName));
                    if(!file.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    if(SameFile(item,file))continue;
                    using(var source=item.Open())
                    using(var output=File.Create(file))source.CopyTo(output);
                }
            }
            return Path.Combine(dir,"Chaoxi.exe");
        }
        public static string Play(string request){
            string[] parts=request.Split(':');
            bool yard=parts[0]=="yard"||parts[0]=="yard-night";
            if((!yard&&!Route.IsMatch(parts[0]))||(parts.Length!=2&&parts.Length!=6))return "error";
            string[] tracks={"ui","bgm","ambient","tts","steps"};
            string mix="";
            int volume=0;
            for(int i=1;i<parts.Length;i++){
                int level;
                if(!Int32.TryParse(parts[i],out level)||level<0||level>100)return "error";
                if(i==1)volume=level;
                if(parts.Length==6)mix+=" --"+tracks[i-1]+"="+level;
            }
            // Acquire and release on the same worker thread, including extraction.
            using(var gate=new System.Threading.Mutex(false,@"Local\Chaoxi.Voyages")){
                try { if(!gate.WaitOne(0))return "busy"; }
                catch(System.Threading.AbandonedMutexException) {}
                try {
                    // A previous shell may have exited before its player.
                    foreach(var process in Process.GetProcessesByName("Chaoxi")){
                        using(process){
                            try {
                                if(process.MainModule.FileName.StartsWith(Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return "busy";
                            } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) { return "busy"; }
                        }
                    }
                    string exe=Prepare();
                    string token=Guid.NewGuid().ToString("N"),file=Path.Combine(Root,token+".txt");
                    string flags=yard?"--yard --volume="+volume+(parts[0]=="yard-night"?" --night":""):"--tide="+token+"."+volume;
                    try {
                        if(!yard)File.WriteAllText(file,parts[0]);
                        var info=new ProcessStartInfo(exe,flags+mix){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false};
                        using(var child=Process.Start(info)){
                            if(child==null)return "start";
                            child.WaitForExit();
                            if(child.ExitCode!=0)return "exit";
                        }
                        if(yard)return "yard";
                        if(!File.Exists(file)||new FileInfo(file).Length>64)return "error";
                        string result=File.ReadAllText(file);
                        return Route.IsMatch(result)&&result.Split('/')[0]==parts[0].Split('/')[0]?result:"error";
                    } finally {
                        if(!yard) {
                            try { File.Delete(file); }
                            catch(IOException ex) { Trace.WriteLine(ex.Message); }
                            catch(UnauthorizedAccessException ex) { Trace.WriteLine(ex.Message); }
                        }
                    }
                } finally { gate.ReleaseMutex(); }
            }
        }
    }
}
