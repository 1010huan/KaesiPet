using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using NAudio.CoreAudioApi;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class ChaosMusic {
 // Only read Windows per-app levels. No capture, no changes to mixer settings.
 static readonly HashSet<string> common=new HashSet<string>(
    ("splayer cloudmusic cloudmusicwin32 qqmusic qqmusicplayer kugou kugoumusic kuwo kwmusic spotify foobar2000 "+
     "applemusic wmplayer microsoft.media.player music.ui mediaplayer vlc aimp musicbee potplayermini potplayermini64 "+
     "mpc-hc mpc-hc64 mpc-be mpc-be64 mpv lx-music yesplaymusic listen1 bilibili tidal deezer "+
     "chrome msedge firefox brave opera vivaldi 360chrome 360se").Split(' '), StringComparer.OrdinalIgnoreCase);
 static string Name(string s) {
   s=(s??"").Trim().ToLowerInvariant();
   return s.EndsWith(".exe")?s.Substring(0,s.Length-4):s;
 }
 static bool Usable(string n){ return n!="" && n!="mateenginex" && n!="audiodg" && n!="system" && n!="idle"; }
 static float nextWarning;
 static void Report(Exception e){
   if(Time.realtimeSinceStartup<nextWarning)return;
   nextWarning=Time.realtimeSinceStartup+30;
   UnityEngine.Debug.LogWarning("[ChaosMusic] Cannot inspect one output: "+e.GetType().Name);
 }
 static bool Scan(HashSet<string> names,List<string> allowed,float minimum){
   bool loud=false;
   try{
    using(var en=new MMDeviceEnumerator()){
     foreach(var output in en.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active)){
      try{using(output){
       var sessions=output.AudioSessionManager.Sessions;
       int count=sessions.Count;
       for(int i=0;i<count;i++)try{
        using(var s=sessions[i]){
         int pid=(int)s.GetProcessID;
         if(pid<=0)continue;
         if(names==null && (s.AudioMeterInformation.MasterPeakValue<=minimum || s.SimpleAudioVolume.Mute || s.SimpleAudioVolume.Volume<=0))continue;
         string name;
         using(var p=Process.GetProcessById(pid))name=Name(p.ProcessName);
         if(!Usable(name))continue;
         if(names!=null)names.Add(name);
         else foreach(string key in allowed)if(name==Name(key)){loud=true;break;}
        }
       }catch(ArgumentException){}catch(InvalidOperationException){}catch(Exception e){Report(e);}
      }}catch(Exception e){Report(e);}
     }
    }
   }catch(Exception e){Report(e);}
   return loud;
 }
 delegate bool WindowEnum(IntPtr window,IntPtr state);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool EnumWindows(WindowEnum cb,IntPtr state);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
 public static List<string> Players(){
  var found=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  Scan(found,null,0);
  // Music clients and browsers can have no session yet or release it while paused.
  var seen=new HashSet<int>();
  try{EnumWindows(delegate(IntPtr h,IntPtr x){
   int id;
   if(IsWindowVisible(h)&&GetWindowThreadProcessId(h,out id)!=0&&seen.Add(id))
    try{using(var p=Process.GetProcessById(id)){string n=Name(p.ProcessName);if(common.Contains(n))found.Add(n);}}catch{}
   return true;
  },IntPtr.Zero);}catch(Exception e){Report(e);}
  var result=new List<string>(found);result.Sort(StringComparer.OrdinalIgnoreCase);return result;
 }
 static bool reported;
 public static bool Playing(List<string> allowed,float threshold,bool dancing,ref float until){
  if(allowed==null||allowed.Count==0){until=0;return false;}
  float now=Time.realtimeSinceStartup;
  if(Scan(null,allowed,Math.Max(.001f,threshold)*(dancing?.62f:1f))){
   if(!reported){reported=true;UnityEngine.Debug.Log("[ChaosMusic] Allowed player exceeded threshold, starting dance");}
   until=now+2.2f;return true;
  }
  return dancing && now<until;
 }
 public static void Watch(MonoBehaviour owner,TMP_Dropdown dropdown,Button add){
   if(!dropdown||!owner||!add)return;
   var helper=dropdown.gameObject.GetComponent<ChaosPlayerList>();
   if(!helper)helper=dropdown.gameObject.AddComponent<ChaosPlayerList>();
   helper.Init(owner,dropdown,add);
   UnityEngine.Debug.Log("[ChaosMusic] Player discovery ready");
 }
}
public sealed class ChaosPlayerList:MonoBehaviour {
 MonoBehaviour manager; TMP_Dropdown dd;Button add;float next;
 System.Reflection.MethodInfo refresh;
 public void Init(MonoBehaviour owner,TMP_Dropdown menu,Button button){
   manager=owner;dd=menu;add=button;
   refresh=owner.GetType().GetMethod("RefreshRunningAppsDropdown",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
   next=0;
 }
 void OnEnable(){next=0;}
 void Update(){
  if(!manager||!dd||!add)return;
  bool has=dd.options.Count!=0;
  if(add.interactable!=has)add.interactable=has;
  if(!has&&dd.captionText&&dd.captionText.text!="暂无新播放器")dd.captionText.text="暂无新播放器";
  if(dd.IsExpanded||Time.unscaledTime<next||refresh==null)return;
  next=Time.unscaledTime+2.5f;
  string old=dd.value>=0 && dd.value<dd.options.Count?dd.options[dd.value].text:null;
  refresh.Invoke(manager,null);
  if(old!=null)for(int i=0;i<dd.options.Count;i++)if(dd.options[i].text==old){dd.SetValueWithoutNotify(i);break;}
  if(dd.template){
   foreach(var toggle in dd.template.GetComponentsInChildren<Toggle>(true)){
    var color=toggle.colors;
    color.normalColor=new Color(1,.97f,.97f);color.highlightedColor=new Color(1,.83f,.85f);color.selectedColor=color.highlightedColor;
    color.pressedColor=new Color(1,.78f,.81f);color.colorMultiplier=1;toggle.colors=color;
    if(toggle.targetGraphic){toggle.targetGraphic.color=Color.white;toggle.targetGraphic.material=null;}
   }
  }
 }
}
