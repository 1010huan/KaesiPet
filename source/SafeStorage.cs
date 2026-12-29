using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// Also compiled into the standalone importer. Unity's stripped mscorlib has
// no File.Replace. A sibling temporary is committed on the same Windows volume.
public static class SafeStorage {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
 static extern bool MoveFileExW(string source,string destination,uint flags);
 static void CheckEntry(string path,bool directory){
   FileAttributes a;
   try{a=File.GetAttributes(path);}
   catch(FileNotFoundException){return;}
   catch(DirectoryNotFoundException){return;}
   if((a&FileAttributes.ReparsePoint)!=0||((a&FileAttributes.Directory)!=0)!=directory)
     throw new IOException("保存位置包含链接，或文件类型不符合预期。已停止读写。");
 }
 public static void CheckForms(string folder){
   CheckEntry(Path.GetDirectoryName(folder),true);
   CheckEntry(folder,true);
   CheckEntry(Path.Combine(folder,"Q39.skin"),false);
   CheckEntry(Path.Combine(folder,"selected"),false);
 }
 public static FileStream LockForms(string folder){
   CheckForms(folder);
   Directory.CreateDirectory(folder);
   CheckForms(folder);
   // No permanent lock file. Import, activation and deletion share this lock.
   string path=Path.Combine(folder,".kaesi-form.lock");
   CheckEntry(path,false);
   return new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.DeleteOnClose);
 }
 public static void WriteText(string path,string value){
   WriteBytes(path,new UTF8Encoding(false).GetBytes(value));
 }
 public static void WriteBytes(string path,byte[] bytes){
   CheckEntry(path,false);
   string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   bool ours=false;
   try{
     using(var stream=File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
       ours=true;
       stream.Write(bytes,0,bytes.Length);
     }
     if(!MoveFileExW(tmp,path,1u|8u))
       throw new IOException("无法替换文件，请检查磁盘空间和写入权限。");
     ours=false;
   }finally{if(ours)File.Delete(tmp);}
 }
 public static bool InstallForm(string home,byte[] result){
   using(LockForms(home)){
     WriteBytes(Path.Combine(home,"Q39.skin"),result);
     try{WriteText(Path.Combine(home,"selected"),"Q39");return true;}
     catch(IOException){return false;}
     catch(UnauthorizedAccessException){return false;}
   }
 }
}
