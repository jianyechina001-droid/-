using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Collections.Generic;
class KuanyanLauncher {
 [STAThread] static int Main(string[] args) {
  bool check=Array.IndexOf(args,"--check")>=0;
  string root=AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
  int port; if(!int.TryParse(Environment.GetEnvironmentVariable("KUANYAN_PORT"),out port)||port<1024||port>65535)port=4175;
  string address="http://127.0.0.1:"+port;
  try {
   if(Array.IndexOf(args,"--stop")>=0||Path.GetFileNameWithoutExtension(Application.ExecutablePath).StartsWith("退出")){
    var stop=new ProcessStartInfo("powershell.exe","-NoProfile -ExecutionPolicy Bypass -File \""+Path.Combine(root,"stop.ps1")+"\""){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=root};
    using(var p=Process.Start(stop)){p.WaitForExit(30000);return p.HasExited?p.ExitCode:1;}
   }
   if(!File.Exists(Path.Combine(root,".ai-runtime","node","node.exe")))throw new Exception("运行环境不完整，请重新安装完整安装包。");
   bool ready=Check(address,root);
   if(!ready){
    var start=new ProcessStartInfo("powershell.exe","-NoProfile -ExecutionPolicy Bypass -File \""+Path.Combine(root,"start.ps1")+"\"");
    start.UseShellExecute=false;start.CreateNoWindow=true;start.WindowStyle=ProcessWindowStyle.Hidden;start.WorkingDirectory=root;start.EnvironmentVariables["KUANYAN_NO_BROWSER"]="1";
    using(var helper=Process.Start(start)){
     for(int i=0;i<120;i++){
      Thread.Sleep(500);if(Check(address,root)){ready=true;break;}
      if(helper.HasExited&&helper.ExitCode!=0)break;
     }
    }
   }
   if(!ready)throw new Exception("款研未能启动。请查看安装目录中 .local-data\\startup-error.log 和 server.stderr.log。");
   if(!check)Process.Start(new ProcessStartInfo(address){UseShellExecute=true});
   return 0;
  }catch(Exception e){
   try{Directory.CreateDirectory(Path.Combine(root,".local-data"));File.AppendAllText(Path.Combine(root,".local-data","startup-error.log"),DateTime.Now+" "+e.Message+Environment.NewLine);}catch{}
   if(!check)MessageBox.Show(e.Message,"款研启动提示",MessageBoxButtons.OK,MessageBoxIcon.Information);
   return 1;
  }
 }
 static bool Check(string address,string root){
  string json;
  try{var req=(HttpWebRequest)WebRequest.Create(address+"/api/portable-info");req.Proxy=null;req.Timeout=1500;using(var response=req.GetResponse())using(var reader=new StreamReader(response.GetResponseStream()))json=reader.ReadToEnd();}
  catch(WebException){return false;}
  var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
  if(!data.ContainsKey("app")||Convert.ToString(data["app"])!="kuanyan-portable-v1")throw new Exception("启动端口已被其他程序占用，请先关闭占用端口的程序。");
  if(!data.ContainsKey("installationPath")||!String.Equals(Path.GetFullPath(Convert.ToString(data["installationPath"])).TrimEnd('\\'),root,StringComparison.OrdinalIgnoreCase))throw new Exception("另一个安装目录的款研正在运行。请先关闭旧版本，再启动此版本。");
  return true;
 }
}
