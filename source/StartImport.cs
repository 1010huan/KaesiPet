using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using System.Security.Principal;
using System.Runtime.InteropServices;

// Do not alter the desktop pet's execution level or input configuration.
static class StartImport {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string name);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr hwnd,int cmd);
 [STAThread] static void Main(string[] args){
  try{
   string target=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"MateEngine_Q\KaesiSkinWindow.exe");
   if(!File.Exists(target))throw new FileNotFoundException("未找到 MateEngine_Q 文件夹里的 KaesiSkinWindow.exe，请检查桌宠文件是否完整。");
   if(args.Length>1)throw new InvalidDataException("请一次只拖入一个 PMX 文件。");
   if(args.Length==1){
      var file=Path.GetFullPath(args[0]);
      if(!String.Equals(Path.GetExtension(file),".pmx",StringComparison.OrdinalIgnoreCase)||!File.Exists(file))throw new InvalidDataException("请拖入单个已解压的 PMX 文件。");
      Process.Start(new ProcessStartInfo(target,"\""+file+"\""){UseShellExecute=false});
      return;
   }
   var handle=FindWindow(null,"卡俄斯  ·  导入皮肤");
   if(handle!=IntPtr.Zero){
     if(IsIconic(handle))ShowWindow(handle,9);
     SetForegroundWindow(handle);return;
   }
   bool shell=new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
   if(shell){
     // Explorer opens only the fixed local UI, without user-supplied arguments.
     string explorer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
     if(File.Exists(explorer)){
       Process.Start(new ProcessStartInfo(explorer,"\""+target+"\""){UseShellExecute=false});
       return;
     }
   }
   Process.Start(new ProcessStartInfo(target){UseShellExecute=false});
  }catch(Exception ex){MessageBox.Show(ex.Message,"卡俄斯 · 导入皮肤",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
}
