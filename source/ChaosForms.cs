using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Obj=UnityEngine.Object;

public sealed partial class ChaosForms {
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static readonly FieldInfo current=typeof(ChaosPose).GetField("current",F);
 static ChaosForms ui;
 readonly ChaosPose pet;
 readonly Transform root;
 readonly List<string> rows;
 readonly List<Button> taps;
 readonly List<RawImage> pics;
 readonly Texture2D tile;
 readonly string folder,file,flag;
 Button.ButtonClickedEvent normal,second;
 bool confirming;
 long requestedStamp;
 float until,failedUntil;
 FormRig rig;
 bool enabled,invalid;
 long stamp;
 float poll;
 object Get(string key){return typeof(ChaosPose).GetField(key,F).GetValue(pet);}
 void Close(){typeof(ChaosPose).GetMethod("HideBubbles",F).Invoke(pet,null);}
 ChaosForms(ChaosPose owner,Transform host){
    pet=owner;root=host;
    rows=(List<string>)Get("rows");taps=(List<Button>)Get("taps");pics=(List<RawImage>)Get("pics");
    tile=new Texture2D(2,2,TextureFormat.RGBA32,false);
    tile.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"FormActions.png")));
    folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"KaesiPet\Forms");
    file=Path.Combine(folder,"Q39.skin");flag=Path.Combine(folder,"selected");
 }
 static bool broken;
 // Q39 uses the hidden Q2 face as the expression driver. Do not enable the
 // renderer itself or admit other hidden objects into the expression panel.
 static FormRig ActiveRig(){
   return !broken&&ui!=null&&ui.enabled?ui.rig:null;
 }
 public static bool IncludeRenderer(SkinnedMeshRenderer s){
   var active=ActiveRig();return s.enabled||(active!=null&&active.Drives(s));
 }
 public static string ExpressionName(SkinnedMeshRenderer s,int index){
   var active=ActiveRig();
   if(active!=null&&active.Drives(s)&&!active.HasExpression(index))return null;
   return s.sharedMesh.GetBlendShapeName(index);
 }
 public static string ExpressionProfile(string original){
   return ActiveRig()==null?original:"KaesiPet_LocalQ39";
 }
 public static void Step(object host){
   if(broken)return;
   try{
     var c=host as MonoBehaviour;if(!c||!c.gameObject.activeInHierarchy)return;
     var owner=(ChaosPose)current.GetValue(null);if(owner==null)return;
     if(ui==null||ui.pet!=owner){
        if((Transform)typeof(ChaosPose).GetField("root",F).GetValue(owner)!=c.transform)return;
        if(ui!=null)ui.Dispose();
        ui=new ChaosForms(owner,c.transform);
        Debug.Log("[Forms39] Q2 ready");
     }
     if(c.transform==ui.root)ui.Tick();
   }catch(Exception e){broken=true;if(ui!=null)ui.Dispose();Debug.LogWarning("[Forms39] disabled "+e);}
 }
 void ResetButton(){
   if(normal!=null&&taps[0])taps[0].onClick=normal;
   if(second!=null&&taps[1])taps[1].onClick=second;
   second=normal=null;confirming=false;failedUntil=0;
 }
 void Dispose(){
   ResetButton();if(rig!=null)rig.Dispose();if(tile)Obj.Destroy(tile);
 }
 void EnsureRoom(){
   if(pics.Count>=9)return;
   var go=new GameObject("Form menu back",typeof(RectTransform),typeof(RawImage),typeof(Button));
   var pic=go.GetComponent<RawImage>();var bt=go.GetComponent<Button>();
   pic.rectTransform.SetParent(pics[0].rectTransform.parent,false);
   pic.rectTransform.sizeDelta=pics[0].rectTransform.sizeDelta;
   bt.targetGraphic=pic;bt.transition=Selectable.Transition.None;
   bt.onClick.AddListener(delegate{
      if((bool)Get("displaying")&&rows.Count==9&&rows[8]=="back")
        typeof(ChaosPose).GetMethod("Choose",F).Invoke(pet,new object[]{"back"});
   });
   pics.Add(pic);taps.Add(bt);
 }
 void Paint(int slot,int label){
   var pic=pics[slot];pic.texture=tile;
   int style=pic.rectTransform.localScale.x>1?1:label==0&&enabled?2:0;
   pic.uvRect=new Rect(style/3f,1-(label+1)/5f,1/3f,1/5f);
 }
 void Menu(){
   if(!(bool)Get("displaying")||(bool)Get("gamePage")||rows.Count==0||rows[rows.Count-1]!="back"){ResetButton();return;}
   bool installed=stamp!=0;
   if(rows[0]!="settings"||installed!=(rows.Count>1&&rows[1]=="alarm")){
      ResetButton();
      if(rows[0]=="settings"){
         rows.RemoveAt(0);
         if(rows[0]=="alarm")rows.RemoveAt(0);
      }
      if(installed&&rows.Count+2>pics.Count)EnsureRoom();
      rows.Insert(0,"settings");
      if(installed)rows.Insert(1,"alarm");
      for(int i=0;i<pics.Count;i++){
         pics[i].gameObject.SetActive(i<rows.Count);
         if(i<rows.Count)pics[i].rectTransform.anchoredPosition=new Vector2(0,((rows.Count-1)*.5f-i)*53);
      }
      typeof(ChaosPose).GetMethod("PaintBubbles",F).Invoke(pet,null);
      if(rows[0]!="settings"||!(bool)Get("displaying")){ResetButton();return;}
   }
   if(normal==null){
      normal=taps[0].onClick;
      taps[0].onClick=new Button.ButtonClickedEvent();
      taps[0].onClick.AddListener(delegate{if(confirming)RemoveSkin();else Toggle();});
      if(installed){
         second=taps[1].onClick;
         taps[1].onClick=new Button.ButtonClickedEvent();
         taps[1].onClick.AddListener(AskOrCancel);
      }
   }
   if(Time.unscaledTime>=until||stamp!=requestedStamp)confirming=false;
   Paint(0,confirming?2:0);
   if(installed)Paint(1,confirming?3:Time.unscaledTime<failedUntil?4:1);
 }
 void AskOrCancel(){
   // The second slot becomes Cancel so a double click cannot remove anything.
   if(confirming){confirming=false;return;}
   if(stamp==0||Time.unscaledTime<failedUntil)return;
   confirming=true;requestedStamp=stamp;until=Time.unscaledTime+10;
 }
 void RemoveSkin(){
   confirming=false;poll=0;
   if(stamp==0||stamp!=requestedStamp||Time.unscaledTime>=until)return;
   try{
     bool markerLeft=false;
     using(SafeStorage.LockForms(folder)){
       if(!File.Exists(file)||File.GetLastWriteTimeUtc(file).Ticks!=requestedStamp)return;
       // No input path or recursive cleanup. Never delete the user's source files.
       File.Delete(file);
       enabled=false;invalid=false;stamp=0;
       if(rig!=null){rig.Dispose();rig=null;}
       try{if(!File.Exists(file))File.Delete(flag);}
       catch(Exception e){markerLeft=true;Debug.LogWarning("[Forms44] selection cleanup "+e.GetType().Name);}
     }
     Close();ResetButton();
     if(markerLeft)MessageBoxW((IntPtr)Get("petWindow"),"额外皮肤已删除，已切回原版。形态选择标记未能清理，缺少皮肤时会自动忽略此标记。","卡俄斯 · 删除皮肤",0x30);
   }catch(Exception e){failedUntil=Time.unscaledTime+3;Debug.LogWarning("[Forms40] remove "+e.Message);}
 }
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,ExactSpelling=true)]
 static extern int MessageBoxW(IntPtr owner,string text,string title,uint flags);
 void Toggle(){
   Close();ResetButton();
   bool importing=invalid||!File.Exists(file);
   try{
      if(importing){
        string helper=Path.GetFullPath(Path.Combine(Application.dataPath,@"..\..\导入卡俄斯皮肤.exe"));
        if(!File.Exists(helper))throw new FileNotFoundException();
        using(var process=System.Diagnostics.Process.Start(helper,"")){
           if(process==null)throw new InvalidOperationException();
        }
        Debug.Log("[Forms39] import launcher started");
        return;
      }
      using(SafeStorage.LockForms(folder)){
        if(!File.Exists(file)||File.GetLastWriteTimeUtc(file).Ticks!=stamp)throw new IOException("Form changed");
        SafeStorage.WriteText(flag,enabled?"Q2":"Q39");
      }
      poll=0;
   }catch(Exception ex){
      Debug.LogWarning("[Forms39] "+(importing?"import":"switch")+" failed "+ex.GetType().Name);
      string message=importing?"无法打开皮肤导入窗口。请确认桌宠已完整解压，再双击目录中的「导入卡俄斯皮肤.exe」。":
                               "无法保存形态选择。请检查本机存储空间和文件夹写入权限后重试。";
      MessageBoxW((IntPtr)Get("petWindow"),message,"卡俄斯 · 形态转换",0x30);
   }
 }
 void Tick(){
   if(Time.unscaledTime>=poll){
      poll=Time.unscaledTime+1f;
      try{
        if(Directory.Exists(folder))SafeStorage.CheckForms(folder);
        long newStamp=File.Exists(file)?File.GetLastWriteTimeUtc(file).Ticks:0;
        if(newStamp!=stamp){
           if(rig!=null){rig.Dispose();rig=null;}
           confirming=false;stamp=newStamp;invalid=false;
        }
        enabled=stamp!=0&&!invalid&&File.Exists(flag)&&File.ReadAllText(flag)=="Q39";
        if(enabled&&rig==null){
           rig=new FormRig();rig.Load(root,(SkinnedMeshRenderer)Get("tapFace"),file);
           Debug.Log("[Forms39] local form ready");
        }
      }catch(Exception e){Fallback(e);}
   }
   if(rig!=null)try{rig.Show(enabled);}catch(Exception e){Fallback(e);}
   if(enabled){
      // These extra decals were made for the original face only.
      var tooth=Get("tinyFang") as GameObject;var mark=Get("glassMark") as GameObject;
      if(tooth&&tooth.activeSelf)tooth.SetActive(false);
      if(mark&&mark.activeSelf)mark.SetActive(false);
   }
   Menu();
 }
 void Fallback(Exception e){
   if(rig!=null){rig.Dispose();rig=null;}invalid=true;enabled=false;
   if(!warned){warned=true;Debug.LogWarning("[Forms39] using original Q2: "+e);}
 }
 bool warned;
}
