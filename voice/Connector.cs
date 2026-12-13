using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Text;

class Connector {
 [STAThread] static void Main(){
  try {
   var start = new ProcessStartInfo(@"D:\python\python.exe", "-I -X utf8 -c \"import sys;exec(sys.stdin.buffer.read().decode('utf-8-sig'))\"");
   start.UseShellExecute=false;
   start.RedirectStandardInput=true;
   start.CreateNoWindow=true;
   start.WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory;
   start.EnvironmentVariables["CHAOXI_CONNECTOR"]=Application.ExecutablePath;
   using(var p=Process.Start(start)){
    using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("connector.py"))
    using(var input=p.StandardInput.BaseStream) stream.CopyTo(input);
    p.WaitForExit();
    if(p.ExitCode!=0) MessageBox.Show("连接器意外退出，请检查本机 Python 和 Breeze 文件。","潮汐语音");
   }
  } catch(Exception e){MessageBox.Show(e.Message,"潮汐语音");}
 }
}
