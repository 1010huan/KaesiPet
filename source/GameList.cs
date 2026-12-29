using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
class GameList:Form {
 readonly string config;
 Color ink=Color.FromArgb(54,24,38),crimson=Color.FromArgb(182,31,61),pale=Color.FromArgb(251,228,232);
 ListBox items=new ListBox();
 Label hint;
 bool picking;
 List<string> paths=new List<string>(),windows=new List<string>();
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [STAThread] static void Main(string[] a){
   SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(a.Length<1||!Path.IsPathRooted(a[0])||!String.Equals(Path.GetFileName(a[0]),"Games.txt",StringComparison.OrdinalIgnoreCase))return;
   using(var mutex=new System.Threading.Mutex(true,"Local\\KaesiPetGames35",out created)){
     if(!created){MessageBox.Show("游戏名单已经打开，请切换到原窗口。","卡俄斯");return;}
     using(var form=new GameList(a[0])){
#if VERIFY
       if(a.Length>1&&a[1]=="--preview"){
          form.Opacity=0;form.ShowInTaskbar=false;form.Show();form.Update();Application.DoEvents();
          using(var bmp=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));bmp.Save(Path.Combine(Path.GetDirectoryName(a[0]),"manager.png"));}
          form.AddFiles(new[]{Application.ExecutablePath,Application.ExecutablePath});
          if(form.paths.Count!=1||File.ReadAllLines(a[0]).Length!=1)throw new Exception("add");
          form.items.SelectedIndex=0;form.DropSelected();
          if(File.ReadAllLines(a[0]).Length!=0)throw new Exception("remove");
          return;
       }
#endif
       Application.Run(form);
     }
   }
 }
 static bool created;
 Label TextAt(string msg,int x,int y,int w,int h,float size,Color c,bool bold){
   var l=new Label{Text=msg,Bounds=new Rectangle(x,y,w,h),BackColor=Color.Transparent,ForeColor=c,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel)};
   Controls.Add(l);return l;
 }
 Button Btn(string title,int x,int w,EventHandler fn,bool hot){
   var b=new Button{Text=title,Bounds=new Rectangle(x,382,w,44),FlatStyle=FlatStyle.Flat,BackColor=hot?crimson:pale,ForeColor=hot?Color.White:ink,Cursor=Cursors.Hand};
   b.FlatAppearance.BorderSize=0;b.Click+=fn;Controls.Add(b);return b;
 }
 Button running,remove;
 GameList(string file){
   config=file;
   AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(648,450);
   StartPosition=FormStartPosition.CenterScreen;MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedDialog;
   Text="卡俄斯   /   游戏名单"; BackColor=Color.FromArgb(255,248,248);ForeColor=ink;
   Font=new Font("Microsoft YaHei UI",16,FontStyle.Bold,GraphicsUnit.Pixel);
   string icon=Path.Combine(Path.GetDirectoryName(file),"Chaos.ico");if(File.Exists(icon))Icon=new Icon(icon);
   TextAt("游戏名单",29,17,190,41,26,ink,true);
   TextAt("◆   自动识别",495,22,145,32,16,crimson,true);
   TextAt("战双帕弥什  ·  全渠道 PGR     /     WeGame     /     Steam",30,62,605,29,17,crimson,true);
   TextAt("平台开关在游戏模式菜单里。其他游戏可拖入 .exe，或从运行窗口添加。",30,94,605,26,15,ink,false);
   items.Bounds=new Rectangle(30,135,588,200);items.BackColor=Color.White;items.BorderStyle=BorderStyle.None;items.DrawMode=DrawMode.OwnerDrawFixed;items.ItemHeight=50;
   items.DrawItem+=PaintRow;items.DoubleClick+=delegate{if(picking)DropSelected();};
   Controls.Add(items);
   hint=TextAt("",30,341,595,30,14,crimson,false);
   Btn("添加游戏",30,144,delegate{PickFiles();},true);
   running=Btn("运行窗口",185,146,delegate{if(picking)ShowList();else ShowWindows();},false);
   remove=Btn("移除所选",342,140,delegate{DropSelected();},false);
   Btn("完成",493,125,delegate{Close();},true);
   AllowDrop=true;DragEnter+=delegate(object o,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
   DragDrop+=delegate(object o,DragEventArgs e){AddFiles((string[])e.Data.GetData(DataFormats.FileDrop));};
   if(File.Exists(config))foreach(var s in File.ReadAllLines(config))if(!String.IsNullOrWhiteSpace(s))paths.Add(s);
   ShowList();
 }
 void PaintRow(object sender,DrawItemEventArgs e){
   if(e.Index<0||e.Index>=items.Items.Count)return;
   string path=(string)items.Items[e.Index];bool selected=(e.State&DrawItemState.Selected)!=0;
   using(var brush=new SolidBrush(selected?pale:Color.White))e.Graphics.FillRectangle(brush,e.Bounds);
   Rectangle r=e.Bounds;r.X+=13;r.Width-=30;r.Height=25;
   TextRenderer.DrawText(e.Graphics,path.Length==0?"还没有自定义游戏":Path.GetFileName(path),Font,r,selected?crimson:ink,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
   r.Y+=24;r.Height=21;
   using(var small=new Font(Font.FontFamily,13,FontStyle.Regular,GraphicsUnit.Pixel))
    TextRenderer.DrawText(e.Graphics,path.Length==0?"内置识别规则已就绪。添加时请选择实际游戏程序。":path,small,r,Color.FromArgb(103,72,82),TextFormatFlags.NoPrefix|TextFormatFlags.PathEllipsis);
 }
 void PickFiles(){
   using(var dlg=new OpenFileDialog{Title="选择游戏主程序",Multiselect=true,Filter="游戏程序 (*.exe)|*.exe",CheckFileExists=true}){
     if(dlg.ShowDialog(this)==DialogResult.OK)AddFiles(dlg.FileNames);
   }
 }
 void ShowWindows(){
   windows.Clear();int own=Process.GetCurrentProcess().Id;
   foreach(var proc in Process.GetProcesses())using(proc){
     try{if(proc.Id!=own&&proc.MainWindowHandle!=IntPtr.Zero){
       string path=proc.MainModule.FileName;if(Path.GetFileName(path)!="MateEngineX.exe"&&!windows.Contains(path))windows.Add(path);
     }}catch{}
   }
   picking=true;running.Text="返回名单";remove.Text="加入所选";items.Items.Clear();
   foreach(string s in windows)items.Items.Add(s);
   hint.Text="选择实际游戏窗口，双击加入名单。不会读取窗口内容。";
 }
 void ShowList(){
   picking=false;running.Text="运行窗口";remove.Text="移除所选";items.Items.Clear();
   foreach(var s in paths)items.Items.Add(s);if(paths.Count==0)items.Items.Add("");
   hint.Text="已添加 "+paths.Count+" 个游戏   ·   即时保存，选择「自动开启」后生效。";
 }
 void AddFiles(string[] files){
   foreach(var f in files)if(File.Exists(f)&&f.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&!paths.Exists(s=>String.Equals(s,f,StringComparison.OrdinalIgnoreCase)))paths.Add(f);
   SaveGames();
 }
 void DropSelected(){
   if(items.SelectedIndex<0)return;
   if(picking){AddFiles(new[]{(string)items.SelectedItem});return;}
   if(items.SelectedIndex<paths.Count){paths.RemoveAt(items.SelectedIndex);SaveGames();}
 }
 void SaveGames(){
   try{File.WriteAllLines(config,paths,new UTF8Encoding(false));ShowList();}
   catch(Exception ex){MessageBox.Show(this,ex.Message,"名单未保存");}
 }
}
