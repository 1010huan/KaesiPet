using System;
using System.Reflection;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using LLMUnity;
using Obj=UnityEngine.Object;

public sealed partial class ChaosChatClear {
 const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 static object Read(object x,string name){return x.GetType().GetField(name,Flags).GetValue(x);}
 static object Call(object x,string name){return x.GetType().GetMethod(name,Flags).Invoke(x,null);}
 // Set both colors explicitly: the original scene depends on the gradient material for the dark bubble.
 public static void ApplyPalette(MonoBehaviour host){
   var type=host.GetType();
   type.GetField("aiColor",Flags).SetValue(host,(Color)new Color32(47,30,44,255));
   type.GetField("aiFontColor",Flags).SetValue(host,Color.white);
   type.GetField("playerColor",Flags).SetValue(host,(Color)new Color32(255,242,244,255));
   type.GetField("playerFontColor",Flags).SetValue(host,(Color)new Color32(74,22,41,255));
   type.GetField("inputPlaceholder",Flags).SetValue(host,"和我说说话吧…");
 }
 static ChaosChatClear current;
 static readonly List<Task> replies=new List<Task>();
 static bool broken;
 const string Identity="对。我即是你，也包含大家，我们都是“多米尼克”。";
 // The 3B model tends to repeat this signature in unrelated conversations.
 // Work on a copy at inference time only. Never edit the user's messages,
 // the stored card, the chat window or the saved JSON.
 public static List<ChatMessage> InferenceContext(List<ChatMessage> history){
   if(history==null||history.Count==0)return history;
   string q=history[history.Count-1].content??"";
   if(q.Contains("多米尼克")||q.Contains("身份")||q.Contains("同一个")||q.Contains("你是谁")||q.Contains("你是我")||q.Contains("另一个我")||q.Contains("我们是谁")||q.Contains("为什么这么说")||q.Contains("什么意思"))return history;
   const string detail="你即是对方，也包含大家，你们都是“多米尼克”。只有对方明确询问这种身份关系时才提这个名字，始终加中文双引号。";
   List<ChatMessage> copy=null;
   for(int i=0;i<history.Count-1;i++){
     var msg=history[i];
     if(msg.role=="system"&&msg.content!=null&&msg.content.Contains(detail))msg.content=msg.content.Replace(detail,"你与对方拥有相同的起点。");
     else if(msg.role=="assistant"&&msg.content==Identity)msg.content="对。我即是你，也包含大家。";
     else continue;
     if(copy==null)copy=new List<ChatMessage>(history);
     copy[i]=msg;
   }
   return copy??history;
 }
 // Resolve explicit last-turn questions from recorded user messages only.
 static string RuleLine(LLMCharacter model,string query){
   string q=(query??"").Trim().Replace(" ","").Replace("　","").TrimEnd('！','!','？','?','。','.','~','～','呀','啊','呢','啦','哦','嘛');
   if(q=="你是我吗"||q=="你就是我吗"||q=="你是另一个我吗"||q=="我们是同一个人吗"||q=="你是多米尼克吗"||q=="你就是我"||q=="你和我是同一个人吗")return Identity;
   string intent=LocalRequest(q,DateTime.Now);if(intent!=null)return intent;
   var story=StoryReply(model==null?null:model.chat,query);if(story!=null)return story;
   string daily=Everyday(q,DateTime.Now);if(daily!=null)return daily;
   string memory=RecentReply(model==null?null:model.chat,q);if(memory!=null)return memory;
   if(q=="你好"||q=="卡俄斯你好"||q=="卡俄斯，你好"||q=="你好，卡俄斯"||q=="你好，我")return Hello(model==null?null:model.chat);
   if(q=="我们的灰鸦小队有谁"||q=="灰鸦小队有谁"||q=="灰鸦小队有哪些人"||q=="灰鸦小队都有谁")return "队长露西亚，还有里和丽芙。当然，也少不了我们。";
   if(q.Contains("松伦")&&q.Contains("几个字")&&!q.Contains("不要"))return "两个字。";
   if(q.Contains("松伦")&&!System.Text.RegularExpressions.Regex.IsMatch(q,"别|不要|不用|不提|读音|拼音|翻译|造句|怎么写|多少字|几个字|不要说|姓什么|有几笔|什么意思"))return "呼呼，他有练肌肉吗？";
   if(q.Length>0&&q.Length<48&&System.Text.RegularExpressions.Regex.IsMatch(q,
     @"^(?:请问|请|能不能|能|你|还|记不记得|记得|记住|复述一下|复述|告诉我|，|,)*(?:我(?:刚才|刚刚|刚|之前|上次|上一句|上句话|上一条|上条消息)|(?:刚才|刚刚|之前|上次|上一句|上一条)我)(?:跟你|对你|和你|向你)?(?:说|问|发|讲|聊|告诉)(?:你|了|的|过|些|是)*(?:什么|啥|哪句话|哪一句)(?:了|吗|来着|内容|话|问题|东西|没有|么)*$|^(?:你还记得|你记得|记得|请复述|复述一下)?我(?:的)?(?:上一句|上一条消息|上一句话|上句话)(?:话|说的)?(?:是什么|是啥|吗)?$")){
      for(int i=model.chat.Count-1;i>=0;--i){
         var entry=model.chat[i];
         if(entry.role!="user"||String.IsNullOrWhiteSpace(entry.content))continue;
         string last=entry.content.Trim();
         if(last.Length>120){int n=char.IsHighSurrogate(last[119])?119:120;last=last.Substring(0,n)+"……";}
         return "你上一句说的是“"+last+"”。";
      }
      return "这段对话里，我还没听到你上一句呢。要再说一遍吗，指挥官？";
   }
   return null;
 }
 // The backend may stream more tokens after cancellation. Keep the generation out
 // of the history until its own task has succeeded and is still the active one.
 sealed class Generation {
    internal string query;internal bool remember;internal float started;
    internal Task<string> task;internal LLMUnity.Callback<string> stream;internal LLMUnity.EmptyCallback done;
 }
 Generation active;
 public static Task<string> ChatWithRules(LLMCharacter model,string query,LLMUnity.Callback<string> reply,LLMUnity.EmptyCallback done,bool remember){
   query=KaesiChatInput.Decode(query);
   string line=RuleLine(model,query)??ChaosPose.ClockReply(query,DateTime.Now);
   if(line==null){
      if(current==null||current.model!=model)return model.Chat(query,reply,done,remember);
      current.StartGeneration(query,reply,done,remember);return null;
   }
   if(remember){model.AddPlayerMessage(query);model.AddAIMessage(line);}
   if(reply!=null)reply(line);
   if(done!=null)done();
   if(remember&&!string.IsNullOrEmpty(model.save))return model.Save(model.save);
   return Task.FromResult(line);
 }
 void StartGeneration(string query,LLMUnity.Callback<string> reply,LLMUnity.EmptyCallback done,bool remember){
   var g=new Generation{query=query,remember=remember,started=Time.realtimeSinceStartup,stream=reply,done=done};
   active=g;
   try{g.task=model.Chat(query,delegate(string line){if(active==g&&g.stream!=null)g.stream(line);},null,false);}
   catch(Exception){Debug.LogWarning("[Chat] Generation unavailable");}
 }
 // Observe late failures without keeping a canceled task in the busy list.
 static void Drain(Task task){
   task.ContinueWith(delegate(Task completed){if(completed.IsFaulted){var error=completed.Exception;}});
 }
 void Interrupt(string notice,bool closing=false){
   var g=active;if(g==null)return;
   active=null;
   if(g.task!=null){
     if(!g.task.IsCompleted)try{model.CancelRequests();}catch(Exception){Debug.LogWarning("[Chat] Cancellation unavailable");}
     Drain(g.task);
   }
   // These two bubbles are temporary. Neither is appended to the history file.
   bool draftExists=editor&&!String.IsNullOrEmpty(editor.text);
   try{if(g.stream!=null)g.stream(notice+(draftExists?"，已保留草稿。":"，可按回车重试。"));}
   finally{
     // OnDisable already stops the animation and audio. Do not ask a disabled
     // chat panel to start the fade coroutine or focus the text field again.
     if(closing){if(owner)busy.SetValue(owner,false);}
     else if(g.done!=null)g.done();
     if(editor&&!draftExists)editor.text=KaesiChatInput.Display(g.query);
     restoreCaret=3;readyAt=Time.unscaledTime+.5f;
   }
 }
 void PollGeneration(){
   var g=active;if(g==null)return;
   if(g.task==null){Interrupt("生成失败");return;}
   if(!g.task.IsCompleted){if(Time.realtimeSinceStartup-g.started>=90f)Interrupt("回复超时");return;}
   if(g.task.IsCanceled||g.task.IsFaulted||String.IsNullOrWhiteSpace(g.task.Result)){Interrupt("没有收到回复");return;}
   active=null;
   var answer=g.task.Result;
   try{
     if(g.remember){
       model.AddPlayerMessage(g.query);model.AddAIMessage(answer);
       if(!String.IsNullOrEmpty(model.save))Observe(model.Save(model.save));
     }
     if(g.stream!=null)g.stream(answer);
   }finally{
     // Only asynchronous success can coincide with editing the next message.
     completing=true;
     try{if(g.done!=null)g.done();}finally{completing=false;}
   }
 }
 bool completing;
 public static bool KeepFocusedDraft(MonoBehaviour host){
   return current!=null&&current.owner==host&&current.completing&&current.editor&&current.editor.isFocused;
 }
 public static void Observe(Task task){
   if(task!=null&&!task.IsCompleted)replies.Add(task);
   if(current!=null)current.Cancel();
 }
 public static void Hide(MonoBehaviour host){
   if(current!=null && current.owner==host){if(current.guide&&current.guide.gameObject.activeSelf)current.ToggleGuide();current.Interrupt("已停止生成",true);current.Cancel();if(current.bar)current.bar.gameObject.SetActive(false);}
 }
 public static void Tick(MonoBehaviour host){
   if(broken||!host)return;
   try{
     if(current==null||current.owner!=host){
       if(current!=null&&current.bar){current.Interrupt("已停止生成",true);Obj.Destroy(current.bar.gameObject);}
       current=new ChaosChatClear(host);
     }
     current.Refresh();
   }catch(Exception ex){broken=true;Debug.LogWarning("[Chat37] "+ex);if(current!=null&&current.bar)current.bar.gameObject.SetActive(false);}
 }
 MonoBehaviour owner;
 LLMCharacter model;
 RectTransform bar;
 IList bubbles;
 FieldInfo warm,busy,trim,autoTrim;
 bool nativeTrim;
 RectTransform content;
 Text label,draft;
 GameObject draftBg;
 int restoreCaret;
 InputField editor;
 Button action,cancel;
 Image back;
 GameObject icon;
 bool confirm;
 float until,statusUntil,readyAt,confirmReady;
 int count=-1;
 string status;
 static Color Rose=new Color32(158,24,54,255),Milk=new Color32(255,237,240,255);
 static RectTransform RectNode(string name,Transform parent,float w,float h,float x,float y){
   var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
   rt.SetParent(parent,false);rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=new Vector2(x,y);return rt;
 }
 Button Pill(string id,string title,float w,float x,out Text caption){
   var rt=RectNode(id,bar,w,68,x,0);
   var img=rt.gameObject.AddComponent<Image>();
   img.sprite=(Sprite)Read(owner,"roundedSprite16");img.type=Image.Type.Sliced;img.color=Milk;
   var btn=rt.gameObject.AddComponent<Button>();btn.targetGraphic=img;
   var colors=btn.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.89f,.90f,1);
   colors.pressedColor=new Color(1,.77f,.8f,1);colors.disabledColor=Color.white;btn.colors=colors;
   var nav=btn.navigation;nav.mode=Navigation.Mode.None;btn.navigation=nav;
   var text=RectNode("Title",rt,w,68,0,1).gameObject.AddComponent<Text>();
   text.font=(Font)Read(owner,"font");text.fontSize=28;text.alignment=TextAnchor.MiddleCenter;
   text.raycastTarget=false;text.color=Rose;text.text=title;
   caption=text;return btn;
 }
 void Stroke(Transform parent,float w,float h,float x,float y){
    var img=RectNode("Stroke",parent,w,h,x,y).gameObject.AddComponent<Image>();
    img.color=Rose;img.raycastTarget=false;
 }
 ChaosChatClear(MonoBehaviour host){
   owner=host;model=(LLMCharacter)Read(host,"llmCharacter");bubbles=(IList)Read(host,"chatBubbles");
   var ty=host.GetType();warm=ty.GetField("warmUpDone",Flags);busy=ty.GetField("blockInput",Flags);trim=ty.GetField("lastBubbleOutsideFOV",Flags);
   content=(RectTransform)Read(host,"chatContainer");
   autoTrim=ty.GetField("enableOffscreenTrim",Flags);
   nativeTrim=(bool)autoTrim.GetValue(owner);
   var input=Read(host,"inputBubble");var outer=(RectTransform)Call(input,"GetOuterRectTransform");
   bar=RectNode("History actions",outer,352,68,-176,-50);bar.anchorMin=bar.anchorMax=new Vector2(1,0);
   var cv=bar.gameObject.AddComponent<Canvas>();cv.overrideSorting=true;cv.sortingOrder=6;
   var group=bar.gameObject.AddComponent<CanvasGroup>();group.ignoreParentGroups=true;
   bar.gameObject.AddComponent<GraphicRaycaster>();
   action=Pill("Clear history","清空对话",206,73,out label);back=action.GetComponent<Image>();
   Text other;cancel=Pill("Keep history","取消",130,-111,out other);
   cancel.onClick.AddListener(Cancel);action.onClick.AddListener(Click);
   editor=Read(input,"inputField") as InputField;
   var hint=RectNode("Draft hint",bar,274,68,-187,0).gameObject.AddComponent<Image>();
   hint.sprite=back.sprite;hint.type=Image.Type.Sliced;hint.color=Milk;hint.raycastTarget=false;draftBg=hint.gameObject;
   draft=RectNode("Draft status",hint.transform,266,58,0,1).gameObject.AddComponent<Text>();
   draft.font=label.font;draft.fontSize=26;draft.alignment=TextAnchor.MiddleCenter;draft.color=new Color32(70,20,40,255);
   draft.raycastTarget=false;draft.text="稍后按回车发送";draftBg.SetActive(false);
   var bin=RectNode("Bin",action.transform,30,32,-67,0);icon=bin.gameObject;
   Stroke(bin,28,3,0,10);Stroke(bin,12,3,0,15);
   Stroke(bin,3,21,-10,-3);Stroke(bin,3,21,10,-3);Stroke(bin,20,3,0,-13);
   Stroke(bin,2,11,-3,-3);Stroke(bin,2,11,3,-3);
   panel=outer.parent as RectTransform;
   while(panel&&panel.name!="ChatMenuPanel")panel=panel.parent as RectTransform;
   if(panel){var canvas=panel.GetComponentInParent<Canvas>();if(canvas)uiCanvas=canvas.rootCanvas;}
   loadStarted=Time.realtimeSinceStartup;
   missingRuntime=!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("KAESI_RUNTIME_MISSING"));
   Cancel();Debug.Log("[Chat37] clear button ready");
 }
 RectTransform panel;
 Canvas uiCanvas;
 readonly Vector3[] corners=new Vector3[4];
 Vector2 original,adjusted;
 bool shifted,missingRuntime;
 float loadStarted;
 string loadIssue;
 Button help,fullGuide;
 RectTransform guide;
 Text guideText,helpCaption;
 CanvasGroup historyGroup;
 float historyAlpha;
 void ShowHelp(bool open){
   if(open&&!guide.gameObject.activeSelf&&content){
     if(!historyGroup)historyGroup=content.GetComponent<CanvasGroup>();
     if(!historyGroup)historyGroup=content.gameObject.AddComponent<CanvasGroup>();
     historyAlpha=historyGroup.alpha;historyGroup.alpha=0;
   }else if(!open&&guide.gameObject.activeSelf&&historyGroup)historyGroup.alpha=historyAlpha;
   guide.gameObject.SetActive(open);fullGuide.gameObject.SetActive(open);
   helpCaption.text=open?"收起说明":"查看说明";
 }
 void ToggleGuide(){
   bool open=!guide.gameObject.activeSelf;ShowHelp(open);
   if(open){
     guideText.text=missingRuntime?"请点「打开使用说明」，\n通过微软官方链接手动安装\nVC++ x64 运行库。\n安装后请重新启动桌宠。":"首次加载可能需要几分钟。\n请检查是否已完整解压，\n并安装 VC++ x64 运行库。\n内存不足时，先关闭其他程序，\n再重启桌宠。";
     Debug.Log("[Chat] Help displayed");
   }
 }
 static string LoadingIssue(bool ready,bool missing,bool failed,float seconds){
   if(ready)return null;
   if(missing)return "请安装 VC++ x64 运行库";
   if(failed)return "本地聊天启动失败";
   if(seconds>=90)return "加载较慢，可继续等待";
   return null;
 }
 void UpdateLoading(){
   var backend=model?model.llm:null;
   string next=LoadingIssue((bool)warm.GetValue(owner),missingRuntime,LLM.modelSetupFailed||(backend&&backend.failed),Time.realtimeSinceStartup-loadStarted);
   if(loadIssue==next)return;
   loadIssue=next;
   if(next!=null&&!help){
     help=Pill("Chat help","查看说明",204,74,out helpCaption);
     help.onClick.AddListener(ToggleGuide);
     Text other;fullGuide=Pill("Full guide","打开使用说明",268,-190,out other);
     fullGuide.onClick.AddListener(OpenGuide);
     guide=RectNode("Quick guide",bar,500,264,-74,297);
     var bg=guide.gameObject.AddComponent<Image>();bg.sprite=back.sprite;bg.type=Image.Type.Sliced;bg.color=Milk;
     guideText=RectNode("Steps",guide,456,240,0,0).gameObject.AddComponent<Text>();
     guideText.font=label.font;guideText.fontSize=30;guideText.color=new Color32(70,20,40,255);
     guideText.alignment=TextAnchor.MiddleLeft;guideText.raycastTarget=false;
   }
   if(help){help.gameObject.SetActive(next!=null);ShowHelp(false);}
   if(editor&&editor.placeholder){
     var text=editor.placeholder as Text;
     if(text){text.text=next??"和我说说话吧…";text.color=Rose;}
   }
 }
 [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,ExactSpelling=true)]
 static extern IntPtr ShellExecuteW(IntPtr h,string action,string file,string args,string dir,int show);
 void OpenGuide(){
   try{
     var file=Path.GetFullPath(Path.Combine(Application.dataPath,@"..\..\使用说明.txt"));
     if(File.Exists(file)){
       if(ShellExecuteW(IntPtr.Zero,"open",file,null,null,1).ToInt64()>32)return;
     }
   }catch(Exception){Debug.LogWarning("[Chat] Cannot open local guide");}
   if(guideText)guideText.text="系统未能打开说明。请在解压后的 KaesiPet 文件夹里打开使用说明.txt。\n如果缺少该文件，请重新完整解压。";
 }
 void Include(RectTransform rt,Camera cam,ref Vector2 min,ref Vector2 max){
   if(!rt)return;
   rt.GetWorldCorners(corners);
   for(int n=0;n<4;++n){
     Vector2 v=RectTransformUtility.WorldToScreenPoint(cam,corners[n]);
     min=Vector2.Min(min,v);max=Vector2.Max(max,v);
   }
 }
 static Vector2 Fit(Vector2 min,Vector2 max,Rect area){
   float x=0,y=0;
   float left=area.xMin+10,right=area.xMax-10,low=area.yMin+10,top=area.yMax-10;
   // At the left edge, prefer moving the conversation across the avatar.
   if(min.x<left&&right-max.x>0){
     float other=Screen.width-max.x;
     if(other>=left&&other+max.x-min.x<=right&&other>min.x)x=other-min.x;
   }
   if(x==0)x=Mathf.Max(left-min.x,Mathf.Min(right-max.x,0));
   // Keep input/actions visible even when only part of the history fits.
   y=Mathf.Max(low-min.y,Mathf.Min(top-max.y,0));
   return new Vector2(x,y);
 }
 void PositionChat(){
   if(!panel||!uiCanvas||!panel.gameObject.activeInHierarchy)return;
   var parent=panel.parent as RectTransform;if(!parent)return;
   Camera cam=uiCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:uiCanvas.worldCamera;
   if(uiCanvas.renderMode!=RenderMode.ScreenSpaceOverlay&&!cam)return;
   if(shifted&&(panel.anchoredPosition-adjusted).sqrMagnitude<.0001f)panel.anchoredPosition=original;
   shifted=false;original=panel.anchoredPosition;
   Vector2 min=new Vector2(1e6f,1e6f),max=-min;
   Include(bar.parent as RectTransform,cam,ref min,ref max);
   Include(bar,cam,ref min,ref max);
   if(guide&&guide.gameObject.activeSelf)Include(guide,cam,ref min,ref max);
   if(content&&content.parent)Include(content.parent as RectTransform,cam,ref min,ref max);
   var move=Fit(min,max,ChaosPose.ChatBounds());
   if(move.sqrMagnitude<.01f)return;
   Vector2 a,b;
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,min,cam,out a)||
      !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,min+move,cam,out b))return;
   adjusted=original+(b-a);panel.anchoredPosition=adjusted;shifted=true;
 }
 void Cancel(){confirm=false;until=0;statusUntil=0;if(cancel)cancel.gameObject.SetActive(false);}
 bool Busy(){return active!=null||!(bool)warm.GetValue(owner)||(bool)busy.GetValue(owner)||replies.Count>0;}
 void Feedback(string text){Cancel();status=text;statusUntil=Time.unscaledTime+1.65f;}
 void Refresh(){
   if(restoreCaret>0&&--restoreCaret==0&&editor&&editor.isFocused)editor.MoveTextEnd(false);
   PollGeneration();
   UpdateLoading();
   PositionChat();
   float now=Time.unscaledTime;
   for(int i=replies.Count-1;i>=0;i--)if(replies[i].IsCompleted)replies.RemoveAt(i);
   // Native layout compares incoming bubbles with the previous content height.
   // Wait for the new layout before allowing offscreen trimming.
   if(nativeTrim){
     bool reflow=count!=bubbles.Count||content.rect.height<=20f||(bool)Read(owner,"layoutDirty");
     if((bool)autoTrim.GetValue(owner)==reflow)autoTrim.SetValue(owner,!reflow);
     if(reflow)trim.SetValue(owner,-1);
   }
   bool waiting=Busy();
   if(waiting||count!=bubbles.Count){readyAt=now+.48f;count=bubbles.Count;if(confirm)Cancel();}
   if(confirm&&now>until)Cancel();
   bool note=now<statusUntil;
   bool any=bubbles.Count>0||model.chat.Count>1;
   bool show=loadIssue!=null||((bool)warm.GetValue(owner)&&(any||note||active!=null));
   if(bar.gameObject.activeSelf!=show)bar.gameObject.SetActive(show);
   if(!show)return;
   action.gameObject.SetActive(loadIssue==null);
   if(loadIssue!=null){cancel.gameObject.SetActive(false);draftBg.SetActive(false);return;}
   bool draftVisible=waiting&&editor&&!String.IsNullOrWhiteSpace(editor.text);
   draftBg.SetActive(draftVisible);
   if(waiting){action.GetComponent<RectTransform>().anchoredPosition=new Vector2(73,0);cancel.gameObject.SetActive(false);icon.SetActive(false);label.rectTransform.anchoredPosition=new Vector2(0,1);label.text=active!=null?"停止生成":"正在保存…";back.color=Milk;label.color=Rose;action.interactable=active!=null;return;}
   bool enabled=!waiting&&now>=readyAt&&any&&!note&&(!confirm||now>=confirmReady);
   action.interactable=enabled;
   cancel.gameObject.SetActive(confirm);
   action.GetComponent<RectTransform>().anchoredPosition=new Vector2(confirm?-73:73,0);
   cancel.GetComponent<RectTransform>().anchoredPosition=new Vector2(111,0);
   bool bin=!confirm&&!note;
   icon.SetActive(bin);label.rectTransform.anchoredPosition=new Vector2(bin?17:0,1);
   label.text=note?status:confirm?"确认清空":"清空对话";
   label.color=confirm?Color.white:Rose;
   back.color=confirm?Rose:Milk;
 }
 void Click(){
   if(active!=null){Interrupt("已停止生成");Refresh();return;}
   if(Busy()||Time.unscaledTime<readyAt||Time.unscaledTime<statusUntil)return;
   if(!confirm||Time.unscaledTime>until){confirm=true;confirmReady=Time.unscaledTime+.18f;until=Time.unscaledTime+6;Refresh();return;}
   try{
     if(Time.unscaledTime<confirmReady)return;
     string key=model.save;
     if(!string.IsNullOrEmpty(key)){
       if(key!="ChaosQ24")throw new InvalidOperationException("Unknown chat slot");
       string json=model.GetJsonSavePath(key),cache=model.GetCacheSavePath(key);
       if(Path.GetFileName(json)!="ChaosQ24.json"||Path.GetFileName(cache)!="ChaosQ24.cache")throw new IOException("Invalid slot");
       File.Delete(cache);File.Delete(json);
     }
     model.ClearChat();
     foreach(object bubble in bubbles)Call(bubble,"Destroy");
     bubbles.Clear();trim.SetValue(owner,-1);autoTrim.SetValue(owner,false);Call(owner,"UpdateBubblePositions");
     var scroll=Read(owner,"scrollRect") as ScrollRect;
     if(scroll){scroll.StopMovement();scroll.verticalNormalizedPosition=0;}
     Feedback("已清空");
   }catch(Exception e){Feedback("清空失败");Debug.LogWarning("[Chat37] clear failed "+e.GetType().Name);}
   Refresh();
 }
}



// Legacy UGUI Text cannot render supplementary glyphs. Display short aliases in
// this chat field and the bubbles, and use actual Unicode in the history/model.
public sealed class KaesiChatInput : InputField {
 static readonly Dictionary<int,string> tags=new Dictionary<int,string>{
   {0x1f60a,"微笑"},{0x1f642,"浅笑"},{0x1f600,"笑脸"},{0x1f601,"咧嘴笑"},{0x1f602,"笑哭"},{0x1f923,"笑倒"},
   {0x1f604,"开心"},{0x1f60d,"花痴"},{0x1f618,"飞吻"},{0x1f622,"落泪"},{0x1f62d,"大哭"},{0x1f914,"思考"},
   {0x1f97a,"可怜"},{0x1f973,"庆祝"},{0x1f44b,"挥手"},{0x1f44d,"赞"},{0x1f31f,"星星"},{0x1f495,"两颗心"},
   {0x1f9f6,"毛线球"},{0x1f31e,"太阳"},{0x1f319,"月亮"},{0x1f634,"睡觉"},{0x2764,"爱心"},{0x1f970,"喜爱"}
 };
 static string Tag(int n){string alias;return "["+(tags.TryGetValue(n,out alias)?alias:"U+"+n.ToString("X"))+"]";}
 public static bool NeedsAlias(char ch){return char.IsSurrogate(ch)||ch=='\u2764'||ch=='\ufe0f'||ch=='\u200d';}
 static int Point(char high,char low){return 65536+((high-0xd800)<<10)+(low-0xdc00);}
 public static string Display(string value){
   if(String.IsNullOrEmpty(value))return value;
   if(value.IndexOf('\ufe0f')>=0)value=value.Replace("\u2764\ufe0f","[红心]");
   System.Text.StringBuilder output=null;
   for(int i=0;i<value.Length;i++){
     char ch=value[i];if(!NeedsAlias(ch)){if(output!=null)output.Append(ch);continue;}
     if(output==null)output=new System.Text.StringBuilder(value.Substring(0,i));
     if(char.IsHighSurrogate(ch)&&i+1<value.Length&&char.IsLowSurrogate(value[i+1]))output.Append(Tag(Point(ch,value[++i])));
     else if(!char.IsSurrogate(ch))output.Append(Tag(ch));
   }
   return output==null?value:output.ToString();
 }
 static string Unicode(int n){
   if(n<=0xffff)return ((char)n).ToString();
   n-=0x10000;return new string(new char[]{(char)(0xd800+(n>>10)),(char)(0xdc00+(n&1023))});
 }
 public static string Decode(string s){
   if(String.IsNullOrEmpty(s)||s.IndexOf('[')<0)return s;
   s=s.Replace("[红心]","\u2764\ufe0f");
   foreach(var tag in tags)s=s.Replace("["+tag.Value+"]",Unicode(tag.Key));
   foreach(System.Text.RegularExpressions.Match match in new System.Text.RegularExpressions.Regex(@"\[U\+([A-F0-9]{4,6})\]").Matches(s)){
      int n=0;foreach(char c in match.Groups[1].Value)n=n*16+(c<='9'?c-'0':c-'A'+10);
      if((n>=0x10000&&n<=0x10ffff)||n==0x200d||n==0xfe0f)s=s.Replace(match.Value,Unicode(n));
   }
   return s;
 }
 char pending;
 protected override void Append(string value){
   pending='\0';
   if(!String.IsNullOrEmpty(value)&&value[0]=='\ufe0f'&&JoinHeart())value=value.Substring(1);
   if(!String.IsNullOrEmpty(value))base.Append(Display(value));
 }
 // Windows may deliver a heart and its variation selector on different frames.
 // Replace only the adjacent alias. Leave the suffix and other selections alone.
 bool JoinHeart(){
   const string plain="[爱心]";
   int end=selectionFocusPosition;
   if(readOnly||selectionAnchorPosition!=end||end<plain.Length||end>text.Length||text.Substring(end-plain.Length,plain.Length)!=plain)return false;
   selectionAnchorPosition=end-plain.Length;
   base.Append("[红心]");return true;
 }
 protected override void Append(char ch){
   if(char.IsHighSurrogate(ch)){pending=ch;return;}
   char high=pending;pending='\0';
   if(char.IsLowSurrogate(ch)){if(high!='\0')base.Append(Tag(Point(high,ch)));return;}
   if(ch=='\ufe0f'&&JoinHeart())return;
   if(NeedsAlias(ch)){base.Append(Tag(ch));return;}
   base.Append(ch);
 }
}
