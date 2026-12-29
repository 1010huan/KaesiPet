using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading;

// The picker and list manager serialize edits with the same named mutex.
// Only paths explicitly selected by the user are saved. Never launch a selected file.
static class GameAdd {
 const string Caption="卡俄斯 · 手动添加游戏";
 static bool LocalFile(string file){
   return !String.IsNullOrWhiteSpace(file)&&file.Length>3&&file[1]==':'&&
          (file[2]=='\\'||file[2]=='/')&&Char.IsLetter(file[0])&&
          file.IndexOf(':',2)<0&&file.IndexOfAny(new char[]{'\r','\n','\0'})<0;
 }
 static int Save(string file,string[] selected){
   if(!LocalFile(file)||!String.Equals(Path.GetFileName(file),"Games.txt",StringComparison.OrdinalIgnoreCase))
     throw new InvalidDataException("请选择桌宠中的「手动添加」。");
   file=Path.GetFullPath(file);
   if(File.Exists(file)&&(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
     throw new InvalidDataException("游戏名单是文件链接，未进行写入。");
   var enc=new UTF8Encoding(false,true);
   var lines=File.Exists(file)?new List<string>(File.ReadAllLines(file,enc)):new List<string>();
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(string path in lines)seen.Add(path.Trim().Trim('"'));
   int count=0;
   foreach(string path in selected){
     if(!LocalFile(path)||!String.Equals(Path.GetExtension(path),".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(path))
       throw new InvalidDataException("请选本机已安装游戏的 .exe 主程序。");
     string full=Path.GetFullPath(path);
     if(seen.Add(full)){lines.Add(full);count++;}
   }
   if(count==0)return 0;
   string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
     using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
     using(var writer=new StreamWriter(stream,enc))foreach(string line in lines)writer.WriteLine(line);
     if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
   return count;
 }
 [STAThread] static void Main(string[] args){
   if(args.Length!=1||!LocalFile(args[0])||!String.Equals(Path.GetFileName(args[0]),"Games.txt",StringComparison.OrdinalIgnoreCase))return;
   try{
     Application.EnableVisualStyles();
     bool created;
     using(var editing=new Mutex(true,@"Local\KaesiPetGames35",out created)){
       if(!created){MessageBox.Show("游戏名单或添加窗口已打开，请切换到该窗口。",Caption);return;}
       using(var dlg=new OpenFileDialog()){
         dlg.Title="手动添加游戏  ·  选择实际游戏主程序，可多选";
         dlg.Multiselect=true;dlg.CheckFileExists=true;dlg.RestoreDirectory=true;dlg.Filter="游戏主程序 (*.exe)|*.exe";
         if(dlg.ShowDialog()!=DialogResult.OK)return;
         int count=Save(args[0],dlg.FileNames);
         string result=count==0?"所选游戏已在名单中。":"已添加 "+count+" 个游戏。";
         MessageBox.Show(result+"\r\n请在游戏模式里选择「自动开启」或「手动开启」，再切回游戏。\r\n可在「游戏名单」里查看和移除。",Caption,MessageBoxButtons.OK,MessageBoxIcon.Information);
       }
     }
   }catch(Exception e){MessageBox.Show("未保存游戏名单。\r\n"+e.Message,Caption,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
}
