using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Threading;
using System.Security.Principal;
using System.Security.Cryptography;
using Microsoft.Win32;

static class KaesiStart {
 const string PreviousCard = "E11DBC53BE6D2BEE0BA25DBCB296464618D886D466A5F1DD58C53758E9C34537";

 const string Card43 = "D68AC6101D80D8C3D656283DEE57ACACD5FCD267A92BFA4E749574E2A9271CCF";
 const string Card45 = "C0F4D06828098A5287F0423D0311EC7B02642CD9AB9826AE0330955353121029";
 // Replace only the exact, unmodified R42 through R45 cards. Even a one-character user edit is retained.
 static void EnsureCard(string preset,string prompt){
   bool exists=File.Exists(prompt);
   bool valid=exists&&!String.IsNullOrWhiteSpace(File.ReadAllText(prompt));
   if(valid){
     using(var stream=File.OpenRead(prompt))
     using(var sha=SHA256.Create()){
       string id=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
       if(id!=PreviousCard && id!=Card43 && id!=Card45)return;
     }
   }
   if(!File.Exists(preset)||String.IsNullOrWhiteSpace(File.ReadAllText(preset))){
     if(valid)return;
     throw new InvalidDataException("缺少有效的角色卡 Kaesi_prompt.txt。请重新完整解压桌宠压缩包。");
   }
   string tmp=prompt+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
     File.Copy(preset,tmp);
     File.SetAttributes(tmp,FileAttributes.Normal);
     if(exists)File.Replace(tmp,prompt,null);else File.Move(tmp,prompt);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }

 // A prior release or a manually started engine can be running without the launcher lock.
 static bool RunningCopy(string app){
   int session;
   using(var self=Process.GetCurrentProcess())session=self.SessionId;
   bool found=false;
   foreach(var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(app))){
     using(p){
       try{
         if(found||p.SessionId!=session||p.HasExited)continue;
         string path=p.MainModule.FileName;
         found=String.Equals(path,app,StringComparison.OrdinalIgnoreCase)||
             File.Exists(Path.Combine(Path.GetDirectoryName(path),@"MateEngineX_Data\Managed\ChaosForms.dll"));
       }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
     }
   }
   return found;
 }
 static void AlreadyRunning(){
   string id;
   using(var user=WindowsIdentity.GetCurrent())id=@"Local\KaesiPet.Launcher.Notice."+user.User.Value;
   bool first;
   using(var notice=new Mutex(true,id,out first)){
     if(!first)return;
     try{MessageBox.Show("卡俄斯已经在运行或正在启动。要切换版本，请先退出桌宠，再重新打开。","卡俄斯 · 已启动",MessageBoxButtons.OK,MessageBoxIcon.Information);}
     finally{notice.ReleaseMutex();}
   }
 }
 static Dictionary<string,object> ParseSettings(JavaScriptSerializer js,string text){
   if(String.IsNullOrWhiteSpace(text)||!text.TrimStart().StartsWith("{",StringComparison.Ordinal))return null;
   try{
     var config=js.Deserialize<Dictionary<string,object>>(text);
     if(config==null||config.Count==0)return null;
     foreach(string key in new[]{"alarms","timers","allowedApps"}){
       object value;
       if(config.TryGetValue(key,out value)&&!(value is System.Collections.IList))return null;
     }
     return config;
   }catch(ArgumentException){return null;}catch(InvalidOperationException){return null;}
     catch(FormatException){return null;}catch(OverflowException){return null;}
 }
 static bool PrepareSettings(string dst,string template,string vrm,Func<string,bool> confirm){
   var js=new JavaScriptSerializer();
   bool exists=File.Exists(dst);
   if(exists&&(File.GetAttributes(dst)&(FileAttributes.ReadOnly|FileAttributes.ReparsePoint))!=0)
     throw new IOException("设置文件只读或指向其他位置，已保留原文件。请检查文件属性后重试。\n"+dst);
   string backup=null;
   var config=exists?ParseSettings(js,File.ReadAllText(dst)):null;
   if(config==null){
     config=ParseSettings(js,File.ReadAllText(template));
     if(config==null)throw new InvalidDataException("默认设置已损坏。请从压缩包重新解压桌宠设置文件夹。");
     if(exists){
       backup=dst+"."+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".bak";
       if(!confirm(backup))return false;
     }
   }
   config["selectedModelPath"]=vrm;
   string tmp=dst+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
     File.WriteAllText(tmp,js.Serialize(config),new UTF8Encoding(false));
     // The same replace operation preserves the exact old bytes on recovery.
     if(exists)File.Replace(tmp,dst,backup);else File.Move(tmp,dst);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
   return true;
 }
 static bool ConfirmRecovery(string backup){
   return MessageBox.Show("桌宠设置文件损坏或为空。是否备份原文件并恢复默认设置？\n\n备份位置\n"+backup+
     "\n\n选择“否”将退出，保留原设置文件。聊天记录和已安装的皮肤不受影响。",
     "卡俄斯 · 恢复设置",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
 }
 // Game-keyboard helpers read Raw Input. When a game runs elevated (anti-cheat),
 // Windows only delivers that input to a process at the same or higher level,
 // so the pet and its helper must run elevated too. Elevate once at first launch
 // and remember the choice for this executable path.
 static bool Elevated(){
   try{using(var id=WindowsIdentity.GetCurrent())return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);}
   catch(Exception){return false;}
 }
 static void MarkAdmin(string exe){
   if(String.IsNullOrEmpty(exe))return;
   try{
     using(var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers")){
       if(key==null)return;
       string cur=key.GetValue(exe) as string;
       if(cur!=null&&cur.IndexOf("RUNASADMIN",StringComparison.OrdinalIgnoreCase)>=0)return;
       key.SetValue(exe,String.IsNullOrEmpty(cur)?"~ RUNASADMIN":cur+" RUNASADMIN",RegistryValueKind.String);
     }
   }catch(Exception){}
 }
 static bool RelaunchElevated(){
   string self=Application.ExecutablePath;
   MarkAdmin(self);
   try{MarkAdmin(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"MateEngine_Q\MateEngineX.exe"));}catch(Exception){}
   string reason="游戏模式下的键盘追踪需要管理员权限，才能接收以管理员身份运行的游戏窗口输入。";
   try{
     var info=new ProcessStartInfo(self){UseShellExecute=true,Verb="runas",WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory};
     using(var child=Process.Start(info))return child!=null;
   }catch(System.ComponentModel.Win32Exception e){
     string msg=e.NativeErrorCode==1223?"已取消管理员权限请求，桌宠没有启动。\n\n"+reason+"\n\n请重新打开，并在 Windows 提示时选择“是”。":"无法获取管理员权限，桌宠没有启动。\n\n"+reason+"\n\n("+e.Message+")";
     MessageBox.Show(msg,"卡俄斯 · 需要管理员权限",MessageBoxButtons.OK,MessageBoxIcon.Warning);
     return false;
   }catch(Exception e){
     MessageBox.Show("无法以管理员权限重新启动桌宠。\n\n"+reason+"\n\n("+e.Message+")","卡俄斯 · 需要管理员权限",MessageBoxButtons.OK,MessageBoxIcon.Warning);
     return false;
   }
 }
 [STAThread] static void Main(){
   if(!Elevated()){RelaunchElevated();return;}
   try{
     string name;
     using(var id=WindowsIdentity.GetCurrent())name=@"Local\KaesiPet.Launcher."+id.User.Value;
     using(var guard=new Mutex(false,name)){
       bool acquired;
       try{acquired=guard.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}
       if(!acquired){AlreadyRunning();return;}
       try{Run();}finally{guard.ReleaseMutex();}
     }
   }catch(Exception e){MessageBox.Show(e.Message,"卡俄斯 · 无法启动",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
 const string RuntimeUrl="https://aka.ms/vc14/vc_redist.x64.exe";
 [System.Runtime.InteropServices.DllImport("kernel32.dll",ExactSpelling=true,CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern IntPtr LoadLibraryExW(string file,IntPtr reserved,uint flags);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr module);
 static string MissingRuntime(string system){
   foreach(string name in new[]{"vcruntime140.dll","vcruntime140_1.dll","msvcp140.dll"}){
     string file=Path.Combine(system,name);
     if(!File.Exists(file))return name;
     IntPtr module=LoadLibraryExW(file,IntPtr.Zero,0x800); // system directory only
     if(module==IntPtr.Zero)return name;
     FreeLibrary(module);
   }
   return null;
 }
 static string RuntimeNote(string missing){
   return "本地聊天需要 Microsoft Visual C++ v14 x64 运行库。\n系统缺少或无法加载 "+missing+"。\n\n"+
     "你可以先使用桌宠的其他功能。需要聊天时，请从微软官网下载并安装运行库，再重新打开桌宠。\n\n"+
     RuntimeUrl+"\n链接也在压缩包的「使用说明.txt」和 GitHub 首页。";
 }
 static void Run(){
   string dir=AppDomain.CurrentDomain.BaseDirectory;
   string engine=Path.Combine(dir,"MateEngine_Q"), app=Path.Combine(engine,"MateEngineX.exe"),vrm=Path.Combine(dir,"Chaos_Q2.vrm");
   if(RunningCopy(app)){AlreadyRunning();return;}
   string template=Path.Combine(dir,@"桌宠设置\defaults.json");
   foreach(string required in new[]{app,vrm,template,Path.Combine(engine,@"MateEngineX_Data\Managed\ChaosForms.dll"),Path.Combine(engine,@"MateEngineX_Data\StreamingAssets\llama-3.2-3b-instruct-q4_k_m.gguf")})
      if(!File.Exists(required))throw new FileNotFoundException("请将整个压缩包解压到同一个文件夹。缺少 "+Path.GetFileName(required));
   string missing=MissingRuntime(Environment.SystemDirectory);
   if(missing!=null)MessageBox.Show(RuntimeNote(missing),"卡俄斯 · 聊天运行库提示",MessageBoxButtons.OK,MessageBoxIcon.Information);
   string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   var user=Path.Combine(local,@"KaesiPet\Settings");
   Directory.CreateDirectory(user);
   string preset=Path.Combine(engine,@"MateEngineX_Data\StreamingAssets\Kaesi_prompt.txt");
   string history=Path.GetFullPath(Path.Combine(local,@"..\LocalLow\Shinymoon\MateEngineX"));
   string dst=Path.Combine(user,"settings.json");
   if(!PrepareSettings(dst,template,vrm,ConfirmRecovery))return;
   Directory.CreateDirectory(history);
   EnsureCard(preset,Path.Combine(history,"KaesiPet_Q2_prompt.txt"));
   var utf8=new UTF8Encoding(false);
   string walk=Path.Combine(user,"ChaosWalk.ini"),game=Path.Combine(user,"ChaosGame.ini");
   if(!File.Exists(walk))File.WriteAllText(walk,"frequency=25\r\nspeed=72\r\nmode=2\r\nquiet=1\r\nautoRest=1\r\n",utf8);
   // First launch from a fresh extraction: reset game mode to off. Mark this install folder+launcher build once.
   string full=Path.GetFullPath(dir).TrimEnd('\\');
   string stamp=full+"|"+File.GetLastWriteTimeUtc(Application.ExecutablePath).Ticks+"|"+new FileInfo(Application.ExecutablePath).Length;
   string installs=Path.Combine(user,"install_dirs.txt");
   bool fresh=true;
   try{
     if(File.Exists(installs))foreach(string line in File.ReadAllLines(installs,utf8)){
       if(string.Equals(line.Trim(),stamp,StringComparison.OrdinalIgnoreCase)){fresh=false;break;}
     }
   }catch{}
   if(fresh){
     File.WriteAllText(game,"mode=0\r\nwegame=1\r\nsteam=1\r\n",utf8);
     try{
       var lines=new List<string>();
       if(File.Exists(installs))foreach(string line in File.ReadAllLines(installs,utf8)){
         string old=line.Trim();
         if(old.Length>0&&!old.StartsWith(full+"|",StringComparison.OrdinalIgnoreCase))lines.Add(old);
       }
       lines.Add(stamp);
       File.WriteAllLines(installs,lines.ToArray(),utf8);
     }catch{}
   }else if(!File.Exists(game))File.WriteAllText(game,"mode=0\r\nwegame=1\r\nsteam=1\r\n",utf8);
   var info=new ProcessStartInfo(app,"--datadir \""+user+"\" --savefile \"settings.json\" -logFile \""+Path.Combine(user,"MateEngine.log")+"\" -screen-width 1080 -screen-height 640");
   info.UseShellExecute=false;info.WorkingDirectory=engine;
   info.EnvironmentVariables["KAESI_RUNTIME_MISSING"]=missing??"";
   // Keep the guard alive until Unity fully exits, including its final save and log flush.
   using(var child=Process.Start(info)){child.WaitForExit();}
 }
}
