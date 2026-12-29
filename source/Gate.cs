using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Security.Principal;

sealed class Gate:Form {
 readonly Label title=new Label(),subtitle=new Label(),drop=new Label(),note=new Label();
 readonly Button browse=new Button();
 static readonly Color ink=Color.FromArgb(62,32,53),wine=Color.FromArgb(161,22,52),
     rose=Color.FromArgb(255,231,237),paper=Color.FromArgb(255,250,251);
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"KaesiPet\Forms");
 bool completed,busy;
 [STAThread] static void Main(string[] args){
   Application.EnableVisualStyles();
   Application.SetCompatibleTextRenderingDefault(false);
   using(var ui=new Gate()){
     if(args.Length>0)ui.Shown+=delegate{ui.Put(args);};
     Application.Run(ui);
   }
 }
 void Row(Label l,string s,int y,int h,float pt,Color col,bool bold){
    Controls.Add(l);l.SetBounds(24,y,432,h);
    l.TextAlign=ContentAlignment.MiddleCenter;l.Text=s;l.ForeColor=col;
    l.Font=new Font("Microsoft YaHei UI",pt,bold?FontStyle.Bold:FontStyle.Regular);
 }
 public Gate(){
   Text="卡俄斯  ·  导入皮肤";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
   StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
   MaximizeBox=false;ClientSize=new Size(480,344);BackColor=paper;
   Row(title,"卡俄斯   /   形态转换",15,40,15,ink,true);
   Row(subtitle,"从本机导入，随时可以切回原版",53,27,10,ink,false);
   bool elevated=new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
   Row(drop,elevated?"请点击下方按钮选择 PMX 文件\n\n当前窗口可能不支持拖放":"◇    将 卡俄斯_Q版.pmx 拖到这里    ◇\n\n也可以点击此处选择文件",94,100,11,wine,true);
   drop.BackColor=rose;drop.Cursor=Cursors.Hand;drop.Click+=Pick;
   Controls.Add(browse);browse.Text="选择 PMX 文件";browse.SetBounds(132,210,216,43);
   browse.BackColor=wine;browse.ForeColor=Color.White;browse.FlatStyle=FlatStyle.Flat;browse.FlatAppearance.BorderSize=0;
   browse.Font=new Font("Microsoft YaHei UI",11,FontStyle.Bold);browse.Cursor=Cursors.Hand;browse.Click+=Pick;AcceptButton=browse;
   Row(note,"请先完整解压，保留 PMX 旁边的 tex 文件夹。\n仅本机安装，不上传、不修改原文件。",264,65,10,ink,false);
   EnableDrop(this);foreach(Control c in Controls)EnableDrop(c);
 }
 void EnableDrop(Control c){
   c.AllowDrop=true;c.DragEnter+=DragCheck;c.DragOver+=DragCheck;c.DragDrop+=Dropped;
   c.DragLeave+=delegate{drop.BackColor=rose;};
 }
 void DragCheck(object sender,DragEventArgs e){
   bool accept=!completed&&!busy&&e.Data!=null&&e.Data.GetDataPresent(DataFormats.FileDrop);
   e.Effect=accept?(e.AllowedEffect&DragDropEffects.Copy):DragDropEffects.None;
   drop.BackColor=e.Effect==DragDropEffects.Copy?Color.FromArgb(255,208,221):rose;
 }
 void Dropped(object sender,DragEventArgs e){
   drop.BackColor=rose;
   if(!busy&&!completed&&e.Data!=null&&e.Data.GetDataPresent(DataFormats.FileDrop))
     Put(e.Data.GetData(DataFormats.FileDrop) as string[]);
 }
 void Pick(object sender,EventArgs e){
   if(completed){Close();return;}if(busy)return;
   using(var picker=new OpenFileDialog()){
     picker.Title="选择已解压的卡俄斯 Q 版模型";picker.Filter="PMX 模型 (*.pmx)|*.pmx";
     picker.CheckFileExists=true;picker.Multiselect=false;picker.RestoreDirectory=true;
     if(picker.ShowDialog(this)==DialogResult.OK)Put(new[]{picker.FileName});
   }
 }
 void Put(string[] paths){
   if(completed||busy)return;
   busy=true;
   try{
     if(paths==null||paths.Length!=1)throw new InvalidDataException("一次只能导入一个 PMX 文件。");
     drop.Text="正在检查文件和转换蒙皮…";drop.Refresh();UseWaitCursor=true;
     bool selected=Adapt.Install(paths[0],home);
     completed=true;browse.Text="完成";
     if(!selected){
       drop.Text="已安装 Q 版形态\n\n未能保存形态选择";
       note.ForeColor=wine;note.Text="请检查存储空间和写入权限，再从桌宠的\n「更多 → 形态转换」切换。无需重新导入。";
       return;
     }
     drop.Text="◇   已安装 Q 版形态   ◇\n\n桌宠运行时将自动切换";
     note.ForeColor=ink;note.Text="右键卡俄斯 → 更多 → 形态转换，即可切回原版。\n移除时请选择「删除皮肤」。";
     var timer=new Timer{Interval=3300};timer.Tick+=delegate{timer.Stop();timer.Dispose();Close();};timer.Start();
   }catch(Exception ex){
     drop.Text="导入未完成   ·   可重新拖入或选择文件";note.ForeColor=wine;note.Text=ex.Message;
   }finally{UseWaitCursor=false;busy=false;}
 }
}
