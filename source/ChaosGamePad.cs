using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
// Game37. Translate any game window approved by the pet into the fixed 32-lamp
// display plus left/right mouse buttons. No characters, key history, OS hooks,
// input injection or process elevation. The pet only sends a game focus window
// while that window is the true foreground; everything else is cleared at once.
sealed class ChaosGamePad : NativeWindow, IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Device{public ushort page,usage; public uint flags;public IntPtr target;}
 [StructLayout(LayoutKind.Sequential)] struct Packet{
  public uint type,size; public IntPtr device,wparam;
  public ushort scan,flags,reserved,vk; public uint message,extra;
  public ulong tail0,tail1,tail2;
 }
 [DllImport("user32.dll")]static extern bool RegisterRawInputDevices(Device[] d,uint count,uint size);
 [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr input,uint method,out Packet p,ref uint length,uint header);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 readonly Timer timer=new Timer{Interval=80};
 readonly Process owner;
 IntPtr focus;
 uint held,tap;
 bool padMouseL,padMouseR;
 bool ready;
 int beat=Environment.TickCount;
 static readonly int[] buttons={49,50,51,52,53,81,87,69,82,84,65,83,68,70,71,90,88,67,86,66,16,32,17,54,55,56,85,73,79,74,75,76};
 static readonly int[] scans={2,3,4,5,6,16,17,18,19,20,30,31,32,33,34,44,45,46,47,48,42,57,29,7,8,9,22,23,24,36,37,38};
 static int Lamp(ushort key,ushort scan){
   switch(key){case 37:return 10;case 38:return 6;case 39:return 12;case 40:return 11;
     case 160:case 161:return 20;case 162:case 163:return 22;}
   if(key>=97&&key<=104)key-=48;
   int index=Array.IndexOf(buttons,(int)key);
   return index<0 && (key==229||key==0)?Array.IndexOf(scans,(int)scan):index;
 }
 bool Enable(bool on){
   if(ready==on)return true;
   var d=new Device[]{
     new Device{page=1,usage=6,flags=on?0x100u:1u,target=on?Handle:IntPtr.Zero},
     new Device{page=1,usage=2,flags=on?0x100u:1u,target=on?Handle:IntPtr.Zero}
   };
   if(!RegisterRawInputDevices(d,2,(uint)Marshal.SizeOf(typeof(Device))))return false;
   ready=on;return true;
 }
 void Clear(){focus=IntPtr.Zero;held=tap=0;padMouseL=padMouseR=false;Enable(false);}
 bool Fresh(){return focus!=IntPtr.Zero&&unchecked((uint)(Environment.TickCount-beat))<200&&focus==GetForegroundWindow();}
 protected override void WndProc(ref Message m){
   if(m.Msg==0x8000+361){
     beat=Environment.TickCount;
     if(m.WParam!=focus){Clear();if(m.WParam==IntPtr.Zero)return;}
     if(m.WParam==IntPtr.Zero||m.WParam!=GetForegroundWindow()||owner.HasExited){Clear();return;}
     focus=m.WParam;
     if(!Enable(true)){Clear();return;}
     long pack=0x100000000L|(long)(held|tap);
     if(padMouseL)pack|=1L<<33;
     if(padMouseR)pack|=1L<<34;
     m.Result=new IntPtr(pack);tap=0;return;
   }
   if(m.Msg==0xff && ready){
     if(!Fresh()){Clear();base.WndProc(ref m);return;}
     Packet p;uint len=(uint)Marshal.SizeOf(typeof(Packet));
     uint got=GetRawInputData(m.LParam,0x10000003,out p,ref len,24);
     if(got!=0xFFFFFFFFu&&got>=24){
       if(p.type==0){
         if((p.flags&1)!=0)padMouseL=true;
         if((p.flags&2)!=0)padMouseL=false;
         if((p.flags&4)!=0)padMouseR=true;
         if((p.flags&8)!=0)padMouseR=false;
       }else if(p.type==1&&got>=40){
         int i=Lamp(p.vk,p.scan);
         if(i>=0){uint bit=1u<<i;if((p.flags&1)==0){held|=bit;tap|=bit;}else held&=~bit;}
       }
     }
   }
   base.WndProc(ref m);
 }
 ChaosGamePad(Process app){
   owner=app;
   CreateHandle(new CreateParams{Caption="ChaosPlay36-"+owner.Id,Parent=new IntPtr(-3)});
   timer.Tick+=delegate{
      if(ready&&!Fresh())Clear();
      if(owner.HasExited||unchecked((uint)(Environment.TickCount-beat))>6500)Application.ExitThread();
   };
   timer.Start();
 }
 public void Dispose(){timer.Dispose();Clear();DestroyHandle();}
 [STAThread] static void Main(string[] a){
   int pid;if(a.Length!=1||!int.TryParse(a[0],out pid)||pid<1||IntPtr.Size!=8)return;
   try{
     using(var parent=Process.GetProcessById(pid)){
       string target=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"..\..\MateEngineX.exe"));
       if(!String.Equals(parent.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase))return;
       bool created;using(var mutex=new System.Threading.Mutex(true,"Local\\ChaosPlay36-"+pid,out created)){
         if(!created)return;
         using(var ui=new ChaosGamePad(parent))Application.Run();
       }
     }
   }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
 }
}
