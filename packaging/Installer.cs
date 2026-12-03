using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
class Installer : Form {
 const string PayloadHash="PAYLOAD_SHA256";
 TextBox destination=new TextBox();Button install=new Button();Button browse=new Button();Label status=new Label();ProgressBar progress=new ProgressBar();CheckBox launch=new CheckBox();bool working=false;
 [STAThread] static int Main(string[] args){
  Application.EnableVisualStyles();
  if(args.Length==2&&args[0]=="--test-install"){
   try{Install(args[1],false);return 0;}catch(Exception e){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"installation-test-error.txt"),e.ToString());return 1;}
  }
  Application.Run(new Installer());return 0;
 }
 Installer(){
  Text="款研 1.2.1 · 安装程序";ClientSize=new Size(590,280);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;Font=new Font("Microsoft YaHei UI",10);
  var title=new Label{Text="款研 · 本地服装选款工作台",Left=24,Top=22,Width=540,Height=32,Font=new Font("Microsoft YaHei UI",15,FontStyle.Bold)};
  var description=new Label{Text="包含本地模型和运行环境。请选择安装目录，建议可用空间不少于 25GB。",Left=24,Top=64,Width=540,Height=44};
  destination.SetBounds(24,112,442,28);destination.Text=DefaultTarget();browse.Text="选择目录";browse.SetBounds(476,110,90,32);
  browse.Click+=delegate{using(var dialog=new FolderBrowserDialog()){dialog.Description="选择安装位置，可选择 D、E 等磁盘";if(Directory.Exists(Path.GetDirectoryName(destination.Text)))dialog.SelectedPath=Path.GetDirectoryName(destination.Text);if(dialog.ShowDialog()==DialogResult.OK)destination.Text=String.Equals(Path.GetFileName(dialog.SelectedPath),"款研",StringComparison.OrdinalIgnoreCase)?dialog.SelectedPath:Path.Combine(dialog.SelectedPath,"款研");}};
  status.SetBounds(24,154,540,30);status.Text="安装到新目录，现有个人数据不会被覆盖。";progress.SetBounds(24,188,540,12);progress.Style=ProgressBarStyle.Marquee;progress.Visible=false;
  launch.Text="完成后打开款研";launch.Checked=true;launch.SetBounds(24,220,240,30);install.Text="安装";install.SetBounds(450,216,116,36);install.Click+=async delegate{if(working)return;working=true;install.Enabled=false;browse.Enabled=false;destination.Enabled=false;progress.Visible=true;status.Text="正在验证安装包并安装，请稍候…";try{string target=destination.Text.Trim();await Task.Run(()=>Install(target,true));status.Text="安装完成，桌面快捷方式已创建。";progress.Visible=false;install.Text="完成";if(launch.Checked)Process.Start(new ProcessStartInfo(Path.Combine(target,"款研.exe")){UseShellExecute=true});working=false;Close();}catch(Exception e){status.Text="安装未完成。";progress.Visible=false;MessageBox.Show(e.Message,"安装提示",MessageBoxButtons.OK,MessageBoxIcon.Information);working=false;install.Enabled=true;browse.Enabled=true;destination.Enabled=true;}};
  Controls.AddRange(new Control[]{title,description,destination,browse,status,progress,launch,install});FormClosing+=delegate(object sender,FormClosingEventArgs e){if(working)e.Cancel=true;};
 }
 static string DefaultTarget(){foreach(var drive in DriveInfo.GetDrives())try{if(drive.IsReady&&drive.DriveType==DriveType.Fixed&&!drive.Name.StartsWith("C:",StringComparison.OrdinalIgnoreCase)&&drive.AvailableFreeSpace>25000000000L)return Path.Combine(drive.Name,"Apps","款研");}catch{}return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","款研");}
 static void Install(string target,bool shortcuts){
  string payload=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Kuanyan-data.tar");if(!File.Exists(payload))throw new Exception("缺少安装数据。请完整解压安装包，并将安装程序和 Kuanyan-data.tar 放在一起。");
  target=Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar);if(String.Equals(target,Path.GetPathRoot(target).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))throw new Exception("请选择磁盘中的应用程序文件夹，不要直接安装到磁盘根目录。");
  if(File.Exists(target)||(Directory.Exists(target)&&Directory.GetFileSystemEntries(target).Length>0))throw new Exception("所选目录已有文件，请选择一个新的或空的文件夹，以保留旧版个人数据。");
  using(var stream=File.OpenRead(payload))using(var sha=SHA256.Create()){string hash=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();if(hash!=PayloadHash)throw new Exception("安装数据校验失败，请重新完整下载或复制安装包。");}
  string parent=Path.GetDirectoryName(target);Directory.CreateDirectory(parent);string stage=Path.Combine(parent,".Kuanyan-install-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
  try{
   string tar=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"tar.exe");if(!File.Exists(tar))throw new Exception("系统缺少 tar.exe，请使用包含系统解压工具的 Windows 10/11。");
   var psi=new ProcessStartInfo(tar,"-xf \""+payload+"\" -C \""+stage+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
   using(var p=Process.Start(psi)){string error=p.StandardError.ReadToEnd();p.WaitForExit();if(p.ExitCode!=0)throw new Exception("解压失败，请检查磁盘空间。"+Environment.NewLine+error.Substring(0,Math.Min(error.Length,600)));}
   foreach(var name in new[]{"款研.exe","tool\\local.mjs",".ai-runtime\\node\\node.exe",".ai-runtime\\python\\python.exe",".ai-runtime\\ollama\\ollama.exe"})if(!File.Exists(Path.Combine(stage,name)))throw new Exception("安装数据不完整："+name);
   if(Directory.Exists(Path.Combine(stage,".local-data")))throw new Exception("安装包意外包含个人数据，已停止安装。");
   if(Directory.Exists(target))Directory.Delete(target);Directory.Move(stage,target);
   if(shortcuts){CreateShortcut(target,"款研","款研.exe");CreateShortcut(target,"退出款研","退出款研.exe");}
  }finally{if(Directory.Exists(stage)&&String.Equals(Path.GetDirectoryName(Path.GetFullPath(stage)).TrimEnd('\\'),Path.GetFullPath(parent).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(stage).StartsWith(".Kuanyan-install-",StringComparison.Ordinal))Directory.Delete(stage,true);}
 }
 static void CreateShortcut(string target,string name,string executable){
  string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);if(String.IsNullOrEmpty(desktop))desktop=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Desktop");Directory.CreateDirectory(desktop);
  Type shell=Type.GetTypeFromProgID("WScript.Shell");object instance=Activator.CreateInstance(shell);object link=shell.InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,instance,new object[]{Path.Combine(desktop,name+".lnk")});Type type=link.GetType();
  type.InvokeMember("TargetPath",System.Reflection.BindingFlags.SetProperty,null,link,new object[]{Path.Combine(target,executable)});type.InvokeMember("WorkingDirectory",System.Reflection.BindingFlags.SetProperty,null,link,new object[]{target});type.InvokeMember("IconLocation",System.Reflection.BindingFlags.SetProperty,null,link,new object[]{Path.Combine(target,"款研.exe")+",0"});type.InvokeMember("Save",System.Reflection.BindingFlags.InvokeMethod,null,link,null);
 }
}
