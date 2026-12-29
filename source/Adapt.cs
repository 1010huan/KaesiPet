using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;

// Fixed-input converter. Never reads anything until a file is supplied by the user.
static class Adapt {
 const string Model="7C5D9CE7F12AD8FB8620B7F0E160188FBB7AB83594D10B559B948F557A858167";
 const float Scale=.1f;
 static string Name(BinaryReader r){return Encoding.Unicode.GetString(r.ReadBytes(r.ReadInt32()));}
 static void Skip(BinaryReader r,int n){r.BaseStream.Position+=n;}
 static void XYZ(BinaryReader r,BinaryWriter w,float k){w.Write(-k*r.ReadSingle());w.Write(k*r.ReadSingle());w.Write(-k*r.ReadSingle());}
 static byte[] ReadInput(string path,int limit){
    using(var s=File.OpenRead(path)){
      if(s.Length<32||s.Length>limit)throw new InvalidDataException("文件大小异常，请使用原始文件。");
      return new BinaryReader(s).ReadBytes((int)s.Length);
    }
 }
 static int Size(byte[] t,int p){return t[p]*16777216+t[p+1]*65536+t[p+2]*256+t[p+3];}
 public static byte[] ConvertFile(string path){
   if(!String.Equals(Path.GetExtension(path),".pmx",StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("请拖入一个 .pmx 文件。");
   byte[] data=ReadInput(path,4000000);
   if(data[0]!=80||data[1]!=77||data[2]!=88||data[3]!=32)
      throw new InvalidDataException("未识别到 PMX 文件头。请确认已完整解压，不能只改扩展名。");
   using(var hash=SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(data)).Replace("-","")!=Model)
      throw new InvalidDataException("仅检测到 PMX 标记，内容无效或版本不受支持。请使用未改动的「卡俄斯_Q版.pmx」。");
   string dir=Path.GetDirectoryName(Path.GetFullPath(path));
   using(var r=new BinaryReader(new MemoryStream(data)))
   using(var ms=new MemoryStream())
   using(var w=new BinaryWriter(ms)){
    w.Write(0x3933514B);Skip(r,17);
    for(int j=0;j<4;j++)Name(r);
    int count=r.ReadInt32();w.Write(count);
    for(int q=0;q<count;q++){
      XYZ(r,w,Scale);XYZ(r,w,1);w.Write(r.ReadSingle());w.Write(1-r.ReadSingle());Skip(r,16);
      int k=1<<r.ReadByte();int[] ids=new int[4];float[] weights=new float[4];
      for(int j=0;j<k;j++)ids[j]=r.ReadInt16();
      if(k==1)weights[0]=1;
      if(k==2){weights[0]=r.ReadSingle();weights[1]=1-weights[0];}
      if(k==4)for(int j=0;j<4;j++)weights[j]=r.ReadSingle();
      float sum=0;
      for(int j=0;j<4;j++){
        if(ids[j]<0||weights[j]<=0){ids[j]=11;weights[j]=0;}
        if(ids[j]==0)ids[j]=11;
        sum+=weights[j];
      }
      if(sum<.001f)throw new InvalidDataException("无效的蒙皮数据");
      Array.Sort(weights,ids);
      for(int j=3;j>=0;j--){w.Write((ushort)ids[j]);w.Write(weights[j]/sum);}
      Skip(r,4);
    }
    int n=r.ReadInt32();w.Write(n);w.Write(r.ReadBytes(n*2));
    string[] names=new string[r.ReadInt32()];for(int j=0;j<names.Length;j++)names[j]=Name(r).Replace('/','\\');
    List<string> files=new List<string>();
    int mats=r.ReadInt32();w.Write(mats);
    for(int j=0;j<mats;j++){
      Name(r);Name(r);Skip(r,65);string file=names[r.ReadByte()];Skip(r,2);Skip(r,1);Skip(r,1);Name(r);
      if(!files.Contains(file))files.Add(file);
      w.Write(files.IndexOf(file));w.Write(r.ReadInt32());
    }
    w.Write(files.Count);
    foreach(string file in files){
      if(Path.GetDirectoryName(file)!="tex"||Path.GetExtension(file)!=".png")throw new InvalidDataException("纹理目录异常");
      string fp=Path.Combine(dir,file);
      if(!File.Exists(fp))throw new InvalidDataException("缺少 "+file+"。请先完整解压并保留 tex 目录。");
      var png=ReadInput(fp,16777216);
      int x=Size(png,16),y=Size(png,20);
      if(Size(png,1)!=0x504E470D||x<1||y<1||x>4096||y>4096)throw new InvalidDataException(file+" 格式异常");
      using(var img=new System.Drawing.Bitmap(new MemoryStream(png)))if(img.Width!=x||img.Height!=y)throw new InvalidDataException("纹理损坏");
      w.Write(png.Length);w.Write(png);
    }
    int bones=r.ReadInt32();w.Write(bones);
    for(int i=0;i<bones;i++){
      Name(r);Name(r);XYZ(r,w,Scale);int parent=r.ReadInt16();
      // Drive the deformation chain directly, never the PMX IK controls.
      if(i==30 || i==22 || i==26)parent=11;
      if(i==40||i==54)parent=i-5;
      if(i==45||i==59)parent=i-5;
      w.Write(parent);Skip(r,4);int g=r.ReadUInt16();
      Skip(r,(g&1)!=0?2:12);
      if((g&768)!=0)Skip(r,6);if((g&1024)!=0)Skip(r,12);if((g&2048)!=0)Skip(r,24);if((g&8192)!=0)Skip(r,4);
      if((g&32)!=0){Skip(r,10);int links=r.ReadInt32();while(links-->0){Skip(r,2);if(r.ReadByte()!=0)Skip(r,24);}}
    }
    int morphs=r.ReadInt32();w.Write(morphs);
    for(int i=0;i<morphs;i++){
      Name(r);Name(r);Skip(r,1);int kind=r.ReadByte(),l=r.ReadInt32();
      if(kind==1 || kind==3 || kind==0){
        w.Write((byte)kind);w.Write(l);
        for(int j=0;j<l;j++){
          w.Write(r.ReadUInt16());
          if(kind==1)XYZ(r,w,Scale);else if(kind==0)w.Write(r.ReadSingle());
          else {w.Write(r.ReadSingle());w.Write(-r.ReadSingle());Skip(r,8);}
        }
      }else{w.Write((byte)1);w.Write(0);Skip(r,l*(kind==8?114:30));}
    }
    w.Write(0x454E4439);
    using(var hash=SHA256.Create())w.Write(hash.ComputeHash(ms.ToArray()));
    return ms.ToArray();
   }
 }
 public static bool Install(string input,string home){
   return SafeStorage.InstallForm(home,ConvertFile(input));
 }
}
