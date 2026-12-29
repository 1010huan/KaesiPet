using Slider=UnityEngine.UI.Slider;
using Toggle=UnityEngine.UI.Toggle;
using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using H=UnityEngine.HumanBodyBones;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
// Local Mate Engine adaptation for Chaos Q. Leave all other models on the stock pose path.
public class ChaosPose {
 static ChaosPose current;
 Animator a;
 Transform root,hip,head;
 static void Log(string s){Debug.Log("[ChaosQ] "+s);}
 Transform B(H bone){return a.GetBoneTransform(bone);}
 // UniWindow uses desktop coordinates and measures Y from below. Keep the
 // grab point relative to both window dimensions even if the mouse is still
 // when Windows delivers a per-monitor resize. No change on same-size moves.
 public static bool ResizeDrag(Vector2 size,Vector2 cursor,Animator animator,bool hasSit,
     ref Vector2 prior,ref Vector2 grab,ref Vector2 target,ref Vector2 velocity){
   if(size.x<1||size.y<1||(prior.x==size.x&&prior.y==size.y))return false;
   Vector2 from=prior;prior=size;
   if(from.x<1||from.y<1)return false;
   grab.x=grab.x*size.x/from.x;
   grab.y=grab.y*size.y/from.y;
   target.x=cursor.x+grab.x;
   if(!(hasSit&&animator&&animator.GetBool("isWindowSit")))target.y=cursor.y+grab.y;
   velocity=Vector2.zero;
   return true;
 }
 public static void Frame(object host){
  var c=host as MonoBehaviour;
  if(!c || !c.gameObject.activeInHierarchy)return;
  if(current==null || current.root!=c.transform){
   Animator anim=c.GetComponent<Animator>();
   if(!anim || !anim.isHuman|| !anim.runtimeAnimatorController)return;
   if(anim.GetBoneTransform(H.Hips)==null||anim.GetBoneTransform(H.Hips).name!="下半身")return;
   bool match=false;
   foreach(var s in c.GetComponentsInChildren<SkinnedMeshRenderer>())if(s.name=="Silk"&&s.sharedMesh && s.sharedMesh.vertexCount==926)match=true;
   if(!match)return;
   if(current!=null){FlushWalkSettings();current.ReleaseGame();current.DisposeGlass();current.ReleaseBubbles();}current=new ChaosPose();current.root=c.transform;current.a=anim;
   current.hip=current.B(H.Hips);current.head=current.B(H.Head);
   Log("loaded "+c.name+" "+current.head.name);
   current.Init(c);try{current.SetupBubbles();}catch(Exception ex){Log("setup failed "+ex);}

  }
  current.UndoDeck();current.UndoGlass();current.Tick(c);current.FaceFrame();current.ClockStep();if(current.glassLive)current.DrawGlass(Camera.main);
 }

 bool pastry,wasResting;
 int repeats;
 readonly System.Random choice=new System.Random();
 // One choice per entry. Do not allow three identical props in succession.
 void Pick(){
  bool next=repeats>=2 ? !pastry : choice.Next(2)==0;
  if(!ball)next=true;
  repeats=next==pastry?repeats+1:1;pastry=next;
  Log("rest prop: "+(pastry?"macaron":"yarn"));
 }
 class Page{
  public RectTransform canvas,outer;
  public List<RectTransform> panels=new List<RectTransform>();
  public List<float> ys=new List<float>();
  public Page(Transform parent,string shell){
   canvas=parent as RectTransform;
   outer=parent.Find(shell) as RectTransform;
   if(!outer)return;
   foreach(Transform child in parent){
    var r=child as RectTransform;
    if(r&&Mathf.Abs(r.rect.width-650)<1){
     panels.Add(r);ys.Add(r.anchoredPosition.y-outer.anchoredPosition.y);
    }
   }
  }
  public void Fit(){
   if(!canvas||!outer||!canvas.gameObject.activeInHierarchy)return;
   var size=canvas.rect.size;
   if(size.x<100||size.y<100)return;
   // The desktop window can overhang a monitor. Fit each dialog into its
   // actual visible intersection, including when seated and pinned in place.
   float left=-size.x*.5f,right=-left,low=-size.y*.5f,high=-low;
   if(current!=null&&current.petWindow!=IntPtr.Zero&&Screen.width>0&&Screen.height>0){
     float l,r,b,t;current.VisibleArea(out l,out r,out b,out t);
     left=(l/Screen.width-.5f)*size.x;right=(r/Screen.width-.5f)*size.x;
     low=(b/Screen.height-.5f)*size.y;high=(t/Screen.height-.5f)*size.y;
   }
   float factor=Mathf.Min(1.50f,Mathf.Min((right-left)*.93f/650f,(high-low)*.914f/950f));
   float sign=current!=null&&current.menuSide!=0?current.menuSide:(outer.anchoredPosition.x<0?-1:1);
   float x=sign*Mathf.Min(495f,Mathf.Max(0,.5f*size.x-325*factor-32));
   x=Mathf.Clamp(x,left+336*factor,right-336*factor);
   float y=Mathf.Clamp(0,low+492*factor,high-492*factor);
   var scale=V.one*factor;
   for(int i=0;i<panels.Count;i++){
    var rt=panels[i];if(!rt)continue;
    var pos=new Vector2(x,y+ys[i]*factor/.80f);
    if(rt.localScale!=scale)rt.localScale=scale;
    if(rt.anchoredPosition!=pos)rt.anchoredPosition=pos;
   }
  }
 }
 List<Page> pages=new List<Page>();
 void Menus(){
  GameObject settings=null;
  foreach(var s in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())if(s.GetType().Name=="SettingsMenuPosition"){settings=s.gameObject;break;}
  if(!settings)return;
  foreach(string key in new[]{"SettingsMenuCanvas","BlendshapeMenuCanvas","AlarmMenuCanvas","DancePlayerMenuCanvas"}){
   var tr=settings.transform.Find(key);
   if(tr)pages.Add(new Page(tr,key=="AlarmMenuCanvas"?"OuterMenuAlarm":"OuterMenu"));
  }
  var panel=settings.transform.Find("SettingsMenuCanvas");
  if(panel)try{BindSettings(panel);}catch(Exception ex){Log("Settings actions "+ex);}
  Log("Large menus: "+pages.Count+"; random props");
 }
 // Both visible exit buttons follow the same normal Unity shutdown path.
 static void QuitPet(){FlushWalkSettings();Application.Quit();}
 // The title-bar cross only closes settings.
 static void BindSettings(Transform panel){
   var x=panel.Find("Main Menu/Viewport/Content/MenuPanel/Main Menu/Close App/Button");
   if(!x)throw new InvalidOperationException("Missing settings close control");
   var close=x.GetComponent<UnityEngine.UI.Button>();
   close.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
   close.onClick.AddListener(delegate{FlushWalkSettings();panel.gameObject.SetActive(false);});
   var footer=panel.Find("OuterMenu/FooterToggles");
   if(!footer||footer.Find("Quit KaesiPet"))return;
   var reset=footer.Find("ResetButton") as RectTransform;
   if(!reset||!reset.GetComponent<UnityEngine.UI.Image>())return;
   var quit=new GameObject("Quit KaesiPet",typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button));
   var rt=(RectTransform)quit.transform;rt.SetParent(footer,false);
   rt.anchorMin=reset.anchorMin;rt.anchorMax=reset.anchorMax;rt.pivot=reset.pivot;
   var bg=quit.GetComponent<UnityEngine.UI.Image>();var sample=reset.GetComponent<UnityEngine.UI.Image>();
   bg.sprite=sample.sprite;bg.type=sample.type;bg.color=new Color(1,.79f,.81f);
   var btn=quit.GetComponent<UnityEngine.UI.Button>();btn.targetGraphic=bg;
   btn.onClick.AddListener(QuitPet);
   var label=new GameObject("Quit caption",typeof(RectTransform),typeof(TMPro.TextMeshProUGUI)).GetComponent<TMPro.TextMeshProUGUI>();
   var lr=label.rectTransform;lr.SetParent(rt,false);lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;
   lr.anchoredPosition=lr.sizeDelta=Vector2.zero;label.raycastTarget=false;
   var src=reset.GetComponentInChildren<TMPro.TMP_Text>(true);if(src)label.font=src.font;
   label.text="退出桌宠";label.fontSize=25;label.alignment=TMPro.TextAlignmentOptions.Center;label.color=new Color(.36f,.05f,.12f);
   foreach(var name in new[]{"Models","Models_Go_Back","LoadModel","ResetButton","Quit KaesiPet"}){
     var b=footer.Find(name) as RectTransform;if(!b)continue;
     b.sizeDelta=new Vector2(132,70);b.anchoredPosition=new Vector2(name=="Quit KaesiPet"?219:name=="ResetButton"?73:name=="LoadModel"?-73:-219,reset.anchoredPosition.y);
   }
 }
 Material[] glaze;
 void Glaze(){
   var orig=sweet.sharedMaterials;
   glaze=new Material[orig.Length];
   for(int i=0;i<orig.Length;i++){
    var m=glaze[i]=new Material(orig[i]);
    m.SetFloat("_LightMinLimit",i==1?.565f:.695f);m.SetFloat("_LightMaxLimit",1.04f);
    m.SetFloat("_AsUnlit",.38f);m.SetFloat("_ShadowStrength",.76f);
    m.SetColor("_MainTexHSVG",i==1?new Color(0,.42f,1.62f,.2f):new Color(.047f,.098f,1.14f,.89f));
    m.SetColor("_Color",i==1?new Color(.98f,.067f,.135f,1):(i==0?new Color(1.10f,1.012f,.995f,1):new Color(1.06f,.936f,.936f,1)));
   }
   sweet.sharedMaterials=glaze;Log("Cherry cream "+orig.Length);
 }
 void Pastry(){
   float k=Mathf.SmoothStep(0,1,rest),wave=Mathf.Sin(Time.time*1.64f);
   hip.position=V.Lerp(hip.position,root.TransformPoint(new V(-.073f,.624f+.006f*wave,-.14f)),k);
   Pose(H.Hips,R(64,12,0),k);Pose(H.Spine,R(50,10,0),k);
   Pose(H.Chest,R(38,12,0),k);Pose(H.Neck,R(19,11,0),k);Pose(H.Head,R(5+wave,6,-9),k*.84f);
   for(int s=-1;s<=1;s+=2){
    bool left=s<0;
    Pose(left?H.LeftUpperLeg:H.RightUpperLeg,R(49+wave*2,15,3*s),k);
    Pose(left?H.LeftLowerLeg:H.RightLowerLeg,R(16,16,0),k);
    Pose(left?H.LeftFoot:H.RightFoot,R(13,15,0),k);
    Pose(left?H.LeftShoulder:H.RightShoulder,R(8,0,0),k);
    Q upper=R(0,-s*85,-s*19),lower=R(0,-s*124,-s*8);
    Pose(left?H.LeftUpperArm:H.RightUpperArm,upper,k);
    Pose(left?H.LeftLowerArm:H.RightLowerArm,lower,k);Pose(left?H.LeftHand:H.RightHand,lower,k);
   }
 }
 GameObject ball; Renderer sweet; float seat,rest,lean; int style; 
 static readonly int SitIndex=Animator.StringToHash("WindowSitIndex");
 VRM.VRMSpringBone cloth,train;
 List<Transform[]> folds=new List<Transform[]>();
 float adjustment;
 // Keep the original springs. Resolve the entrance motion after native physics, maintaining world-space inertia.
 VRM.VRMSpringBone longHair;
 Transform hairChest;
 readonly Dictionary<Transform,float> previousTilt=new Dictionary<Transform,float>();
 float hairAge,baseDrag,baseStiffness;
 VRM.VRMSpringBoneColliderGroup Guard(Transform parent,V offset,float radius){
  var tr=new GameObject("Chaos hair clearance").transform;
  tr.SetParent(parent,false);tr.localPosition=offset;
  var g=tr.gameObject.AddComponent<VRM.VRMSpringBoneColliderGroup>();
  g.Colliders=new[]{new VRM.VRMSpringBoneColliderGroup.SphereCollider{Offset=V.zero,Radius=radius}};
  return g;
 }
 void ArrangeHair(){
  hairChest=B(H.Chest);
  foreach(var g in root.GetComponentsInChildren<VRM.VRMSpringBone>()){
   if(g.m_comment!="Long hair")continue;
   foreach(var strand in g.RootBones){
    var part=strand;
    for(int n=0;n<8;n++){if(!part||part.childCount<1)return;part=part.GetChild(0);}
   }
   longHair=g;baseDrag=g.m_dragForce;baseStiffness=g.m_stiffnessForce;
   var guards=new List<VRM.VRMSpringBoneColliderGroup>(g.ColliderGroups);
   guards.Add(Guard(hairChest,new V(0,-.078f,-.035f),.116f));
   foreach(float side in new[]{-1f,1f}){
    guards.Add(Guard(hairChest,new V(side*.111f,.005f,-.035f),.105f));
    var arm=B(side<0?H.LeftUpperArm:H.RightUpperArm);
    var elbow=B(side<0?H.LeftLowerArm:H.RightLowerArm);
    guards.Add(Guard(arm,arm.InverseTransformPoint(elbow.position)*.38f,.084f));
    guards.Add(Guard(hip,new V(side*.073f,-.020f,-.052f),.112f));
    var leg=B(side<0?H.LeftUpperLeg:H.RightUpperLeg);
    var knee=B(side<0?H.LeftLowerLeg:H.RightLowerLeg);
    guards.Add(Guard(leg,leg.InverseTransformPoint(knee.position)*.61f+new V(0,0,-.038f),.099f));
   }
   g.ColliderGroups=guards.ToArray();
   // Keep the imported center for natural drag.
   g.m_updateType=VRM.VRMSpringBone.SpringBoneUpdateType.Manual;
   g.Setup(false);
   Log("Hair guard active: "+g.RootBones.Count+" chains");
  }
 }
 void HairStep(){
  if(!longHair||!longHair.enabled)return;
  float dt=Time.deltaTime;if(dt<=0)return;
  hairAge+=dt;
  float k=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10.5f,12f,hairAge));
  longHair.m_dragForce=baseDrag+.13f*k;
  longHair.m_stiffnessForce=baseStiffness+.58f*k;
  if(dt>.16f)longHair.Setup(false);
  longHair.ManualUpdate(Mathf.Min(dt,.04f));
  foreach(var b in longHair.RootBones){
   Transform p=b;
   for(int i=0;i<2;i++)p=p.GetChild(0);
   var mid=p.GetChild(0).GetChild(0).GetChild(0).GetChild(0).GetChild(0);
   var end=mid.GetChild(0);
   float reach=Mathf.Max(hairChest.InverseTransformPoint(mid.position).z+.323f,hairChest.InverseTransformPoint(end.position).z+.308f);
   float shoulder=hairChest.InverseTransformPoint(p.GetChild(0).GetChild(0).GetChild(0).position).z+.265f;
   float tilt=Mathf.Clamp(Mathf.Max((reach+.046f)*155f,(shoulder+.028f)*225f),0,18+26*k);
   tilt*=.38f+.62f*k;
   float last;
   if(previousTilt.TryGetValue(b,out last))tilt=Mathf.Lerp(last,tilt,1-Mathf.Exp(-dt*(tilt>last?40:17)));
   previousTilt[b]=tilt;
   for(int i=0;i<4;i++){
    p.rotation=Q.AngleAxis(tilt*(i==0?.32f:i==1?.35f:i==2?.21f:.12f),hairChest.right)*p.rotation;
    p=p.GetChild(0);
   }
  }
 }


 // Q2 only. Keep the base VRM and the avatar's normal expression controls intact.
 SkinnedMeshRenderer tapFace;
 readonly int[][] reactions={new[]{34,44},new[]{39,60},new[]{38,66},new[]{37,68,71},new[]{36,64},new[]{71}};
 readonly float[] heldWeights=new float[80];
 readonly int[] choices={0,1,2,3,4,5,6};
 readonly System.Random pickFace=new System.Random();
 int leftFaces,previousFace=-1;
 bool faceHeld,tapApplied;
 GameObject tinyFang;
 void FaceInit(){
  foreach(var s in root.GetComponentsInChildren<SkinnedMeshRenderer>()){
   if(s.name!="Face"||!s.sharedMesh||s.sharedMesh.blendShapeCount!=80)continue;
   if(s.sharedMesh.GetBlendShapeName(44)!="よだれ"||s.sharedMesh.GetBlendShapeName(66)!="口牙")continue;
   tapFace=s;Log("Glass34 ready: eye pause for glass only");break;
  }
 }
 void BuildFang(){
  var mesh=new Mesh();
  mesh.vertices=new[]{new V(-.011f,.0537f,.218f),new V(-.020f,.0407f,.214f),new V(-.022f,.0404f,.214f),new V(-.028f,.047f,.216f),new V(-.024f,.051f,.217f)};
  mesh.triangles=new[]{0,1,2,0,2,3,0,3,4,2,1,0,3,2,0,4,3,0};
  mesh.RecalculateNormals();mesh.RecalculateBounds();
  var mat=new Material(root.Find("Body").GetComponent<SkinnedMeshRenderer>().sharedMaterial);
  foreach(var name in new[]{"_MainTex","_ShadeTexture","_EmissionMap"})mat.SetTexture(name,Texture2D.whiteTexture);
  mat.SetColor("_Color",new Color(1,.98f,.98f));mat.SetColor("_ShadeColor",Color.white);mat.SetFloat("_OutlineWidth",0);
  tinyFang=new GameObject("Q2 tooth");tinyFang.transform.SetParent(head,false);
  tinyFang.AddComponent<MeshFilter>().sharedMesh=mesh;tinyFang.AddComponent<MeshRenderer>().sharedMaterial=mat;
 }
 bool OnCheek(Camera cam,Vector2 pos){
  V center=cam.WorldToScreenPoint(head.TransformPoint(new V(0,.128f,.20f)));
  V x=cam.WorldToScreenPoint(head.TransformPoint(new V(.218f,.128f,.20f)))-center;
  V y=cam.WorldToScreenPoint(head.TransformPoint(new V(0,.282f,.20f)))-center;
  float det=x.x*y.y-x.y*y.x;if(center.z<=0||Mathf.Abs(det)<4)return false;
  float dx=pos.x-center.x,dy=pos.y-center.y;
  float u=(dx*y.y-dy*y.x)/det,v=(dy*x.x-dx*x.y)/det;
  return u*u+v*v<=1;
 }
 void ClearTap(){
  if(!tapApplied)return;
  if(tapFace)for(int i=0;i<80;i++)tapFace.SetBlendShapeWeight(i,heldWeights[i]);
  if(tinyFang)tinyFang.SetActive(false);
  tapApplied=false;
 }
 void ChooseFace(){
  if(leftFaces==0)leftFaces=choices.Length;
  int index=pickFace.Next(leftFaces);
  if(choices[index]==previousFace&&leftFaces>1)index=(index+1+pickFace.Next(leftFaces-1))%leftFaces;
  previousFace=choices[index];choices[index]=choices[--leftFaces];choices[leftFaces]=previousFace;

  if(previousFace==2&&!tinyFang)BuildFang();
 }
 void FaceInput(Camera cam,Vector2 pos,bool down,bool held,bool big,bool blocked){
  if(!big||blocked||!cam||!held)faceHeld=false;
  else if(down){faceHeld=(glassLive&&glassReach>.45f)?GlassHit(pos):OnCheek(cam,pos);if(faceHeld)ChooseFace();}
  GlassStep(big&&cam,blocked,pos,down,held);
 }
 Material[] normalEyes,iconEyes; Material invisible;
 Material faceSkin;
 float savedLine;
 void EyeMode(bool icon){
  if(icon&&normalEyes==null){
   normalEyes=tapFace.sharedMaterials;
   iconEyes=(Material[])normalEyes.Clone();
   if(!invisible){
    invisible=new Material(normalEyes[6]);
    var blank=new Texture2D(1,1,TextureFormat.RGBA32,false);
    blank.SetPixel(0,0,Color.clear);blank.Apply();
    invisible.SetTexture("_MainTex",blank);invisible.SetColor("_Color",Color.clear);invisible.SetFloat("_Cutoff",.95f);
   }
   foreach(int i in new[]{0,1,2,4,7,8})iconEyes[i]=invisible;
   faceSkin=normalEyes[5];savedLine=faceSkin.GetFloat("_OutlineWidth");
   faceSkin.SetFloat("_OutlineWidth",0);
   tapFace.sharedMaterials=iconEyes;
  }else if(!icon&&normalEyes!=null){
   faceSkin.SetFloat("_OutlineWidth",savedLine);
   tapFace.sharedMaterials=normalEyes;normalEyes=null;
  }
 }


 // Glass34: only pause the Q2 eye pass, not the head/spine passes or persisted settings.
 public static bool PauseGlassEyes(Animator owner,Transform leftDriver,Transform rightDriver){
   var pet=current;
   if(pet==null||!pet.glassLive||!owner||owner!=pet.a||!owner.GetBool("isBigScreen"))return false;
   // Clear smoothing history. On exit the regular driver eases out from straight ahead.
   if(leftDriver)leftDriver.localRotation=Q.identity;
   if(rightDriver)rightDriver.localRotation=Q.identity;
   pet.CenterGlassEyes();
   return true;
 }
 Transform gazeL,gazeR;
 void CenterGlassEyes(){
   if(!gazeL)gazeL=B(H.LeftEye);
   if(!gazeR)gazeR=B(H.RightEye);
   if(gazeL)gazeL.localRotation=Q.identity;
   if(gazeR)gazeR.localRotation=Q.identity;
 }

 // Glass33. Render-only pose on the Q2 rig. No writes to the avatar asset.
 const int GlassIndex=6;
 float glassAt,glassDelay,glassAge,glassReach,glassPush,glassExit=-1,glassOutWeight,glassOutPush;
 bool glassBig,glassLive,glassHand,glassDrawn;
 int glassSide;
 Vector2 glassMouse;
 V glassC,glassX,glassY;
 bool GlassHit(Vector2 pos){
   if(!glassLive||glassReach<.2f)return false;
   float det=glassX.x*glassY.y-glassX.y*glassY.x;
   if(Mathf.Abs(det)<4)return false;
   float dx=pos.x-glassC.x,dy=pos.y-glassC.y;
   float u=(dx*glassY.y-dy*glassY.x)/det,v=(dy*glassX.x-dx*glassX.y)/det;
   return u*u+v*v<=1;
 }
 readonly System.Random glassRnd=new System.Random();
 Mesh glassOriginal,glassMesh;
 V[] glassBase,glassVerts,glassDelta;
 GameObject glassMark;
 Texture2D glassTex;
 Material glassInk;
 V glassHipP,glassHeadScale; Q glassChestQ,glassNeckQ;
 Q glassHeadQ;
 readonly float[] glassWeights=new float[80];
 readonly Transform[] glassArms=new Transform[8];
 readonly Q[] glassRot=new Q[8];
 static float GStep(float t){return Mathf.SmoothStep(0,1,Mathf.Clamp01(t));}
 static float GBell(float x,float y){return Mathf.Exp(-x*x-y*y);}
 void WaitGlass(bool first){
   glassDelay=Time.unscaledTime+(first?11f:23f)+(float)glassRnd.NextDouble()*(first?9f:19f);
 }
 void BeginGlass(bool manual){
   glassSide=glassRnd.Next(2)==0?-1:1;
   glassAt=Time.unscaledTime;glassExit=-1;glassLive=true;glassHand=manual;
   glassReach=glassPush=0;
   if(!glassMesh)BuildGlass();
   SculptGlass();
 }
 void EndGlass(){
   glassLive=false;glassReach=glassPush=0;glassExit=-1;
   if(glassMark)glassMark.SetActive(false);
 }
 void GlassStep(bool big,bool blocked,Vector2 pos,bool down,bool held){
   float now=Time.unscaledTime;
   if(!big||blocked){glassBig=false;EndGlass();return;}
   if(!glassBig){glassBig=true;glassMouse=pos;WaitGlass(true);}
   bool moved=(pos-glassMouse).sqrMagnitude>16;
   if(moved)glassMouse=pos;
   bool busy=held||Input.GetMouseButton(1)||Input.GetMouseButton(2)||Mathf.Abs(Input.mouseScrollDelta.y)>.001f;
   bool manual=faceHeld&&previousFace==GlassIndex;
   if(down){
     EndGlass();
     if(manual)BeginGlass(true);
   }
   if(busy||moved)WaitGlass(true);
   if(!glassLive){
     if(now<glassDelay||busy||moved)return;
     BeginGlass(false);
   }
   glassAge=now-glassAt;
   if(glassExit<0 && (glassHand?!manual:(glassAge>2.35f||busy||moved))){
     glassExit=now;glassOutWeight=glassReach;glassOutPush=glassPush;WaitGlass(false);
   }
   if(glassExit>=0){
     float f=(now-glassExit)/(glassHand?.19f:.50f);
     glassReach=glassOutWeight*(1-GStep(f));
     glassPush=glassOutPush*(1-GStep(f*1.8f));
     if(f>=1)EndGlass();
     return;
   }
   float t=glassHand?(.078f+glassAge*2.15f):glassAge;
   glassReach=GStep(t/.46f);
   // Tutorial keys 1,5,10,14,20. Elastic impulse over the held compression.
   float f1=(t-.30f)*24;
   float spring=f1<4?GStep(f1/4):f1<9?1-.85f*GStep((f1-4)/5):f1<13?.15f+.33f*GStep((f1-9)/4):.48f*(1-GStep((f1-13)/6));
   glassPush=.72f*GStep(f1/4)+.28f*spring;
 }
 void BuildGlass(){
   glassOriginal=tapFace.sharedMesh;
   glassMesh=UnityEngine.Object.Instantiate(glassOriginal);
   glassMesh.name="Q2 glass | temporary";
   glassBase=glassOriginal.vertices;glassVerts=new V[glassBase.Length];glassDelta=new V[glassBase.Length];
   int i=0;
   foreach(H b in new[]{H.RightShoulder,H.RightUpperArm,H.RightLowerArm,H.RightHand,H.LeftShoulder,H.LeftUpperArm,H.LeftLowerArm,H.LeftHand})glassArms[i++]=B(b);
   // Edge tint and two small reflected lights. Actual volume comes from the face vertices.
   var sh=Shader.Find("Sprites/Default");if(!sh)return;
   glassTex=new Texture2D(192,160,TextureFormat.RGBA32,false);
   var pix=new Color[192*160];
   for(int v=0;v<160;v++)for(int u=0;u<192;u++){
     float x=(u-95.5f)/96,y=(v-79.5f)/80;
     float r=Mathf.Sqrt(x*x+y*y);
     float hue=.34f*GBell(x*1.42f,y*1.42f)+.08f*GBell((r-.69f)*11f,0);
     float light=.88f*GBell((r-.63f)*42f,(y-.42f)*7f)*GStep(-x*5f)
               +.97f*GBell((x+.30f)*26,(y-.55f)*31)+.73f*GBell((x-.49f)*25,(y+.46f)*30);
     var c=Color.Lerp(new Color(1,.33f,.36f),new Color(1,.99f,.94f),Mathf.Min(1,light*2));
     c.a=(hue+light*(1-hue))*GStep((1-r)*6);
     pix[v*192+u]=c;
   }
   glassTex.SetPixels(pix);glassTex.Apply();
   glassInk=new Material(sh);glassInk.mainTexture=glassTex;
   glassMark=GameObject.CreatePrimitive(PrimitiveType.Quad);
   glassMark.name="Q2 glass | cheek light";glassMark.layer=tapFace.gameObject.layer;
   var col=glassMark.GetComponent<Collider>();if(col)UnityEngine.Object.Destroy(col);
   glassMark.transform.SetParent(head,false);glassMark.GetComponent<Renderer>().sharedMaterial=glassInk;
   glassMark.SetActive(false);
 }
 void SculptGlass(){
   for(int i=0;i<glassBase.Length;i++){
     V p=glassBase[i];float x=glassSide*p.x,y=p.y,z=p.z;
     float skin=GStep((z-.083f)*18);
     float bulge=GBell((x-.124f)/.088f,(y-.835f)/.057f)*skin;
     float lid=GBell((x-.112f)/.075f,(y-.89f)/.044f)*skin;
     float nose=GBell(x/.029f,(y-.846f)/.022f)*skin;
     float dx=bulge*(.017f+.012f*Mathf.Clamp((x-.116f)/.06f,-1,1));
     float dy=.011f*lid+.005f*bulge+.004f*nose;
     float dz=(.174f-.47f*(x+dx-.102f)-z)*GStep(bulge*1.55f)-.011f*nose;
     glassDelta[i]=new V(glassSide*dx,dy,dz);
   }
 }
 void DrawGlass(Camera cam){
   if(!cam)return;
   if(!glassLive||glassReach<=0||glassDrawn||!glassMesh||!a.GetBool("isBigScreen"))return;
   float k=glassReach,p=glassPush,s=glassSide;
   Transform ch=B(H.Chest),neck=B(H.Neck);
   glassHipP=hip.localPosition;glassChestQ=ch.localRotation;glassNeckQ=neck.localRotation;
   glassHeadQ=head.localRotation;glassHeadScale=head.localScale;
   for(int i=0;i<8;i++)glassRot[i]=glassArms[i].localRotation;
   for(int i=0;i<80;i++)glassWeights[i]=tapFace.GetBlendShapeWeight(i);
   glassDrawn=true;
   CenterGlassEyes(); // Covers entry even when eye tracking runs before the pose.
   float slow=Mathf.Sin(glassAge*3.1f);
   var ct=cam.transform;
   ch.rotation=Q.Slerp(ch.rotation,ct.rotation*Q.Euler(-2,180-s*3,-s*3),k);
   neck.localRotation=Q.Slerp(neck.localRotation,Q.Euler(1,-s*9,-s*3),k);
   Q target=ct.rotation*Q.Euler(-4+slow,180-s*(21+5*p),-s*(5+4*p+slow));
   head.rotation=Q.Slerp(head.rotation,target,k);
   head.localScale*=1+.045f*k+.025f*p;
   V center=head.TransformPoint(new V(.065f*s,.116f,.18f));
   V offset=ct.InverseTransformPoint(center);
   hip.position+=k*(ct.right*(-offset.x*.94f)+ct.up*(-offset.y*.95f+.05f*cam.orthographicSize)+ct.forward*(-.04f));
   glassC=cam.WorldToScreenPoint(head.TransformPoint(new V(0,.128f,.20f)));
   glassX=cam.WorldToScreenPoint(head.TransformPoint(new V(.218f,.128f,.20f)))-glassC;
   glassY=cam.WorldToScreenPoint(head.TransformPoint(new V(0,.282f,.20f)))-glassC;
   for(int side=-1;side<=1;side+=2){
     bool high=side!=glassSide;
     float ex=high?.220f:.136f,ey=high?.030f:.013f,ez=high?.126f:.186f;
     V elbow=new V(ex*side,ey,ez);
     V goal=new V((high?.215f:.106f)*side,high?.228f:.133f,high?.239f:.335f);
     float armK=high?1-(1-k)*(1-k):GStep(k);
     Arm(ch,side,elbow,goal,armK);
     Transform hand=glassArms[side>0?3:7];
     Q palm=Along(new V((high?.09f:-.49f)*side,1,.20f).normalized*side,new V(0,0,-1));
     hand.rotation=Q.Slerp(hand.rotation,ch.rotation*palm,armK);
   }
   for(int i=0;i<glassBase.Length;i++)glassVerts[i]=glassBase[i]+glassDelta[i]*p;
   glassMesh.vertices=glassVerts;
   tapFace.sharedMesh=glassMesh;
   for(int i=0;i<80;i++)tapFace.SetBlendShapeWeight(i,i>=76?0:glassWeights[i]*(1-k));
   float squint=Mathf.Min(1,p*1.39f);
   tapFace.SetBlendShapeWeight(s>0?21:20,100*squint);
   tapFace.SetBlendShapeWeight(6,72*k);
   tapFace.SetBlendShapeWeight(s>0?20:21,24*p);
   tapFace.SetBlendShapeWeight(s>0?23:22,glassWeights[18]*k);
   tapFace.SetBlendShapeWeight(64,100*k);
   if(glassMark){
     glassInk.SetColor("_Color",new Color(1,1,1,Mathf.Min(1,p*1.35f)));
     var tr=glassMark.transform;
     tr.localPosition=new V(s*.106f,.084f,.206f);
     tr.rotation=ct.rotation;
     tr.localScale=new V(s*.164f,.112f,1)*(.63f+.37f*p);
     glassMark.SetActive(p>.01f);
   }
 }
 void UndoGlass(){
   if(!glassDrawn)return;
   glassDrawn=false;
   if(glassMark)glassMark.SetActive(false);
   if(head&&a&&hip){hip.localPosition=glassHipP;B(H.Chest).localRotation=glassChestQ;B(H.Neck).localRotation=glassNeckQ;head.localRotation=glassHeadQ;head.localScale=glassHeadScale;}
   for(int i=0;i<8;i++)if(glassArms[i])glassArms[i].localRotation=glassRot[i];
   if(tapFace&&tapFace.sharedMesh==glassMesh){
     tapFace.sharedMesh=glassOriginal;
     for(int i=0;i<80;i++)tapFace.SetBlendShapeWeight(i,glassWeights[i]);
   }
 }
 void DisposeGlass(){
   UndoGlass();EndGlass();
   if(glassMark)UnityEngine.Object.Destroy(glassMark);
   if(glassInk)UnityEngine.Object.Destroy(glassInk);
   if(glassTex)UnityEngine.Object.Destroy(glassTex);
   if(glassMesh)UnityEngine.Object.Destroy(glassMesh);
 }


 void FaceFrame(){
  if(!tapFace)return;
  ClearTap();
  bool big=a.GetBool("isBigScreen");
  FaceInput(Camera.main,Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButton(0),big,big&&(MenuVisible()||(pop&&pop.gameObject.activeInHierarchy)));
  EyeMode(faceHeld&&previousFace>=0&&previousFace<5); if(!faceHeld||previousFace<0||previousFace==GlassIndex)return;
  for(int i=0;i<80;i++)heldWeights[i]=tapFace.GetBlendShapeWeight(i);
  tapApplied=true;
  ApplyTap();
 }
 void ApplyTap(){
  if(!tapApplied||!tapFace)return;
  if(previousFace!=5)for(int i=0;i<80;i++)tapFace.SetBlendShapeWeight(i,0);
  foreach(int i in reactions[previousFace])tapFace.SetBlendShapeWeight(i,100);
  if(tinyFang)tinyFang.SetActive(previousFace==2);
 }
 static void RefreshTap(Camera cam){if(current!=null&&current.tapFace&&current.a&&cam==Camera.main){if(current.tapApplied)current.ApplyTap();}}
 static void ReturnTap(Camera cam){if(current!=null&&cam==Camera.main){current.UndoDeck();current.UndoGlass();if(current.tapApplied)current.ClearTap();}}


 void Init(MonoBehaviour c){
  Application.quitting-=FlushWalkSettings;Application.quitting+=FlushWalkSettings;
  LoadGame();FaceInit();Camera.onPreCull-=RefreshTap;Camera.onPreCull+=RefreshTap;Camera.onPostRender-=ReturnTap;Camera.onPostRender+=ReturnTap;
  ArrangeHair();
  var field=c.GetType().GetField("windowSitYOffset");
  if(field!=null)adjustment=(float)field.GetValue(c);
  foreach(var g in root.GetComponentsInChildren<VRM.VRMSpringBone>())if(g.m_comment=="Front silk"){
    cloth=g;
    foreach(var start in g.RootBones){
     Transform[] chain=new Transform[8];chain[0]=start;
     for(int i=1;i<8;i++)chain[i]=chain[i-1].GetChild(0);
     folds.Add(chain);
    }
  }
  foreach(var g in root.GetComponentsInChildren<VRM.VRMSpringBone>())if(g.m_comment=="Back silk")train=g;
  Menus();try{CreateBall();}catch(Exception ex){Log("Ball fallback "+ex);}
 }
 void CreateBall(){
  string path=Path.Combine(Application.streamingAssetsPath,"Wool");
  var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
  if(!tex.LoadImage(File.ReadAllBytes(path+".png")))return;
  var mesh=new Mesh();
  using(var r=new BinaryReader(File.OpenRead(path+".qmesh"))){
   int n=r.ReadInt32(),nf=r.ReadInt32();
   if(n<100||n>10000||nf<100||nf>22000)return;
   var v=new V[n];var uv=new Vector2[n];var f=new int[nf*3];
   for(int i=0;i<n;i++){v[i]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());}
   for(int i=0;i<f.Length;i++)f[i]=r.ReadInt32();
   mesh.vertices=v;mesh.uv=uv;mesh.triangles=f;mesh.RecalculateNormals();mesh.RecalculateBounds();
  }
  var mat=new Material(root.Find("Body").GetComponent<SkinnedMeshRenderer>().sharedMaterial);
  mat.SetTexture("_MainTex",tex);mat.SetTexture("_ShadeTexture",tex);mat.SetTexture("_EmissionMap",tex);mat.SetFloat("_OutlineWidth",.002f);
  ball=new GameObject("Chaos yarn");ball.SetActive(false);ball.transform.SetParent(root,false);
  ball.AddComponent<MeshFilter>().sharedMesh=mesh;ball.AddComponent<MeshRenderer>().sharedMaterial=mat;
  Log("Yarn ready "+mesh.vertexCount+" folds="+folds.Count);
 }
 static bool IsOurs(object o){return current!=null&&current.root&&((MonoBehaviour)o).transform==current.root;}
 public static float Depth(float old,object host){return IsOurs(host)?4.65f:old;}
 public static V Seat(V old,object host){
  if(!IsOurs(host))return old;
  var u=current;
  if(!u.a.GetBool("isWindowSit"))return old;
  float h=Mathf.Lerp(.35f,.302f,u.lean);
  old.y=u.root.TransformPoint(V.up*(h+u.adjustment)).y;
  // PinToTarget owns the snapped window. Project the lowest visible part
  // of the pose, leaving a small margin for the feet or the trailing hair.
  if(u.a.GetBool("isTaskbarSit")&&!u.a.GetBool("isDragging")){
    var cam=Camera.main;
    if(cam){
      var p=cam.WorldToScreenPoint(old);
      float low=cam.WorldToScreenPoint(u.root.TransformPoint(V.up*Mathf.Lerp(.145f,.01f,u.lean))).y;
      if(p.z>0){p.y=Mathf.Max(0,low-6);old=cam.ScreenToWorldPoint(p);}
    }
  }
  return old;
 }
 static Q R(float x,float y,float z){return Q.Euler(x,y,z);}
 void Pose(H bone,Q rot,float k){Transform b=B(bone);b.rotation=Q.Slerp(b.rotation,root.rotation*rot,k);}
 void Tick(MonoBehaviour host){
  foreach(var page in pages)page.Fit();
  bool mac=a.GetCurrentAnimatorStateInfo(0).IsName("Sitting");
  if(mac&&!wasResting)Pick();
  wasResting=mac;
  float step=Mathf.Min(Time.unscaledDeltaTime,.05f);
  if((mac||a.GetBool("isSitting"))&&!sweet){
    foreach(var r in UnityEngine.Object.FindObjectsOfType<Renderer>())if(r.name=="Macaroon"&&r.transform.parent&&r.transform.parent.name=="BarObject"){sweet=r;Glaze();break;}
  }
  if(sweet)sweet.enabled=pastry && mac;
  rest=Mathf.MoveTowards(rest,mac?1:0,step*4.4f);
  if(ball)ball.SetActive(!pastry && rest>0);
  bool seated=a.GetBool("isWindowSit")&&!mac;
  if(seated)style=Mathf.RoundToInt(a.GetFloat(SitIndex));
  bool side=style==10||style==12||style==5||style==13||style==14;
  seat=Mathf.MoveTowards(seat,seated?1:0,step*4.4f);
  lean=Mathf.MoveTowards(lean,side?1:0,step*3.8f);
  NavigationUI();Bubbles();GameState(step);Roam(host,step);Theme();
  Cheek(step);
  if(seat>0)Sit();
  if(rest>0){if(pastry)Pastry();else Cuddle();}
  ShowDeck();HairStep();
  if(train){
   train.m_updateType=VRM.VRMSpringBone.SpringBoneUpdateType.Manual;
   train.ManualUpdate(Time.deltaTime);
   if(rest>0)foreach(var first in train.RootBones){
    var tip=first;int j=0;
    while(tip){
     Q hang=root.rotation*R(j==0?31:(j==1?21:10+Mathf.Sin(Time.time*2+j)*3),37,0);
     tip.rotation=Q.Slerp(tip.rotation,hang,.88f*rest);
     tip=tip.childCount>0?tip.GetChild(0):null;j++;
    }
   }
  }
  if(cloth){
   cloth.m_updateType=VRM.VRMSpringBone.SpringBoneUpdateType.Manual;
   cloth.ManualUpdate(Time.deltaTime);Silk();
  }
 }

 // Q2: support the cheek in the turning idle. Work in chest space so the
 // elbow stays on the supporting palm through the entire turn.
 static readonly int IdleKey=Animator.StringToHash("IdleIndex");
 float support;
 static Q Aim(V from,V to){
   from=from.normalized;to=to.normalized;
   V v=V.Cross(from,to);float w=1+V.Dot(from,to);
   if(w<1e-6f){
     V p=V.Cross(from,Mathf.Abs(from.y)<.9f?V.up:V.right).normalized;
     return new Q(p.x,p.y,p.z,0);
   }
   float s=1/Mathf.Sqrt(Mathf.Max(1e-9f,V.Dot(v,v)+w*w));
   return new Q(v.x*s,v.y*s,v.z*s,w*s);
 }
 static Q Along(V axis,V up){
   Q x=Aim(V.right,axis);
   V y=(up-axis*V.Dot(up,axis)).normalized;
   return Aim(x*V.up,y)*x;
 }
 void Cheek(float dt){
   // Base layer PET_IDLE blend tree, slot 1 = PET_IDLE_UPDATE2_01.
   bool inIdle=a.GetCurrentAnimatorStateInfo(0).shortNameHash==2081823275;
   float amount=0;
   Transform chest=B(H.Chest);
   if(inIdle && !moving && seat<=0 && rest<=0 && a.GetBool("isIdle")){
     float w=Mathf.Clamp01(1-Mathf.Abs(a.GetFloat(IdleKey)-1));
     if(w>0){
      V fore=Q.Inverse(chest.rotation)*(B(H.RightHand).position-B(H.RightLowerArm).position).normalized;
      amount=w*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.03f,.75f,fore.y));
     }
   }
   support=Mathf.MoveTowards(support,amount,dt*3.25f);
   if(support<=0)return;
   float k=Mathf.SmoothStep(0,1,support);
   Q hLocal=Q.Inverse(chest.rotation)*head.rotation;
   V rot=hLocal.eulerAngles;
   float nod=Mathf.DeltaAngle(0,rot.x),look=Mathf.DeltaAngle(0,rot.y),tilt=Mathf.DeltaAngle(0,rot.z);
   head.rotation=Q.Slerp(head.rotation,chest.rotation*R(11+nod*.34f,look*.70f,9+tilt*.52f),k);
   V chin=chest.InverseTransformPoint(head.TransformPoint(new V(.129f,.044f,.161f)));
   V elbow=new V(Mathf.Clamp(chin.x-.081f,.013f,.063f),0,.152f);
   float rise=Mathf.Sqrt(Mathf.Max(.014f,.199f*.199f-(chin-elbow).x*(chin-elbow).x-(chin-elbow).z*(chin-elbow).z));
   elbow.y=Mathf.Clamp(chin.y-rise,-.035f,.024f);
   // Raise the left elbow 22 mm in avatar space while keeping the palm contact.
   V shelf=elbow+new V(-.008f,-.045f,.018f);
   Arm(chest,1,elbow,chin,k);
   Arm(chest,-1,shelf+new V(-.155f,-.020f,-.029f),shelf,k);
 }
 void Arm(Transform frame,int side,V e,V target,float k){
   bool r=side>0;
   Transform shoulder=B(r?H.RightShoulder:H.LeftShoulder),upper=B(r?H.RightUpperArm:H.LeftUpperArm);
   Transform lower=B(r?H.RightLowerArm:H.LeftLowerArm),hand=B(r?H.RightHand:H.LeftHand);
   V origin=frame.InverseTransformPoint(shoulder.position);
   float a1=upper.localPosition.magnitude,a2=lower.localPosition.magnitude;
   V axis=(e-origin).normalized;
   float dist=Mathf.Clamp((e-origin).magnitude,.06f,a1+a2-.002f);
   float mid=(dist*dist+a1*a1-a2*a2)/(2*dist);
   V pole=new V(side,.14f,-.24f);
   V arm=origin+axis*mid+(pole-axis*V.Dot(axis,pole)).normalized*Mathf.Sqrt(a1*a1-mid*mid);
   e=origin+axis*dist;
   V ua=(e-arm).normalized;
   V fa=(target-e).normalized;
   V normal=-side*V.Cross(ua,fa).normalized;
   Q q0=Aim(upper.localPosition,arm-origin);
   Q q1=Along(ua*side,normal);
   Q q2=Along(fa*side,normal);
   V palm=(fa+(r?new V(.12f,0,-.11f):new V(0,.12f,-.09f))).normalized;
   Q q3=Along(palm*side,r?new V(.85f,0,1):new V(0,-1,.38f));
   shoulder.localRotation=Q.Slerp(shoulder.localRotation,Q.Inverse(shoulder.parent.rotation)*frame.rotation*q0,k);
   upper.localRotation=Q.Slerp(upper.localRotation,Q.Inverse(q0)*q1,k);
   lower.localRotation=Q.Slerp(lower.localRotation,Q.Inverse(q1)*q2,k);
   hand.localRotation=Q.Slerp(hand.localRotation,Q.Inverse(q2)*q3,k);
 }

 void Sit(){
  float f=Time.time*1.72f;
  float k=Mathf.SmoothStep(0,1,seat),l=Mathf.SmoothStep(0,1,lean);
  float dir=(style==0||style==3||style==7||style==9)?1:(style==2?0:-1);
  float yaw=dir*(10f+(style%4)*2f), bob=Mathf.Sin(f)*.005f;
  V p=V.Lerp(new V(0,.48f+bob,0),new V(-.18f,.585f+bob,0),l);
  hip.position=V.Lerp(hip.position,root.TransformPoint(p),k);
  Q frame=Q.Slerp(R(0,yaw,0),R(0,-15,-75),l);
  Pose(H.Hips,frame*R(-6,0,0),k);
  Pose(H.Spine,frame*R(-3,0,0),k);
  Pose(H.Chest,frame*R(1,0,dir*3),k);
  Pose(H.Neck,frame*R(2,0,3),k);
  Pose(H.Head,Q.Slerp(R(6,yaw*.4f,dir*6+Mathf.Sin(f)*2),R(1,-6,-56+Mathf.Sin(f)*2),l),k*(.78f+.16f*l));
  for(int s=-1;s<=1;s+=2){
   bool left=s<0;
   float kick=Mathf.Sin(f*(1.35f+.13f*(style%4))+s)*7;
   Pose(left?H.LeftUpperLeg:H.RightUpperLeg,frame*R(-81+4*s*dir+23*l,0,s*2),k);
   Pose(left?H.LeftLowerLeg:H.RightLowerLeg,frame*R(-7+kick+16*l,0,-s*4),k);
   Pose(left?H.LeftFoot:H.RightFoot,frame*R(4+kick+15*l,0,-s*3),k);
   Pose(left?H.LeftShoulder:H.RightShoulder,frame,k);
   Q ua=frame*R(0,0,-s*(67+2*Mathf.Sin(f)))*R(0,-s*8,0);
   Q fa=frame*R(0,0,-s*73)*R(0,-s*29,0);
   if((style==0||style==8||style==4) && s==1){ua=frame*R(0,0,-65)*R(0,-42,0);fa=frame*R(0,0,50)*R(0,-127,0);}
   if(s==1){ua=Q.Slerp(ua,R(0,0,-15)*R(0,-48,0),l);fa=Q.Slerp(fa,R(0,0,12)*R(0,-42,0),l);}
   else {ua=Q.Slerp(ua,frame*R(0,0,65)*R(0,46,0),l);fa=Q.Slerp(fa,frame*R(0,0,122)*R(0,69,0),l);}
   Pose(left?H.LeftUpperArm:H.RightUpperArm,ua,k);
   Pose(left?H.LeftLowerArm:H.RightLowerArm,fa,k);
   Pose(left?H.LeftHand:H.RightHand,fa,k);
  }
 }
 void Cuddle(){
  float k=Mathf.SmoothStep(0,1,rest),wave=Mathf.Sin(Time.time*1.64f);
  ball.transform.localPosition=new V(.157f,.486f,.247f);ball.transform.rotation=Q.identity;
  ball.transform.localScale=V.one*(.489f*k);
  hip.position=V.Lerp(hip.position,root.TransformPoint(new V(-.22f,.739f+.006f*wave,-.077f)),k);
  Pose(H.Hips,R(44,39,0),k);Pose(H.Spine,R(53,41,0),k);
  Pose(H.Chest,R(36,32,0),k);Pose(H.Neck,R(17,23,0),k);
  Pose(H.Head,R(9+wave,16,-22),k*.83f);
  for(int s=-1;s<=1;s+=2){
   bool left=s<0;
   Pose(left?H.LeftUpperLeg:H.RightUpperLeg,R(25+wave*1.8f,41,2*s),k);
   Pose(left?H.LeftLowerLeg:H.RightLowerLeg,R(3+wave*2*s,36,0),k);
   Pose(left?H.LeftFoot:H.RightFoot,R(9,36,0),k);
   Pose(left?H.LeftShoulder:H.RightShoulder,R(9,0,0),k);
   Q upper=R(0,-s*94,-s*5);
   Q lower=R(0,-s*106,-s*22);
   Pose(left?H.LeftUpperArm:H.RightUpperArm,upper,k);
   Pose(left?H.LeftLowerArm:H.RightLowerArm,lower,k);
   Pose(left?H.LeftHand:H.RightHand,lower,k);
  }
 }
 
 static readonly float[] angle={-52,-67,-69,-58,-35,-8,3,8};
 void Silk(){
  if(rest>0)foreach(var line in folds){
    for(int n=0;n<line.Length;n++)line[n].rotation=Q.Slerp(line[n].rotation,root.rotation*R(n<2?40:12,37,0),.88f*rest);
   }
  if(seat<=0)return;
  int j=0;
  foreach(var line in folds){
   Q frame=B(H.Spine).rotation;
   int i=0;
   foreach(var b in line){
    
    float pitch=angle[i]+(i>3?3.5f*Mathf.Sin(2.5f*Time.time+i*.4f+j*.34f):0);
    b.rotation=Q.Slerp(b.rotation,frame*R(pitch,(j<3?1:-1)*(j%3==2?5f:2f),0),seat*(i<5?.996f:.92f));
    i++;
   }
   j++;
  }
 }


 // Reuse the engine's persisted enableLocomotion field, native toggle and walk clips.
 // Only the Q avatar uses the two-dimensional route planner.
 struct Box {public int l,t,r,b;}
 struct Pt2 {public int x,y;}
 struct MonitorData {public int size; public Box screen,work;public uint flags;}
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Box rect);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Pt2 point,uint flags);
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetMonitorInfoW")] static extern bool WorkRect(IntPtr m,ref MonitorData data);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint process);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
 IntPtr petWindow;
 UnityEngine.UI.Toggle nativeWalk,walkBox;
 TMPro.TMP_Text walkCaption;
 Func<bool> menuBlocks;
 bool roamReady,moving,walkFailed;
 float nextWalk,walkTime,duration;
 int lastX,lastY;
 Vector2 from,to;
 readonly System.Random routes=new System.Random();
 float Rand(float lo,float hi){return lo+(hi-lo)*(float)routes.NextDouble();}
 void SetupWalk(MonoBehaviour host){
   var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
   var f=host.GetType().GetField("unityHWND",flags);
   if(f==null||pages.Count==0)return;
   petWindow=(IntPtr)f.GetValue(host);
   uint pid;
   if(petWindow==IntPtr.Zero||GetWindowThreadProcessId(petWindow,out pid)==0||pid!=GetCurrentProcessId())return;
   handler=host;var page=pages[0].canvas;foreach(var tg in page.GetComponentsInChildren<Toggle>(true))if(tg.name=="WindowSittingButton")sitSetting=tg;
   var general=page.Find("Main Menu/Viewport/Content/MenuPanel/Main Menu/= GENERAL");
   foreach(var tg in page.GetComponentsInChildren<UnityEngine.UI.Toggle>(true))if(tg.name=="Walking")nativeWalk=tg;
   if(!nativeWalk||!general)return;
   var menu=host.GetType().Assembly.GetType("MenuActions").GetMethod("IsMovementBlocked");
   menuBlocks=(Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>),menu);
   var sibling=general.Find("Discord RPC") as RectTransform;
   var old=general.Find("ChaosWalk");
   if(old)walkBox=old.GetComponent<UnityEngine.UI.Toggle>();
   else{
     walkBox=UnityEngine.Object.Instantiate(nativeWalk,general,false);
     walkBox.name="ChaosWalk";
     var rt=(RectTransform)walkBox.transform;
     rt.anchoredPosition=sibling.anchoredPosition+new Vector2(294,0);
     foreach(string path in new[]{"Text","INFO"}){
      var tr=rt.Find(path);
      foreach(var comp in tr.GetComponents<MonoBehaviour>())if(comp.GetType().Name=="LocalizeStringEvent")comp.enabled=false;
     }
     rt.Find("INFO").gameObject.SetActive(false);
     var label=rt.Find("Text") as RectTransform;
     label.pivot=new Vector2(0,.5f);
     label.anchoredPosition=new Vector2(-40,-3.5f);
     label.sizeDelta=new Vector2(145,32);
     walkCaption=label.GetComponent<TMPro.TMP_Text>();
     walkCaption.font=sibling.Find("Text").GetComponent<TMPro.TMP_Text>().font;
     walkCaption.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
     walkCaption.text="桌面漫步";
   }
   walkBox.onValueChanged.RemoveAllListeners();
   walkBox.SetIsOnWithoutNotify(nativeWalk.isOn);
   walkBox.onValueChanged.AddListener(ChooseWalk);
   foreach(var comp in root.GetComponents<MonoBehaviour>())if(comp.GetType().Name=="AvatarLocomotionController"){
     comp.GetType().GetField("Randomizer").SetValue(comp,0f);
   }
   Log("Desktop walk ready "+nativeWalk.isOn);
   nextWalk=Time.realtimeSinceStartup+Rand(5,8);
   roamReady=true;try{Options(general);}catch(Exception ex){Log("Options failed "+ex);}
 }
 void ChooseWalk(bool value){
   if(nativeWalk && nativeWalk.isOn!=value)nativeWalk.isOn=value;
   StopRoute();
   nextWalk=Time.realtimeSinceStartup+Rand(3,5);
 }
 void StopRoute(){
   if(!moving)return;
   moving=false;if(Mathf.Abs(a.speed-appliedSpeed)<.0001f)a.speed=previousSpeed;
   a.SetBool("WalkLeft",false);a.SetBool("WalkRight",false);
 }
 bool Area(Box rect,out Box work){
   var pt=new Pt2{x=(rect.l+rect.r)/2,y=rect.b-80};
   var data=new MonitorData{size=System.Runtime.InteropServices.Marshal.SizeOf(typeof(MonitorData))};
   bool ok=WorkRect(MonitorFromPoint(pt,2),ref data);
   work=data.work;return ok;
 }
 // Convert native desktop pixels to Unity render pixels at the actual scale.
 public static UnityEngine.Rect ChatBounds(){
   float x=0,y=0,right=Screen.width,top=Screen.height;
   if(current!=null&&current.petWindow!=IntPtr.Zero)current.VisibleArea(out x,out right,out y,out top);
   return UnityEngine.Rect.MinMaxRect(x,y,right,top);
 }
 void VisibleArea(out float left,out float right,out float low,out float high){
   left=low=0;right=Screen.width;high=Screen.height;Box rc,work;
   if(!GetWindowRect(petWindow,out rc)||!Area(rc,out work)||rc.r<=rc.l||rc.b<=rc.t)return;
   float sx=right/(rc.r-rc.l),sy=high/(rc.b-rc.t);
   float l=Mathf.Max(0,(work.l-rc.l)*sx),r=Mathf.Min(right,(work.r-rc.l)*sx);
   float b=Mathf.Max(0,(rc.b-work.b)*sy),t=Mathf.Min(high,(rc.b-work.t)*sy);
   if(r-l<48||t-b<48)return;
   left=l;right=r;low=b;high=t;
 }
 // Limits on the window origin, measured from the projected avatar. Its
 // transparent margins may cross a monitor edge, including a negative origin.
 bool PetLimits(Box rect,Box work,bool wide,out Box limits,out float mid,out float feet,out float height){
   limits=new Box();mid=feet=height=0;
   var cam=Camera.main;
   int ww=rect.r-rect.l,hh=rect.b-rect.t;
   if(!cam||Screen.width<1||Screen.height<1||ww<100||hh<100||work.l>=work.r||work.t>=work.b)return false;
   var foot=cam.WorldToScreenPoint(root.position);
   var top=cam.WorldToScreenPoint(root.TransformPoint(new V(0,1.49f,0)));
   height=Mathf.Abs(top.y-foot.y)*hh/Screen.height;
   if(foot.z<=0||height<20||height>hh*1.1f)return false;
   mid=foot.x*ww/Screen.width;feet=hh-foot.y*hh/Screen.height;
   float pad=height*(wide?.80f:.60f)+18;
   limits.l=work.l-Mathf.FloorToInt(Mathf.Max(0,mid-pad));
   limits.r=work.r-Mathf.CeilToInt(Mathf.Min(ww,mid+pad));
   limits.t=work.t-Mathf.FloorToInt(Mathf.Max(0,feet-height*1.16f-18));
   limits.b=work.b-Mathf.CeilToInt(Mathf.Min(hh,feet+Mathf.Max(24,height*.10f)));
   if(limits.l>limits.r)limits.l=limits.r=(limits.l+limits.r)/2;
   if(limits.t>limits.b)limits.t=limits.b=(limits.t+limits.b)/2;
   return true;
 }
 float checkBoundsAt;
 void KeepPetVisible(float now){
   if(now<checkBoundsAt||a.GetBool("isDragging")||a.GetBool("isBigScreen")||upLeft>0)return;
   checkBoundsAt=now+.15f;
   Box rect,work,limits;float mid,feet,height;
   bool snapped=a.GetBool("isWindowSit");
   if(IsIconic(petWindow)||!GetWindowRect(petWindow,out rect)||!Area(rect,out work)||
      !PetLimits(rect,work,snapped||seat>0||rest>0,out limits,out mid,out feet,out height))return;
   int x=Mathf.Clamp(rect.l,limits.l,limits.r),y=Mathf.Clamp(rect.t,limits.t,limits.b);
   if(x==rect.l&&y==rect.t)return;
   // A native snap will otherwise undo the correction on every Update.
   if(snapped){
     if(a.GetBool("isTaskbarSit")&&x==rect.l&&rect.t>=limits.t)return;
     InvokeHost("ForceExitWindowSitting");perched=IntPtr.Zero;
   }
   StopRoute();goal=IntPtr.Zero;
   SetWindowPos(petWindow,IntPtr.Zero,x,y,0,0,0x15);
 }
 bool MenuVisible(){
   foreach(var page in pages)if(page.canvas&&page.canvas.gameObject.activeInHierarchy)return true;
   return menuBlocks!=null&&menuBlocks();
 }

 bool panelWasOpen;
 float menuSide;
 void KeepPanelAccessible(){
   bool open=false;
   foreach(var page in pages)if(page.canvas&&page.canvas.gameObject.activeInHierarchy){open=true;break;}
   if(!open){if(panelWasOpen)FlushWalkSettings();panelWasOpen=false;menuSide=0;return;}
   if(panelWasOpen)return;
   panelWasOpen=true;
   Box rect,work;
   if(!GetWindowRect(petWindow,out rect)||!Area(rect,out work))return;
   if(rect.r>work.r-8)menuSide=-1;
   else if(rect.l<work.l+8)menuSide=1;
   if(seat>0||rest>0||a.GetBool("isDragging"))return;
   // At the top edge the pet is still fully visible, but the settings canvas
   // can be taller than the pet. Bring the menu into reach on opening only.
   int height=rect.b-rect.t;
   if(height<=work.b-work.t&&(rect.t<work.t-12||rect.b>work.b+12))
    SetWindowPos(petWindow,IntPtr.Zero,rect.l,Mathf.Clamp(rect.t,work.t,work.b-height),0,0,0x15);
 }

 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetCursorPos(out Pt2 p);
 Vector2 offset;
 float radius,previousSpeed,appliedSpeed,checkNear;
 void AvoidIdle(float now){
   if(!quiet||radius<=0||now<checkNear)return;
   checkNear=now+.25f;
   Box r;
   if(GetWindowRect(petWindow,out r)&&!Far(new V(r.l+offset.x,r.t+offset.y,0)))nextWalk=Mathf.Min(nextWalk,now+1.8f);
 }
 bool ClearSegment(Vector2 start,Vector2 end,Vector2 mouse,float range){
    Vector2 d=end-start,m=mouse-start;
    float dot=m.x*d.x+m.y*d.y;
    if(m.magnitude<range)return dot<0 && (m-d).magnitude>m.magnitude;
    return (m-d*Mathf.Clamp01(dot/Mathf.Max(1,d.x*d.x+d.y*d.y))).magnitude>=range;
 }
 bool PathFree(Vector2 start,Vector2 end){
   Pt2 cursor;
   return !quiet||!GetCursorPos(out cursor)||ClearSegment(start+offset,end+offset,new Vector2(cursor.x,cursor.y),radius);
 }
 void Depart(Box rect,float height){
    float normal=Mathf.Clamp(height*.39f,60,175);
    duration=.34f+(to-from).magnitude/(normal*speed*.01f);
    previousSpeed=a.speed;appliedSpeed=previousSpeed*speed*.01f;a.speed=appliedSpeed;
    walkTime=0;lastX=rect.l;lastY=rect.t;moving=true;
    a.SetBool("WalkLeft",to.x<from.x);a.SetBool("WalkRight",to.x>from.x);
 }
 void PickRoute(Box rect,Box work){
   Box limits;float mid,baseY,height;
   if(rect.r-rect.l>=work.r-work.l&&rect.b-rect.t>=work.b-work.t)return;
   if(!PetLimits(rect,work,false,out limits,out mid,out baseY,out height))return;
   float x0=limits.l,x1=limits.r,y0=limits.t,y1=limits.b;
   from=new Vector2(rect.l,rect.t);
   offset=new Vector2(mid,baseY-height*.48f);
   radius=height*.56f+128;
   float limit=Mathf.Clamp(height*2.85f,360,1100);
   bool diagonal=mode==1||(mode==2&&routes.Next(2)==1);
   goal=IntPtr.Zero;
   if(CanRest()&&(++attempts>=3||routes.NextDouble()<.38)&&Seek(work,mid,baseY,height,diagonal,-1,limits)){
    Depart(rect,height);return;
   }
   for(int j=0;j<54;j++){
    float dx=Rand(x0,x1)-from.x;
    if(Mathf.Abs(dx)<Mathf.Max(90,height*.53f))continue;
    dx=Mathf.Clamp(dx,-limit,limit)*Rand(.72f,1);
    float dy=0;
    if(diagonal){
      float slope=Rand(.28f,.84f);
      dy=Mathf.Abs(dx)*slope*(routes.Next(2)==0?-1:1);
      if(from.y+dy>y1||from.y+dy<y0)dy=-dy;
      if(from.y+dy>y1||from.y+dy<y0)continue;
    }
    to=new Vector2(Mathf.Clamp(from.x+dx,x0,x1),from.y+dy);
    if(Mathf.Abs(to.x-from.x)<65||!PathFree(from,to))continue;
    Depart(rect,height);return;
   }
 }

 void Roam(MonoBehaviour host,float dt){
   if(optionsRect&&optionsRect.gameObject.activeInHierarchy)optionsRect.anchoredPosition=new Vector2(0,-309); if(writeAt>0 && (Time.realtimeSinceStartup>=writeAt||Input.GetMouseButtonUp(0)))SavePrefs(); if(walkFailed)return;
   float now=Time.realtimeSinceStartup;
   try{
    if(!roamReady){
      if(now<nextWalk)return;
      nextWalk=now+1;
      SetupWalk(host);return;
    }
    KeepPetVisible(now);
    if(!nativeWalk||!walkBox){StopRoute();return;}
    KeepPanelAccessible();if(gameWanted||gameAmount>0){StopRoute();nextWalk=now+3;if(upLeft>0)Resting(now,dt);return;}if(Resting(now,dt))return;
    if(walkBox.isOn!=nativeWalk.isOn)walkBox.SetIsOnWithoutNotify(nativeWalk.isOn);
    if(!nativeWalk.isOn){StopRoute();nextWalk=now+4;return;}
    bool allowed=seat<=0&&rest<=0&&a.GetBool("isIdle")&&a.GetCurrentAnimatorStateInfo(0).shortNameHash==2081823275
     &&!a.GetBool("isDragging")&&!a.GetBool("isDancing")&&!a.GetBool("isCustomDancing")&&!a.GetBool("isSitting")
     &&!a.GetBool("isWindowSit")&&!a.GetBool("isTaskbarSit")&&!a.GetBool("IsSleeping")&&!a.GetBool("isBigScreen")
     &&!a.GetBool("isEating")&&!a.GetBool("isDrinking")&&!a.GetBool("Headpat")&&!a.GetBool("HairStroke")
     &&!a.GetBool("HoverTrigger")&&!a.GetBool("HoverFaceTrigger")&&!MenuVisible();
    if(!allowed){StopRoute();nextWalk=Mathf.Max(nextWalk,now+3);return;}
    if(!moving && now<nextWalk){AvoidIdle(now);return;}
    Box rect;
    if(IsIconic(petWindow)||!GetWindowRect(petWindow,out rect)){StopRoute();nextWalk=now+4;return;}
    if(!moving){
      Box work;
      nextWalk=now+4;
      if(Area(rect,out work))PickRoute(rect,work);
      return;
    }
    if(Math.Abs(rect.l-lastX)>3||Math.Abs(rect.t-lastY)>3){StopRoute();nextWalk=now+5;return;}
    if(!PathFree(new Vector2(lastX,lastY),to)){StopRoute();nextWalk=now+2;return;} walkTime+=dt;
    float time=Mathf.Clamp(walkTime-.2f,0,duration),u=.34f;
    float s=time<u?time*time/(2*u):time>duration-u?duration-u-(duration-time)*(duration-time)/(2*u):time-u*.5f;
    var pos=from+(to-from)*(s/(duration-u));
    int x=Mathf.RoundToInt(pos.x),y=Mathf.RoundToInt(pos.y);
    if((x!=lastX||y!=lastY)&&!SetWindowPos(petWindow,IntPtr.Zero,x,y,0,0,0x15)){StopRoute();nextWalk=now+6;return;}
    lastX=x;lastY=y;
    if(time>=duration){StopRoute();nextWalk=now+Rand(9,22)*100f/frequency;Land(now);}
   }catch(Exception exc){StopRoute();walkFailed=true;Log("Walk disabled "+exc);}
 }


 RectTransform optionsRect;
 int frequency=25,speed=72,mode=2;
 bool quiet=true,autoRest=true;
 string pref;
 float writeAt;
 Slider rateUI,speedUI;
 Toggle quietUI,restUI;
 Toggle[] directions=new Toggle[3];
 TMPro.TMP_Text rateText,speedText;
 void LoadPrefs(){
   string[] args=Environment.GetCommandLineArgs();
   int i=Array.IndexOf(args,"--datadir");
   pref=Path.Combine(i>=0&&args.Length>i+1?args[i+1]:Application.persistentDataPath,"ChaosWalk.ini");
   try{
    if(!File.Exists(pref))return;
    foreach(var line in File.ReadAllText(pref).Split('\n')){
     var kv=line.Split('=');int val;
     if(kv.Length!=2||!int.TryParse(kv[1],out val))continue;
     switch(kv[0]){
      case "frequency":frequency=Mathf.Clamp(val,25,300);break;
      case "speed":speed=Mathf.Clamp(val,50,200);break;
      case "mode":mode=Mathf.Clamp(val,0,2);break;
      case "quiet":quiet=val!=0;break;
      case "autoRest":autoRest=val!=0;break;
     }
    }
   }catch(Exception e){Log("walk settings read "+e.Message);}
 }
 [System.Runtime.InteropServices.DllImport("kernel32.dll",EntryPoint="MoveFileExW",CharSet=System.Runtime.InteropServices.CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
 static extern bool CommitWalkFile(string tempFile,string destFile,uint flags);
 static void FlushWalkSettings(){if(current!=null&&current.writeAt>0)current.SavePrefs();}
 public static void ResetWalkDefaults(){
   var pet=current;if(pet==null)return;
   if(String.IsNullOrEmpty(pet.pref))pet.LoadPrefs();
   if(pet.rateUI)pet.rateUI.value=25;
   if(pet.speedUI)pet.speedUI.value=72;
   pet.frequency=25;pet.speed=72;pet.mode=2;pet.autoRest=pet.quiet=true;
   if(pet.rateText)pet.rateText.text="25%";
   if(pet.speedText)pet.speedText.text="72%";
   if(pet.restUI)pet.restUI.SetIsOnWithoutNotify(true);
   if(pet.quietUI)pet.quietUI.SetIsOnWithoutNotify(true);
   for(int i=0;i<3;i++)if(pet.directions[i])pet.directions[i].SetIsOnWithoutNotify(i==2);
   pet.SavePrefs();
 }
 void SavePrefs(){
   writeAt=0;
   string tmp=pref+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
     File.WriteAllText(tmp,string.Join("\n",new[]{"frequency="+frequency,"speed="+speed,"mode="+mode,"quiet="+(quiet?1:0),"autoRest="+(autoRest?1:0)}));
     // Same directory, replace existing, write through. Keep the old file on failure.
     if(!CommitWalkFile(tmp,pref,9))throw new IOException("MoveFileExW "+System.Runtime.InteropServices.Marshal.GetLastWin32Error());
   }catch(Exception e){Log("walk settings save "+e.Message);}
   finally{try{if(File.Exists(tmp))File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
 void SelectMode(int n){
   mode=n;
   for(int i=0;i<3;i++)directions[i].SetIsOnWithoutNotify(i==n);
   SavePrefs();
 }
 TMPro.TMP_Text Label(Transform parent,string name,string text,float x,float y,float width){
   var source=walkBox.transform.Find("Text");
   var rt=parent.Find(name) as RectTransform;
   if(!rt){rt=(RectTransform)UnityEngine.Object.Instantiate(source,parent,false);rt.name=name;}
   rt.pivot=new Vector2(0,.5f);rt.anchoredPosition=new Vector2(x,y);rt.sizeDelta=new Vector2(width,32);
   var tmp=rt.GetComponent<TMPro.TMP_Text>();tmp.text=text;
   return tmp;
 }
 Toggle Check(Transform panel,string name,string txt,float x,float y,bool on){
   var old=panel.Find(name);
   var tg=old?old.GetComponent<Toggle>():UnityEngine.Object.Instantiate(walkBox,panel,false);
   tg.name=name;tg.onValueChanged.RemoveAllListeners();
   ((RectTransform)tg.transform).anchoredPosition=new Vector2(x,y);
   tg.transform.Find("Text").GetComponent<TMPro.TMP_Text>().text=txt;
   tg.SetIsOnWithoutNotify(on);return tg;
 }
 Slider Range(Transform parent,Transform template,string id,string text,float x,int lo,int hi,int value,out TMPro.TMP_Text label){
   var old=parent.Find(id);
   var rt=old?(RectTransform)old:(RectTransform)UnityEngine.Object.Instantiate(template,parent,false);
   rt.name=id;rt.anchoredPosition=new Vector2(x,22);
   foreach(var comp in rt.GetComponents<MonoBehaviour>())if(comp.GetType().Name=="EventTrigger")comp.enabled=false;
   rt.Find("Text").gameObject.SetActive(false);
   var control=rt.GetComponent<Slider>();control.onValueChanged=new Slider.SliderEvent();
   control.minValue=lo;control.maxValue=hi;control.wholeNumbers=true;control.value=value;
   Label(rt,"Caption",text,-120,33,144);
   label=Label(rt,"Value",value+"%",42,33,78);label.alignment=TMPro.TextAlignmentOptions.MidlineRight;
   return control;
 }
 void Options(Transform general){
   LoadPrefs();
   var main=general.parent;
   var bg=main.Find("Category Background");
   var panel=bg.Find("ChaosOptions") as RectTransform;
   if(!panel){
    float extra=278;
    foreach(RectTransform rt in main)if(rt.anchoredPosition.y<0)rt.anchoredPosition-=Vector2.up*extra;
    foreach(RectTransform rt in bg)if(rt.anchoredPosition.y<0)rt.anchoredPosition-=Vector2.up*extra;
    ((RectTransform)main.parent.Find("Experimental")).anchoredPosition-=Vector2.up*extra;
    var holder=(RectTransform)main.parent;
    holder.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight=60+extra;
    foreach(Transform item in holder)item.localPosition+=new V(0,extra*.5f,0);

    panel=(RectTransform)UnityEngine.Object.Instantiate(bg.Find("Image (3)"),bg,false);
    foreach(var b in panel.GetComponents<Behaviour>())if(!(b is UnityEngine.UI.Image))b.enabled=false;
    panel.name="ChaosOptions";panel.sizeDelta=new Vector2(580,extra-10);panel.anchoredPosition=new Vector2(0,-175-(extra-10)/2);
   }
   optionsRect=panel;
   var title=Label(panel,"Title","漫步与时钟",-256,94,250);title.fontSize=25;
   var template=main.Find("= AUDIO/Pet Volumen");
   rateUI=Range(panel,template,"Frequency","漫步频度",-130,25,300,frequency,out rateText);
   speedUI=Range(panel,template,"Speed","移动速度",130,50,200,speed,out speedText);
   rateUI.onValueChanged.AddListener(delegate(float v){
      int f=Mathf.RoundToInt(v);float now=Time.realtimeSinceStartup;
      nextWalk=now+Mathf.Max(0,nextWalk-now)*frequency/f;
      frequency=f;rateText.text=frequency+"%";writeAt=now+.18f;
   });
   speedUI.onValueChanged.AddListener(delegate(float v){speed=Mathf.RoundToInt(v);speedText.text=speed+"%";writeAt=Time.realtimeSinceStartup+.18f;});
   Label(panel,"Route","方向",-250,-33,80);
   for(int i=0;i<3;i++){
    int n=i;
    directions[i]=Check(panel,"Direction"+i,new[]{"水平","对角","随机"}[i],-68+i*141,-30,i==mode);
    directions[i].onValueChanged.AddListener(delegate(bool on){SelectMode(n);});
   }
   quietUI=Check(panel,"Quiet","工作防打扰",-170,-87,quiet);
   restUI=Check(panel,"Rest","自动休息",90,-87,autoRest);
   quietUI.onValueChanged.AddListener(delegate(bool on){quiet=on;SavePrefs();});
   restUI.onValueChanged.AddListener(delegate(bool on){autoRest=on;SavePrefs();});
   if(!File.Exists(pref))SavePrefs();
   ClockSetting(panel);Log("options "+frequency+" "+speed+" "+mode+" "+quiet+" "+autoRest);
 }


 MonoBehaviour handler;
 Toggle sitSetting;
 IntPtr goal,perched;
 int goalTop,goalX,posture;
 float sitUntil,nearSince,upLeft,upShift;
 int attempts;
 const System.Reflection.BindingFlags Fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
 object Read(object obj,string name){return obj.GetType().GetField(name,Fields).GetValue(obj);}
 object InvokeHost(string name, params object[] args){return handler.GetType().GetMethod(name,Fields).Invoke(handler,args);}
 bool CanRest(){return handler&&handler.enabled&&autoRest&&sitSetting&&sitSetting.isOn;}
 bool Covered(IntPtr handle,int x,int y){return (bool)InvokeHost("IsOccludedByHigherWindowsAtPoint",handle,x,y);}
 bool Far(V point){
   Pt2 cursor;
   if(!quiet || !GetCursorPos(out cursor))return true;
   float dx=point.x-cursor.x,dy=point.y-cursor.y;
   return dx*dx+dy*dy>radius*radius;
 }
 bool Seek(Box work,float mid,float feet,float height,bool diagonal,int kind,Box limits){
    if(!CanRest()||(IntPtr)Read(handler,"snappedHWND")!=IntPtr.Zero)return false;
    var windows=Read(handler,"cachedWindows") as IList;
    if(windows==null||windows.Count==0)return false;
    int n=windows.Count,start=routes.Next(n);
    float margin=height*.80f+20;
    for(int j=0;j<n;j++){
      var w=windows[(start+j)%n];bool bar=(bool)Read(w,"isTaskbar");
      if((kind==1&&!bar)||(kind==2&&bar))continue;
      var hwnd=(IntPtr)Read(w,"hwnd");Box b;
      if(hwnd==petWindow||hwnd==IntPtr.Zero||IsIconic(hwnd)||!GetWindowRect(hwnd,out b))continue;
      if(bar&&Math.Abs(b.t-work.b)>12)continue;
      if(b.t<work.t+height*.95f+12||b.t>work.b+4||b.r-b.l<220)continue;
      float low=Mathf.Max(b.l+75,work.l+margin),high=Mathf.Min(b.r-75,work.r-margin);
      if(high<=low)continue;
      float dy=Mathf.Clamp(b.t-feet-4,limits.t,limits.b)-from.y;
      // Horizontal routes can only use ledges already within sitting distance.
      if(!diagonal&&Mathf.Abs(dy)>height*.28f)continue;
      for(int k=0;k<12;k++){
        int x=Mathf.RoundToInt(Rand(low,high));float dx=x-mid-from.x;
        if(Mathf.Abs(dx)<Mathf.Max(98,height*.45f)||Mathf.Abs(dx)>Mathf.Max(height*4.6f,960))continue;
        if(diagonal&&(Mathf.Abs(dy)>Mathf.Abs(dx)*1.15f||Mathf.Abs(dy)<Mathf.Abs(dx)*.21f))continue;
        var end=new Vector2(x-mid,diagonal?from.y+dy:from.y);
        if(!PathFree(from,end)||!Far(new V(x,b.t-height*.27f,0)))continue;
        if(Covered(hwnd,x,b.t+2)||Covered(hwnd,x-48,b.t+2)||Covered(hwnd,x+48,b.t+2))continue;
        to=end;goal=hwnd;goalTop=b.t;goalX=x;
        posture=routes.Next(2)==0?routes.Next(5):new[]{5,10,12}[routes.Next(3)];
        return true;
      }
    }
    return false;
 }
 void Land(float now){
    var h=goal;goal=IntPtr.Zero;
    if(h==IntPtr.Zero||!CanRest()||IsIconic(h)||a.GetBool("isDragging"))return;
    Box b;
    if(!GetWindowRect(h,out b)||Math.Abs(b.t-goalTop)>10||goalX<b.l+45||goalX>b.r-45||Covered(h,goalX,b.t+2))return;
    if(!Far(new V(goalX,b.t-70,0))||(IntPtr)Read(handler,"snappedHWND")!=IntPtr.Zero)return;
    var zone=handler.GetType().GetField("probeZoneYOffsetLocal",Fields);
    var span=handler.GetType().GetField("probeRadiusPx",Fields);
    float oldZone=(float)zone.GetValue(handler),oldSpan=(float)span.GetValue(handler);
    try{
     // Align only the short-lived automatic search probe. Keep native sit rules.
     var p=new object[]{0f,0f};
     if(!(bool)InvokeHost("ComputeZoneDesktop",p))return;
     float pixels=Camera.main.WorldToScreenPoint(hip.position+root.up*root.lossyScale.y).y-Camera.main.WorldToScreenPoint(hip.position).y;
     if(pixels<1)return;
     zone.SetValue(handler,oldZone+((float)p[1]-b.t-2)/pixels);
     span.SetValue(handler,Mathf.Clamp(7/root.lossyScale.y,6,40));
     InvokeHost("TrySnap");
    }finally{zone.SetValue(handler,oldZone);span.SetValue(handler,oldSpan);}
    var got=(IntPtr)Read(handler,"snappedHWND");
    if(got!=h){if(got!=IntPtr.Zero)InvokeHost("ForceExitWindowSitting");return;}
    perched=h;attempts=0;
    a.SetFloat(SitIndex,posture);
    sitUntil=now+Mathf.Clamp(Rand(13,25)*100/frequency,7,46);
    nearSince=0;
    Log("Rest "+(a.GetBool("isTaskbarSit")?"taskbar":"window")+" "+(posture>=5?"lying":"sitting"));
 }
 bool Resting(float now,float dt){
   if(upLeft>0){
     if(a.GetBool("isDragging")||a.GetBool("isWindowSit")||MenuVisible()){upLeft=0;return true;}
     Box b;
     if(GetWindowRect(petWindow,out b)){
       float part=Mathf.Min(upLeft,dt);
       int y=Mathf.RoundToInt(lastY-upShift*(1-(upLeft-part)/.29f));
       SetWindowPos(petWindow,IntPtr.Zero,b.l,y,0,0,0x15);
       upLeft-=part;
     }else upLeft=0;
     return true;
   }
   if(perched==IntPtr.Zero)return false;
   bool ours=(IntPtr)Read(handler,"snappedHWND")==perched;
   if(a.GetBool("isDragging")){
     perched=IntPtr.Zero;nextWalk=now+6;return true;
   }
   bool active=ours&&a.GetBool("isWindowSit")&&nativeWalk.isOn&&CanRest()&&!IsIconic(perched);
   if(active){
     a.SetFloat(SitIndex,posture);
     Box wb;
     if(GetWindowRect(petWindow,out wb)){
       if(!Far(new V(wb.l+offset.x,wb.t+offset.y,0))&&!MenuVisible()){
         if(nearSince<=0)nearSince=now;
         if(now-nearSince>1.6f)sitUntil=now;
       }else nearSince=0;
     }
     if(now<sitUntil||MenuVisible())return true;
   }
   if(ours)InvokeHost("ForceExitWindowSitting");
   perched=IntPtr.Zero;nextWalk=now+Rand(2,4);
   Box r,work;
   if(GetWindowRect(petWindow,out r)&&Area(r,out work)&&r.b>work.b-15){
     lastY=r.t;upShift=r.b-work.b+22;upLeft=.29f;
   }
   return true;
 }


 // Attach to the visible screen-space root, outside the radial menu and the
 // moving panel. This player strips Canvas.set_renderMode from its API.
 MonoBehaviour bigHost,modelStats;
 Canvas exitCanvas;
 RectTransform exitRect;
 TMPro.TMP_Text mappedBones;
 bool exitPending,exitStarted,exitError;
 float exitRetry;
 void BuildExitUI(){
   if(!ring)return;
   var host=ring.GetComponentInParent<Canvas>();if(!host)return;
   exitCanvas=host.rootCanvas;
   var button=new GameObject("Kaesi Exit Big Screen",typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button));
   exitRect=(RectTransform)button.transform;exitRect.SetParent(exitCanvas.transform,false);
   exitRect.anchorMin=exitRect.anchorMax=exitRect.pivot=new Vector2(0,1);
   exitRect.sizeDelta=new Vector2(146,42);
   var img=button.GetComponent<UnityEngine.UI.Image>();img.color=new Color(1,.945f,.954f,.98f);
   if(pages.Count>0&&pages[0].canvas){
     var sample=pages[0].canvas.Find("OuterMenu/VRMMenu");
     if(sample&&sample.GetComponent<UnityEngine.UI.Image>()){
       img.sprite=sample.GetComponent<UnityEngine.UI.Image>().sprite;
       if(img.sprite&&img.sprite.border.sqrMagnitude>0)img.type=UnityEngine.UI.Image.Type.Sliced;
     }
   }
   var bt=button.GetComponent<UnityEngine.UI.Button>();bt.targetGraphic=img;bt.onClick.AddListener(RequestCloseUpExit);
   var go=new GameObject("Exit label",typeof(RectTransform),typeof(TMPro.TextMeshProUGUI));
   var label=go.GetComponent<TMPro.TextMeshProUGUI>();var rt=label.rectTransform;
   rt.SetParent(exitRect,false);rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.sizeDelta=Vector2.zero;rt.anchoredPosition=Vector2.zero;
   LoadTypeface();if(uiFont)label.font=uiFont;else if(walkCaption)label.font=walkCaption.font;
   label.text=uiFont||walkCaption?"退出大屏  <size=75%>Esc</size>":"Exit   Esc";label.fontSize=19;label.color=new Color(.52f,.046f,.142f);
   label.alignment=TMPro.TextAlignmentOptions.Center;label.raycastTarget=false;
 }
 void RequestCloseUpExit(){
   if(!a||!a.GetBool("isBigScreen")||exitStarted)return;
   exitPending=true;TryCloseUpExit();
 }
 void TryCloseUpExit(){
   if(!bigHost||!bigHost.isActiveAndEnabled||!(bool)Read(bigHost,"isBigScreenActive")){
     foreach(var mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())if(mb&&mb.GetType().Name=="AvatarBigScreenHandler"&&mb.isActiveAndEnabled&&(bool)Read(mb,"isBigScreenActive")&&Read(mb,"avatarAnimator") as Animator==a){bigHost=mb;break;}
   }
   if(!bigHost||!bigHost.isActiveAndEnabled||!(bool)Read(bigHost,"isBigScreenActive")||(bool)Read(bigHost,"isFading")||(bool)Read(bigHost,"isInDesktopTransition"))return;
   if(displaying)HideBubbles();
   bigHost.GetType().GetMethod("DeactivateBigScreen",Fields).Invoke(bigHost,null);
   exitPending=false;exitStarted=true;exitRetry=Time.unscaledTime+2.5f;
   Log("Close-up exit requested");
 }
 void EscapeUI(){
   foreach(var pg in pages)if(pg.canvas&&pg.canvas.name=="SettingsMenuCanvas"&&pg.canvas.gameObject.activeInHierarchy){
      FlushWalkSettings();pg.canvas.gameObject.SetActive(false);return;
   }
   if(displaying){HideBubbles();return;}
   foreach(var pg in pages)if(pg.canvas&&pg.canvas.gameObject.activeInHierarchy){pg.canvas.gameObject.SetActive(false);return;}
   RequestCloseUpExit();
 }
 void NavigationUI(){
   try{
     if(Input.GetKeyDown(KeyCode.Escape))EscapeUI();
     // RuntimeModelStats only searches the literal English name 'Hips'. Q2
     // uses Japanese MMD names. Check the actual Unity mapping instead.
     if(modelStats&&modelStats.isActiveAndEnabled){
       if(!mappedBones)mappedBones=Read(modelStats,"boneText") as TMPro.TMP_Text;
       if(mappedBones&&mappedBones.text=="Bones: Failure"&&a.isHuman&&a.avatar&&a.avatar.isValid&&hip&&head&&hip.IsChildOf(root)&&head.IsChildOf(hip))mappedBones.text="Bones: MMD";
     }
     if(!a.GetBool("isBigScreen")){
       exitStarted=exitPending=false;
       if(exitRect&&exitRect.gameObject.activeSelf)exitRect.gameObject.SetActive(false);
       return;
     }
     if(exitStarted&&Time.unscaledTime>=exitRetry)exitStarted=false;
     if(exitPending)TryCloseUpExit();
     if(!exitRect)BuildExitUI();
     if(!exitRect||!exitCanvas)return;
     if(!exitRect.gameObject.activeSelf)exitRect.gameObject.SetActive(true);
     float k=Mathf.Clamp(Screen.height/720f,1,1.7f),x=18*k,y=18*k;
     Box rc,work;
     if(GetWindowRect(petWindow,out rc)&&Area(rc,out work)&&rc.r>rc.l&&rc.b>rc.t){
       x+=Mathf.Max(0,work.l-rc.l)*Screen.width/(float)(rc.r-rc.l);
       y+=Mathf.Max(0,work.t-rc.t)*Screen.height/(float)(rc.b-rc.t);
     }
     float units=((RectTransform)exitCanvas.transform).rect.width/Mathf.Max(1,Screen.width);
     exitRect.localScale=V.one*(k*units);
     exitRect.anchoredPosition=units*new Vector2(Mathf.Clamp(x,0,Mathf.Max(0,Screen.width-150*k)),-Mathf.Clamp(y,0,Mathf.Max(0,Screen.height-47*k)));
   }catch(Exception ex){if(!exitError)Log("Navigation UI "+ex);exitError=true;}
 }

 // Snowberry. Retain Mate Engine's right-click state and native actions.
 MonoBehaviour ring,library;
 Transform libContent;
 System.Reflection.FieldInfo openField;
 CanvasGroup veil;
 RectTransform pop;
 Texture2D atlas;
 bool displaying,bubbleFault;
 // Never reuse a settings, skin or navigation slot for a one-click exit.
 UnityEngine.UI.RawImage quitBubble;
 const float QuitStep=57f;
 // Back and Quit can occupy the same screen coordinates on successive pages.
 // Ignore the second click of a double-click on Back, never a fresh right-click.
 float quitReadyAt;
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetDoubleClickTime();
 float openedAt;
 const string circle="Xamin.CircleSelector";
 static readonly string[] sheet={"blendshapes","macaroon","dances","alarm","bigscreen","settings","plus","back","chat","clothes","chibi","jumpoff","walk","quiet","music","quit"};
 static readonly string[] firstPage={"blendshapes","macaroon","dances","alarm","bigscreen","settings"};
 static readonly string[] secondPage={"music","walk","quiet","chibi","chat","clothes","jumpoff"};
 readonly Dictionary<string,object> actions=new Dictionary<string,object>();
 readonly List<string> rows=new List<string>();
 readonly List<UnityEngine.UI.RawImage> pics=new List<UnityEngine.UI.RawImage>();
 readonly List<UnityEngine.UI.Button> taps=new List<UnityEngine.UI.Button>();

 static bool ToggleState(Toggle tg){return tg&&tg.isOn;}
 void ReleaseBubbles(){
   if(displaying)HideBubbles();
   if(exitRect)UnityEngine.Object.Destroy(exitRect.gameObject);
   if(pop)UnityEngine.Object.Destroy(pop.gameObject);
   if(atlas)UnityEngine.Object.Destroy(atlas);if(dial)UnityEngine.Object.Destroy(dial.gameObject);if(dialAtlas)UnityEngine.Object.Destroy(dialAtlas);
 }
 void SetupBubbles(){
  foreach(var mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>()){
   if(!mb)continue;
   if(mb.GetType().FullName==circle&&mb.gameObject.activeInHierarchy&&mb.transform.parent.parent.parent.parent.name=="CircleMenu")ring=mb;
   if(mb.GetType().Name=="AvatarLibraryMenu")library=mb;
   if(mb.GetType().Name=="RuntimeModelStats")modelStats=mb;
   if(mb.GetType().Name=="AvatarBigScreenHandler"&&mb.isActiveAndEnabled&&Read(mb,"avatarAnimator") as Animator==a)bigHost=mb;
   if(mb.GetType().FullName=="LLMUnitySamples.ChatBot"){
    try{
     var c=mb.GetType();int size=(int)Read(mb,"fontSize");int width=(int)Read(mb,"bubbleWidth");
     if((string)Read(mb,"inputPlaceholder")!="和我说说话吧…"){
      c.GetField("fontSize",Fields).SetValue(mb,(int)Math.Round(size*1.50));

      c.GetField("inputPlaceholder",Fields).SetValue(mb,"和我说说话吧…");
     }
     Log("Chat size "+size+" -> "+Read(mb,"fontSize")+" width "+width+" -> "+Read(mb,"bubbleWidth"));
    }catch(Exception ex){Log("chat label "+ex);}
   }

  }
  if(library)libContent=Read(library,"contentParent") as Transform;
  if(!ring){Log("native circle retained");return;}
  openField=ring.GetType().GetField("opened",Fields);
  var cvs=(RectTransform)ring.transform.parent;
  atlas=new Texture2D(2,2,TextureFormat.RGBA32,false);
  if(!atlas.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"ChaosBubbles.png")))||atlas.height!=sheet.Length*120)throw new Exception("atlas");
  veil=ring.GetComponent<CanvasGroup>();if(!veil)veil=ring.gameObject.AddComponent<CanvasGroup>();
  var obj=new GameObject("Chaos Snowberry",typeof(RectTransform));
  pop=(RectTransform)obj.transform;pop.SetParent(cvs,false);pop.sizeDelta=new Vector2(168,368);
  pop.gameObject.SetActive(false);
  for(int i=0;i<8;i++){
    int slot=i;
    var go=new GameObject("Bubble "+i,typeof(RectTransform),typeof(UnityEngine.UI.RawImage),typeof(UnityEngine.UI.Button));
    var pic=go.GetComponent<UnityEngine.UI.RawImage>();
    var tr=pic.rectTransform;tr.SetParent(pop,false);tr.sizeDelta=new Vector2(168,53);
    pic.texture=atlas;
    var bt=go.GetComponent<UnityEngine.UI.Button>();bt.targetGraphic=pic;
    bt.transition=UnityEngine.UI.Selectable.Transition.None;
    bt.onClick.AddListener(delegate{if(displaying&&slot<rows.Count)Choose(rows[slot]);});
    pics.Add(pic);taps.Add(bt);
  }
  var quit=new GameObject("退出桌宠",typeof(RectTransform),typeof(UnityEngine.UI.RawImage),typeof(UnityEngine.UI.Button));
  quitBubble=quit.GetComponent<UnityEngine.UI.RawImage>();quitBubble.texture=atlas;
  quitBubble.rectTransform.SetParent(pop,false);quitBubble.rectTransform.sizeDelta=new Vector2(134,42);
  var exit=quit.GetComponent<UnityEngine.UI.Button>();exit.targetGraphic=quitBubble;
  exit.transition=UnityEngine.UI.Selectable.Transition.None;
  var nav=exit.navigation;nav.mode=UnityEngine.UI.Navigation.Mode.None;exit.navigation=nav;
  exit.onClick.AddListener(delegate{
    if(!displaying||!quitBubble.gameObject.activeInHierarchy||Time.unscaledTime<quitReadyAt)return;
    HideBubbles();QuitPet();
  });
  quit.SetActive(false);
  Log("Snowberry ready");
 }
 TMPro.TMP_Text gameStatus;
 bool badGamePreferences;
 // The game page may open after foreground focus has already returned to the pet.
 // Retain only the recent match time and existing helper status, never the application or keys.
 float recentGameUntil;
 bool recentHelper;
 static string GameHint(int mode,bool failed,bool bad,bool recent,bool linked){
   if(failed)return "模式已暂停，可重新选择";
   if(bad)return "设置无效，已默认关闭";
   if(mode==0)return "";
   if(!recent)return "近 30 秒未识别到游戏";
   return linked?"已识别 · 助手已连接":"已识别 · 助手未连接";
 }
 void GameStatusHint(bool games){
   string hint=games?GameHint(gameMode,gameFault,badGamePreferences,Time.realtimeSinceStartup<recentGameUntil,recentHelper):"";
   if(hint.Length==0){if(gameStatus)gameStatus.transform.parent.gameObject.SetActive(false);return;}
   if(!gameStatus){
     var bg=new GameObject("Game mode status",typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
     bg.rectTransform.SetParent(pop,false);bg.rectTransform.sizeDelta=new Vector2(165,26);bg.rectTransform.anchoredPosition=new Vector2(0,216);
     bg.color=new Color32(255,240,244,255);bg.raycastTarget=false;
     gameStatus=new GameObject("Game mode hint",typeof(RectTransform),typeof(TMPro.TextMeshProUGUI)).GetComponent<TMPro.TextMeshProUGUI>();
     gameStatus.rectTransform.SetParent(bg.rectTransform,false);gameStatus.rectTransform.sizeDelta=new Vector2(164,26);
     LoadTypeface();if(uiFont)gameStatus.font=uiFont;else if(walkCaption)gameStatus.font=walkCaption.font;
     gameStatus.raycastTarget=false;gameStatus.fontSize=14;gameStatus.alignment=TMPro.TextAlignmentOptions.Center;gameStatus.color=new Color32(116,15,43,255);
   }
   gameStatus.transform.parent.gameObject.SetActive(true);
   gameStatus.text=hint;
 }
 void ShowList(bool more,bool games=false){ gamePage=games;
   GameStatusHint(games);

   rows.Clear();
   var group=more?secondPage:firstPage;
   foreach(var id in group){
     if(id=="walk"&&walkBox||id=="quiet"&&quietUI||id=="music"&&actions.ContainsKey("settings")||actions.ContainsKey(id))rows.Add(id);
     else if(!more&&id=="macaroon"&&actions.ContainsKey("jumpoff"))rows.Add("jumpoff");
   }
   if(more&&rows.Count>6)rows.Remove("jumpoff");
   if(rows.Count>6)rows.RemoveRange(6,rows.Count-6);
   if(games){rows.Clear();for(int j=1;j<gameTags.Length;j++)rows.Add(gameTags[j]);rows.Add("back");}else{if(!more&&gameButtons)rows.Insert(Math.Min(3,rows.Count),"games");rows.Add(more?"back":"plus");}
   bool home=!more&&!games;
   float shift=home?QuitStep*.5f:games&&(gameMode!=0||badGamePreferences||gameFault)?-17f:0f;
   quitBubble.gameObject.SetActive(home);
   if(home)quitBubble.rectTransform.anchoredPosition=new Vector2(0,-(rows.Count-1)*26.5f-shift);
   for(int i=0;i<pics.Count;i++){
     bool active=i<rows.Count; pics[i].gameObject.SetActive(active);
     if(active)pics[i].rectTransform.anchoredPosition=new Vector2(0,((rows.Count-1)*.5f-i)*53+shift);
   }
 }
 void OpenBubbles(){
   actions.Clear();
   foreach(var x in (IEnumerable)Read(ring,"buttonsInstances")){
     if(!(bool)Read(x,"unlocked"))continue;
     string id=(string)Read(x,"id");if(!String.IsNullOrEmpty(id))actions[id]=x;
   }
   if(actions.Count==0)return;
   displaying=true;
   ring.enabled=false;veil.alpha=0;
   ring.transform.localScale=V.one*.015f;
   quitReadyAt=0;ShowList(false);openedAt=Time.unscaledTime;
   pop.gameObject.SetActive(true);
 }
 void HideBubbles(){
   if(pop)pop.gameObject.SetActive(false);
   displaying=false;
   if(!ring)return;
   openField.SetValue(ring,false);ring.transform.localScale=V.zero;
   if(veil){veil.alpha=1;}
   ring.enabled=true;
 }
 void Choose(string id){
   if(id=="games"){ShowList(false,true);return;}if(gamePage&&id!="back"){GameChoice(id);return;}
   if(id=="plus"||id=="back"){
     if(id=="back")quitReadyAt=Time.unscaledTime+GetDoubleClickTime()*.001f;
     ShowList(id=="plus");return;
   }
   if(id=="walk"||id=="quiet"){
    var t=id=="walk"?walkBox:quietUI;
    if(t)t.isOn=!t.isOn;
    return;
   }
   object act;
   if(!actions.TryGetValue(id=="music"?"settings":id,out act))return;
   HideBubbles();
   act.GetType().GetMethod("ExecuteAction",Fields).Invoke(act,null);
   if(id=="music")handler.StartCoroutine(JumpDance());
 }
 IEnumerator JumpDance(){
   yield return null;yield return null;
   var scroll=pages[0].canvas.Find("Main Menu").GetComponent<UnityEngine.UI.ScrollRect>();
   scroll.verticalNormalizedPosition=.657f;
 }
 void PaintBubbles(){
   var canvas=(RectTransform)pop.parent;
   float k=Mathf.Min(1.10f,Screen.height/510f);
   bool home=quitBubble.gameObject.activeSelf;
   float span=53*(rows.Count-1)+56+(home?QuitStep:0f);
   if(gamePage&&(badGamePreferences||gameFault||gameMode!=0))span=Mathf.Max(span,462f);
   var cam=Camera.main;
   V f=cam.WorldToScreenPoint(root.position),h=cam.WorldToScreenPoint(root.TransformPoint(V.up*1.46f));
   float ht=Mathf.Abs(h.y-f.y);
   float x=f.x,cy=(f.y+h.y)/2;
   float left,right,low,high;VisibleArea(out left,out right,out low,out high);
   k=Mathf.Min(k,Mathf.Min((high-low-12)/span,(right-left-8)/168));
   float sign=right-x<ht*.45f+165*k?-1:1;
   x=Mathf.Clamp(x+sign*(ht*.425f+93*k),left+85*k,right-85*k);
   cy=Mathf.Clamp(cy,low+span*k*.5f+6,high-span*k*.5f-6);
   float u=canvas.rect.width/Screen.width;
   pop.anchoredPosition=new Vector2(x-Screen.width*.5f,cy-Screen.height*.5f)*u;
   float ease=Mathf.SmoothStep(.93f,1,(Time.unscaledTime-openedAt)*8);
   pop.localScale=V.one*(u*k*ease);
   V mouse=Input.mousePosition;
   bool over=false;
   var rootCanvas=pop.GetComponentInParent<Canvas>().rootCanvas;
   var uiCamera=rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:rootCanvas.worldCamera;
   for(int i=0;i<rows.Count;i++){
     string id=rows[i];int idx=Array.IndexOf(sheet,id);
     bool hover=RectTransformUtility.RectangleContainsScreenPoint(pics[i].rectTransform,mouse,uiCamera);
     over|=hover;
     bool ticked=GameTicked(id)||id=="walk"&&ToggleState(walkBox)||id=="quiet"&&ToggleState(quietUI);
     int col=hover?1:ticked?2:0;
     int g=Array.IndexOf(gameTags,id);int count=g>=0?gameTags.Length:sheet.Length;if(g>=0)idx=g; pics[i].texture=g>=0?gameButtons:atlas;pics[i].uvRect=new Rect(col/3f,1-(idx+.941667f)/count,1/3f,.883334f/count);
     // The atlas carries the selected state. Keep the hit rectangle stable.
   }
   if(home){
     bool hover=RectTransformUtility.RectangleContainsScreenPoint(quitBubble.rectTransform,mouse,uiCamera);
     over|=hover;
     // Use only the centre of the final atlas cell, keeping the hit box tight.
     int col=hover&&Time.unscaledTime>=quitReadyAt?1:0;
     quitBubble.uvRect=new Rect((168f*col+17f)/504f,9f/960f,134f/504f,42f/960f);
   }
   if(Input.GetKeyDown(KeyCode.Escape)||(!over&&Input.GetMouseButtonDown(0)))HideBubbles();
   else if(!gamePage&&over&&Mathf.Abs(Input.mouseScrollDelta.y)>.1f)ShowList(Input.mouseScrollDelta.y<0);
 }
 void Bubbles(){
   if(!ring||!pop||bubbleFault)return;
   try{
    bool open=(bool)openField.GetValue(ring);
    if(!displaying&&open)OpenBubbles();
    if(displaying&&!open)HideBubbles();
    if(displaying)PaintBubbles();
   }catch(Exception ex){HideBubbles();bubbleFault=true;Log("native fallback "+ex);}
 }


 static TMPro.TMP_FontAsset uiFont;
 static bool attempted;
 static void LoadTypeface(){
   if(attempted)return;
   attempted=true;
   try{
    var dir=Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
    foreach(string file in new[]{"msyhbd.ttc","msyh.ttc","NotoSansSC-VF.ttf"}){
     string path=Path.Combine(dir,file);
     if(!File.Exists(path))continue;
     var family=TMPro.TMP_FontAsset.CreateFontAsset(path,0,64,7,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,2048,2048);
     if(!family||!family.material)continue;
     uiFont=family;Log("FONT "+file+" "+family.name);break;
    }
   }catch(Exception e){Log("font fallback "+e);}
 }
 void StyleText(TMPro.TMP_Text tx){
    if(!tx||tx.color.a<.01f)return;
    LoadTypeface();
    if(uiFont){
      if(tx.text=="BLENDSHAPES"||tx.text=="Blendshapes")tx.text="表情调节";
      if(tx.name=="Label"||tx.name=="Item Label"){
        switch(tx.text){
          case "VERY HIGH":case "Very High":tx.text="极高";break;
          case "VERY LOW":case "Very Low":tx.text="极低";break;
          case "HIGH":case "High":tx.text="高";break;
          case "MEDIUM":case "Medium":tx.text="中";break;
          case "LOW":case "Low":tx.text="低";break;
          case "ULTRA":case "Ultra":tx.text="超高";break;
        }
      }
    }
    if(uiFont && tx.font!=uiFont){
      tx.font=uiFont;
      tx.fontSharedMaterial=uiFont.material;
      float size=tx.fontSize;
      var box=tx.rectTransform;
      if(tx.transform.parent.name=="AvatarItemPrefab(Clone)"&&box.rect.height<100){
        box.sizeDelta+=new Vector2(0,58);
        tx.fontSize=tx.name=="Title"?90:76;
      }
      else if(size>=48&&size<=70&&box.rect.height>=140){
        tx.fontSize=86;
        if(tx.name=="Label"){tx.fontSizeMin=52;tx.fontSizeMax=86;tx.enableAutoSizing=true;}
      }
      else if(size>0&&size<26)tx.fontSize=box.rect.height<=21?15:Mathf.Min(26,Mathf.Max(18,size*(size>=19?1.21f:1.1f)));
      string parent=tx.transform.parent.name;
      if(parent=="NSFW"){
        tx.fontSize=68;
        box.sizeDelta+=new Vector2(120,45);
        box.anchoredPosition-=new Vector2(24,0);
      }
      if(parent=="AI INPUT" && tx.name=="Text")box.anchoredPosition+=new Vector2(0,60);
      if(parent=="AI INPUT" && tx.name=="Text (1)"){tx.fontSize=16;box.anchoredPosition+=new Vector2(0,4);}
      if(tx.name=="INFO"&&(parent=="ScreenSaverToggle"||parent=="IK Fix"||parent=="Walking")){
        tx.fontSize=parent=="Walking"?16:17;
        box.anchoredPosition-=new Vector2(0,parent=="Walking"?17:8);
      }
      if(tx.name=="INFO"&&parent=="BLUR")tx.fontSize=18;
      tx.characterSpacing=0;
    }
    Color ink=(tx.transform.parent.name=="Remove"||tx.transform.parent.name=="BLUR")?Color.white:new Color(.104f,.027f,.058f,1);
    if(tx.color!=ink)tx.color=ink;
 }

 // TMP clones its template when an hours/minutes menu opens. Theme both the
 // inactive source and already-open instances, including Selectable tints.
 static void AlarmPalette(RectTransform page){
   foreach(var dd in page.GetComponentsInChildren<TMPro.TMP_Dropdown>(true)){
     if(dd.name!="Hours"||dd.options.Count!=24)continue;
     bool changed=false;
     for(int i=0;i<24;i++){
       string title=i.ToString("00");if(dd.options[i].text==title)continue;
       dd.options[i].text=title;changed=true;
     }
     if(changed)dd.RefreshShownValue();
   }
   var ink=new Color32(50,18,30,255);var rose=new Color32(161,23,54,255);
   foreach(var img in page.GetComponentsInChildren<UnityEngine.UI.Image>(true)){
     if(img.name!="Dropdown List"&&img.name!="Item Background"&&img.name!="Item Checkmark"&&img.name!="Template")continue;
     if(img.name=="Template"&&img.transform.parent.name!="Hours"&&img.transform.parent.name!="Minutes")continue;
     img.material=null;img.color=img.name=="Item Checkmark"?(Color)rose:Color.white;
   }
   foreach(var tg in page.GetComponentsInChildren<Toggle>(true)){
     bool item=tg.name=="Item"||tg.name.StartsWith("Item ",StringComparison.Ordinal);
     bool day=tg.name=="Monday"||tg.name=="Tuesday"||tg.name=="Wednesday"||tg.name=="Thursday"||tg.name=="Friday"||tg.name=="Saturday"||tg.name=="Sunday";
     if(!item&&!day)continue;
     if(tg.targetGraphic){tg.targetGraphic.material=null;tg.targetGraphic.color=Color.white;}
     var c=tg.colors;
     c.normalColor=day?(Color)new Color32(255,224,230,255):(Color)new Color32(255,248,249,255);
     c.highlightedColor=new Color32(255,215,224,255);c.selectedColor=new Color32(255,208,217,255);
     c.pressedColor=new Color32(249,188,200,255);c.disabledColor=new Color32(243,234,237,255);c.colorMultiplier=1;
     tg.colors=c;
     if(tg.graphic){tg.graphic.material=null;tg.graphic.color=rose;}
     var txt=tg.GetComponentInChildren<TMPro.TMP_Text>(true);
     if(txt){
       if(day&&txt.transform.GetSiblingIndex()!=txt.transform.parent.childCount-1){var parent=txt.transform.parent;txt.transform.SetParent(tg.transform,false);txt.transform.SetParent(parent,false);}
       txt.color=day&&tg.isOn?Color.white:(Color)ink;
     }
   }
 }
 readonly HashSet<Transform> bright=new HashSet<Transform>();
 int visiblePanels;
 float themeNext;
 bool themeFailed;
 void Theme(){
  if(themeFailed)return;
  try{
    if(libContent&&libContent.gameObject.activeInHierarchy){
     for(int i=0;i<libContent.childCount;i++){
      Transform entry=libContent.GetChild(i);
      if(entry.name=="AvatarItemPrefabDLC(Clone)"&&entry.gameObject.activeSelf)entry.gameObject.SetActive(false);
     }
    }
    int mask=0;
    for(int i=0;i<pages.Count;i++)if(pages[i].canvas&&pages[i].canvas.gameObject.activeInHierarchy)mask|=1<<i;
    if(mask==visiblePanels&&Time.unscaledTime<themeNext)return;
    visiblePanels=mask;
    themeNext=Time.unscaledTime+.27f;
    foreach(Page pg in pages){
     if(!pg.canvas||!pg.canvas.gameObject.activeInHierarchy)continue;
     var paper=pages[0].canvas.Find("OuterMenu/VRMMenu").GetComponent<UnityEngine.UI.Image>().sprite;
     foreach(var g in pg.canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true)){
      if(!g||!bright.Add(g.transform)||g.color.a<.04f)continue;
      string n=g.name,m=g.material.name,s=g.sprite?g.sprite.name:"";
      if(n=="Viewport"||s=="UIMask"||s=="DLC")continue;
      Color c;
      if(n.StartsWith("OuterMenu")||m=="Ui Background"){g.sprite=paper;c=new Color(1,.929f,.935f,1);}
      else if(m=="Ui Category")c=new Color(1,.994f,.985f,.91f);
      else if(m=="Ui Scroll Bar"||m=="Ui Slider Fill"||n=="Fill"||n=="Handle")c=new Color(.78f,.13f,.245f);
      else if(m=="Ui Slider Background")c=new Color(.94f,.81f,.829f);
      else if(n=="Checkmark"||m=="Ui Buttons On")c=new Color(.8f,.08f,.19f);
      else if(s=="check_box")c=new Color(.926f,.76f,.78f);
      else if(m=="Ui Buttons Off"||s=="Arrow_Down")c=new Color(.43f,.24f,.317f);
      else if(n=="Background"&&g.transform.parent.GetComponent<Toggle>())c=new Color(.946f,.804f,.82f);
      else if(g.GetComponent<UnityEngine.UI.Button>()&&s!=""&&!s.StartsWith("Background")&&s!="UISprite")c=new Color(.59f,.145f,.25f);
      else if(m=="Ui Buttons"||m=="Ui Dropdown Background"||g.GetComponent<UnityEngine.UI.Button>())c=new Color(.984f,.834f,.85f);
      else if(s.StartsWith("Background_UI")||n=="Background"||m=="Ui Text Input")c=new Color(1,.976f,.974f);
      else if(m.StartsWith("Ui "))c=new Color(.61f,.22f,.3f);
      else continue;
      g.material=null;g.color=c;
     }
     foreach(var g in pg.canvas.GetComponentsInChildren<UnityEngine.UI.Text>(true)){
      if(!g||!bright.Add(g.transform)||g.color.a<.04f)continue;
      g.material=null;g.color=new Color(.115f,.03f,.061f);
      if(g.name=="SONG NAME FALLBACK"&&walkBox){
       var hint=Label(g.transform,"ChaosNote","播放音乐请用「更多 → 随乐跳舞」",0,0,540);
       hint.fontSize=23;
       hint.alignment=TMPro.TextAlignmentOptions.Center;
       var rect=hint.rectTransform;
       rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
       rect.anchoredPosition=new Vector2(0,29);
       g.color=new Color(0,0,0,0);
      }
     }
     foreach(var tx in pg.canvas.GetComponentsInChildren<TMPro.TMP_Text>(true)){
      if(tx&&tx.name=="Title"&&tx.text=="Name: 卡俄斯 · Chaos Q"&&tx.transform.parent.name=="AvatarItemPrefab(Clone)"){
         bool q2=false;
         foreach(var part in tx.transform.parent.GetComponentsInChildren<TMPro.TMP_Text>(true))if(part.text!=null&&part.text.EndsWith(" Q2"))q2=true;
         tx.text=q2?"Chaos Q2":"Chaos Q";
        }
        StyleText(tx);
     }
     if(pg.canvas.name=="AlarmMenuCanvas")AlarmPalette(pg.canvas);
    }
  }catch(Exception ex){themeFailed=true;Log("theme "+ex);}
 }

 // C: unframed digital clock. Atlas coordinates use logical pixels (3x texture).
 RectTransform dial;
 Texture2D dialAtlas;
 bool clockDown;int clockReadyFrame=-10;float clockHitScale;
 Vector2 clockStart,crown;
 float crownScale,clockPressedAt;
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 bool ClockZone(Vector2 cursor,float size){
   var d=cursor-lastAnchor;
   var h=cursor-crown;
   bool above=Mathf.Abs(h.x)<=Mathf.Max(34,crownScale*.32f)&&h.y>=crownScale*.235f&&h.y<=crownScale*.86f;
   bool display=Mathf.Abs(d.x)<=dial.sizeDelta.x*size*.52f&&Mathf.Abs(d.y)<=dial.sizeDelta.y*size*.56f;
   return above||((!foldClock||rest>.55f)&&display);
 }
 void ClickClock(Vector2 cursor,bool down,bool up,float size){
   bool inside=ClockZone(cursor,size);
   if(down){clockStart=cursor;clockPressedAt=Time.unscaledTime;clockDown=inside;}
   if(clockDown&&((cursor-clockStart).magnitude>9||Time.unscaledTime-clockPressedAt>.48f))clockDown=false;
   if(up){if(clockDown&&inside)foldClock=!foldClock;clockDown=false;}
 }
 // Combine the existing hit test with only the clock control. The native
 // window owns pointer events here, so a background app never shares a
 // successful toggle. Ignore stale coordinates when a window is disabled.
 public static bool ClockWindowHit(bool original){
   var p=current;
   if(original||p==null||!p.dial||!p.clockOn||!p.clockPlaced||p.clockFault||!p.root||!p.root.gameObject.activeInHierarchy||Time.frameCount-p.clockReadyFrame>1)return original;
   Pt2 mouse;Box win;
   if(!GetCursorPos(out mouse)||!GetWindowRect(p.petWindow,out win)||win.r<=win.l||win.b<=win.t||IsIconic(p.petWindow))return false;
   if(mouse.x<win.l||mouse.x>=win.r||mouse.y<win.t||mouse.y>=win.b)return false;
   Vector2 pointer=new Vector2((mouse.x-win.l)*Screen.width/(float)(win.r-win.l),(win.b-mouse.y)*Screen.height/(float)(win.b-win.t));
   return p.ClockZone(pointer,p.clockHitScale);
 }
 void ClockPointer(float size){
   clockReadyFrame=Time.frameCount;clockHitScale=size;
   Vector2 cursor=Input.mousePosition;
   if(!ClockZone(cursor,size)){clockDown=false;return;}
   ClickClock(cursor,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),size);
 }
 UnityEngine.UI.RawImage[] digits=new UnityEngine.UI.RawImage[5],smallDigits=new UnityEngine.UI.RawImage[5];
 UnityEngine.UI.RawImage pill,ringText;
 MonoBehaviour timerHost;
 System.Reflection.MethodInfo nextEntry;
 System.Reflection.FieldInfo ringingField;
 Toggle clockSetting;
 bool clockOn=true,foldClock=true,clockFault,wasRing,clockPlaced;
 float checkTimer,blinkEpoch;
 string alarmTime="";
 string clockConfig;
 Vector2 lastAnchor;
 static Rect DialUV(float x,float y,float w,float h){return new Rect(x/352,1-(y+h)/240,w/352,h/240);}
 UnityEngine.UI.RawImage Piece(string name,float x,float y,float w,float h){
   var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.RawImage));
   var g=go.GetComponent<UnityEngine.UI.RawImage>();g.texture=dialAtlas;g.raycastTarget=false;
   var rt=g.rectTransform;rt.SetParent(dial,false);rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=new Vector2(x,y);
   return g;
 }
 void ClockSave(){
   try{File.WriteAllText(clockConfig,clockOn?"on":"off");}
   catch(Exception ex){Log("Clock preference: "+ex.Message);}
 }
 void ClockSetting(Transform panel){
   clockConfig=Path.Combine(Path.GetDirectoryName(pref),"ChaosClock.ini");
   if(File.Exists(clockConfig)){var s=File.ReadAllText(clockConfig);clockOn=!s.StartsWith("off");foldClock=true;}
   clockSetting=Check(panel,"Clock31","桌宠时钟",90,96,clockOn);
   clockSetting.onValueChanged.AddListener(delegate(bool value){clockOn=value;foldClock=true;ClockSave();});
 }
 void BuildClock(){
   dialAtlas=new Texture2D(2,2,TextureFormat.RGBA32,false);
   if(!dialAtlas.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"ChaosClock.png"))))throw new Exception("clock png");
   var go=new GameObject("Chaos Clock",typeof(RectTransform),typeof(UnityEngine.UI.Image));
   dial=(RectTransform)go.transform;dial.SetParent(pop.parent,false);
   var hit=go.GetComponent<UnityEngine.UI.Image>();hit.color=Color.clear;
   hit.raycastTarget=false;
   for(int i=0;i<5;i++)digits[i]=Piece("Time"+i,new float[]{-38,-16,0,16,38}[i],0,32,48);
   pill=Piece("Alarm",0,-18,88,32);
   for(int i=0;i<5;i++)smallDigits[i]=Piece("Next"+i,10+new float[]{-18,-8,0,8,18}[i],-19,18,24);
   ringText=Piece("Ringing",10,-18,66,28);ringText.uvRect=DialUV(0,188,66,28);
   Log("Clock31 ready");
 }
 void ReadTimer(float now){
   if(now<checkTimer)return;
   checkTimer=now+1;alarmTime="";
   if(!timerHost){
     foreach(var mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())if(mb&&mb.GetType().Name=="AvatarBigScreenTimer"){
       timerHost=mb;if(mb.gameObject.activeInHierarchy)break;
     }
     if(!timerHost){checkTimer=now+4;return;}
     nextEntry=timerHost.GetType().GetMethod("GetNextAlarm",Fields);
     ringingField=timerHost.GetType().GetField("alarmActive",Fields);
     Log("Clock31 native timer "+(nextEntry!=null&&ringingField!=null));
   }
   object[] args={DateTime.MinValue};
   if(nextEntry!=null&&nextEntry.Invoke(timerHost,args)!=null)
      alarmTime=((DateTime)args[0]).ToString("HH':'mm",System.Globalization.CultureInfo.InvariantCulture);
 }
 void DrawDial(string text,string alarm,bool ringing,float now){
   if(wasRing!=ringing){wasRing=ringing;blinkEpoch=now;checkTimer=0;}
   bool lit=ringing&&(now-blinkEpoch)%1.2f<.72f;
   bool sub=(ringing||alarm.Length==5);
   dial.sizeDelta=new Vector2(105,sub?69:40);
   for(int i=0;i<5;i++){
     var big=digits[i];
     int n=i==2?10:text[i]-'0';
     big.uvRect=DialUV(n*32,lit?48:0,32,48);
     big.rectTransform.anchoredPosition=new Vector2(big.rectTransform.anchoredPosition.x,sub?13:0);
     var sm=smallDigits[i];sm.enabled=sub&&!ringing;
     if(sm.enabled)sm.uvRect=DialUV((i==2?10:alarm[i]-'0')*18,162,18,24);
   }
   pill.enabled=sub;
   pill.rectTransform.sizeDelta=new Vector2(88,32);
   pill.rectTransform.anchoredPosition=new Vector2(0,-18);
   pill.uvRect=DialUV(0,lit?127:95,88,32);
   ringText.enabled=ringing;
 }
 void ClockStep(){
  if(clockFault||!pop||!roamReady)return;
  try{
   if(!dial)BuildClock();
   float now=Time.unscaledTime;
   if(clockOn)ReadTimer(now);
   bool ringing=clockOn&&timerHost&&ringingField!=null&&(bool)ringingField.GetValue(timerHost);
   bool big=a.GetBool("isBigScreen");
   bool visible=clockOn&&root&&head&&(ringing||(!big&&!displaying&&!MenuVisible()))&&Screen.height>0&&Screen.width>0;
   if(!visible&&dial.gameObject.activeSelf)dial.gameObject.SetActive(false);
   if(!visible){clockReadyFrame=-10;clockDown=false;clockPlaced=false;return;}
   var cam=Camera.main;if(!cam)return;
   bool wasRinging=wasRing;
   DrawDial(DateTime.Now.ToString("HH':'mm",System.Globalization.CultureInfo.InvariantCulture),alarmTime,ringing,now);
   float px=(cam.WorldToScreenPoint(head.position+V.up*root.lossyScale.y)-cam.WorldToScreenPoint(head.position)).magnitude;
   float size=Mathf.Clamp(px/180f,.79f,1.42f);
   float k=Mathf.SmoothStep(0,1,rest);
   V top=cam.WorldToScreenPoint(head.TransformPoint(new V(0,.17f,0)));
   crown=top;crownScale=px;
   top.y+=.55f*px+10+size*dial.sizeDelta.y*.5f;
   V target=top;
   if(k>0){
    V prop=pastry&&sweet?cam.WorldToScreenPoint(sweet.bounds.center):cam.WorldToScreenPoint(ball.transform.position);
    if(pastry)prop.y-=.086f*px;target=V.Lerp(top,prop,k);
    target.x-=Mathf.Sin(k*3.141593f)*.46f*px;
    size=Mathf.Lerp(size,Mathf.Clamp(px/225f,.48f,1.26f),k);
   }
   float left,right,low,high;VisibleArea(out left,out right,out low,out high);
   if(big){size=Mathf.Clamp(Screen.height/760f,1.1f,2.15f);target.x=right-size*91;target.y=high-size*75;}
   float dx=dial.sizeDelta.x*size*.5f+3,dy=dial.sizeDelta.y*size*.5f+3;
   if(target.y>high-dy&&k<.05f){
    target.x+=(target.x+px*.40f+2*dx<right?1:-1)*(px*.40f+dx);
    target.y=high-dy;
   }
   Vector2 pos=new Vector2(Mathf.Clamp(target.x,left+dx,right-dx),Mathf.Clamp(target.y,low+dy,high-dy));
   lastAnchor=clockPlaced?Vector2.Lerp(lastAnchor,pos,1-Mathf.Exp(-Time.unscaledDeltaTime*22)):pos;clockPlaced=true;
   lastAnchor=new Vector2(Mathf.Clamp(lastAnchor.x,left+dx,right-dx),Mathf.Clamp(lastAnchor.y,low+dy,high-dy));
   float u=((RectTransform)dial.parent).rect.width/Screen.width;
   if(!ringing&&!wasRinging)ClockPointer(size);
   else{clockReadyFrame=-10;clockDown=false;}
   bool showing=!foldClock||ringing;
   if(dial.gameObject.activeSelf!=showing)dial.gameObject.SetActive(showing);
   dial.localScale=V.one*(size*u);
   dial.anchoredPosition=(lastAnchor-new Vector2(Screen.width*.5f,Screen.height*.5f))*u;
  }catch(Exception ex){clockFault=true;if(dial)dial.gameObject.SetActive(false);Log("Clock error "+ex);}
 }

 public static string ClockReply(string query,DateTime local){
   string q=(query??"").Trim().ToLowerInvariant().Replace(" ","").Replace("　","").TrimEnd('！','!','？','?','。','~','～','呀','啊','呢','啦','吗','了','吧','哦','嘛');
   if(System.Text.RegularExpressions.Regex.IsMatch(q,@"(?:不要|别再|别|不许|不用|不需要|停止|禁止|无需|不想|不必|无需再).{0,8}(?:报时|时间|几点|时刻|地球|祝愿|帕弥什)"))return null;
   if(System.Text.RegularExpressions.Regex.IsMatch(q,@"^(?:卡俄斯[，,]?|说说|聊聊|想起|想念|我想念|我们|我想|想|一起|再一次|回到|重返|返回|回去|回|我们的|美丽的|关于|再见[，,]?|你好[，,]?)*(?:地球|地球母亲)(?:见|真美|平安|好美|吧|了|呀|啊|好吗|是什么样的)?$"))return "愿每一位重返地球的人类之子，平安。";
   foreach(string prefix in new[]{"你好，","请问","麻烦告诉我","能告诉我","告诉我","卡俄斯","指挥官","小卡","另一个我"})if(q.Length>prefix.Length&&q.StartsWith(prefix))q=q.Substring(prefix.Length).TrimStart('，',',','、','：');
   bool pun=(q.Contains("帕弥什")||q.Contains("帕彌什"))&&!q.Contains("战双帕弥什")&&!q.Contains("戰雙帕彌什");
   if(pun&&(q.Contains("怎么")||q.Contains("如何")||q.Contains("看待")||q.Contains("认为")||q.Contains("感受")||q.Contains("说说")||q.Contains("评价")||q.Contains("觉得")||q.Contains("看法")||q.Contains("讨厌")||q.Contains("什么是")||q.Contains("是什么")||q.Contains("聊聊")||q=="帕弥什"||q=="帕弥什病毒"))
      return "帕弥什啊……我讨厌它。它让太多人的“明天见”落了空。另一个我，这一次，我们一起去接大家回家吧。";
   string[] timeQuestions={"现在几点","现在是几点","现在都几点","现在已经几点","现在有几点","现在几时","现在是几时","现在多少点","现在时间","现在的时间","当前时间","系统时间","现在什么时间","现在是什么时间","现在是什么时候","现在的时刻","报时","报一下时间","現在幾點","現在是幾點","whattimeisit"};
   bool ask=q=="time"||q=="时间"||q=="时间是多少"||q=="几点钟"||q=="幾點"||q=="几点几分"||q=="几点"||q=="都几点"||q=="几点了现在"||q=="几时"||q=="几点钟了现在";
   foreach(string question in timeQuestions)if(q==question||q=="请"+question||q=="帮我"+question||q==question+"钟"||q==question+"几分"||q==question+"是多少"||q=="可以"+question||q=="能"+question){ask=true;break;}
   bool hello=q=="你好"||q=="你好，我"||q=="早上好呀"||q=="早上好啊"||q=="早安，另一个我"||q=="早上好，卡俄斯"||q=="早，卡俄斯"||q=="早安，卡俄斯"||q=="你好，卡俄斯"||q=="卡俄斯你好"||q=="卡俄斯，早"||q=="嗨"||q=="在吗"||q=="早"||q=="早安"||q=="早上好"||q=="上午好"||q=="中午好"||q=="下午好"||q=="晚上好"||q=="hello"||q=="hi";
   if(!ask&&!hello)return null;
   int h=local.Hour;
   string stamp=ask?("现在是 "+local.ToString("HH':'mm",System.Globalization.CultureInfo.InvariantCulture)+"。"):"";
   if(h<5)return stamp+"这么晚还醒着呀，另一个我？早点睡吧。今晚换我来守夜。";
   if(h<11)return "早安，指挥官。"+stamp+"今天也一起出发吧。";
   if(h<14)return stamp+"中午好，指挥官。记得给午饭留点时间。";
   if(h<18)return stamp+"下午好，另一个我。要陪我歇一会儿吗？";
   if(h>=23)return stamp+"夜深了，指挥官。早点休息，明天见。";
   return stamp+"晚上好，指挥官。今天辛苦啦。";
 }
 public static System.Threading.Tasks.Task<string> LocalChat(LLMUnity.LLMCharacter model,string query,LLMUnity.Callback<string> reply,LLMUnity.EmptyCallback done,bool remember){
    string result=ClockReply(query,DateTime.Now);
    if(result==null)return model.Chat(query,reply,done,remember);
    if(remember){model.AddPlayerMessage(query);model.AddAIMessage(result);}
    if(reply!=null)reply(result);
    if(done!=null)done();
    if(remember&&!string.IsNullOrEmpty(model.save))return model.Save(model.save);
    return System.Threading.Tasks.Task.FromResult(result);
 }

 // Game36. Read the foreground executable name, never its memory or window text.
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,uint process);
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr process,uint flags,System.Text.StringBuilder name,ref int n);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
 [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr ShellExecuteW(IntPtr owner,string op,string file,string args,string folder,int show);
 struct GameEntry{
   public uint size,use,id;public UIntPtr heap;public uint module,threads,parent;public int priority;public uint flags;
   [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValArray,SizeConst=260)]public ushort[] wideName;
 }
 [System.Runtime.InteropServices.DllImport("kernel32.dll")]static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint pid);
 [System.Runtime.InteropServices.DllImport("kernel32.dll",EntryPoint="Process32FirstW",CharSet=System.Runtime.InteropServices.CharSet.Unicode,ExactSpelling=true)]static extern bool Process32First(IntPtr h,ref GameEntry e);
 [System.Runtime.InteropServices.DllImport("kernel32.dll",EntryPoint="Process32NextW",CharSet=System.Runtime.InteropServices.CharSet.Unicode,ExactSpelling=true)]static extern bool Process32Next(IntPtr h,ref GameEntry e);
 static string GamePath(uint pid){
   if(pid==0||pid==GetCurrentProcessId())return "";
   IntPtr h=OpenProcess(0x1000,false,pid);if(h==IntPtr.Zero)return "";
   try{int n=1024;var b=new System.Text.StringBuilder(n);return QueryFullProcessImageNameW(h,0,b,ref n)?b.ToString():"";}
   finally{CloseHandle(h);}
 }
 // Only consulted on focus changes, for launches outside the normal games libraries.
 // A failed parent lookup only skips the optional WeGame fallback for this foreground window.
 static bool railNotice;
 static bool FromRail(uint pid){
   if(pid==0)return false;
   try{return ScanRailParents(pid);}catch(Exception e){
     if(!railNotice){railNotice=true;Log("Game36: parent lookup unavailable ("+e.GetType().Name+")");}
     return false;
   }
 }
 static bool ScanRailParents(uint pid){
   var snap=CreateToolhelp32Snapshot(2,0);if(snap==new IntPtr(-1))return false;
   try{
     var ps=new Dictionary<uint,uint>();var hosts=new HashSet<uint>();
     var rec=new GameEntry{wideName=new ushort[260]};rec.size=(uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(GameEntry));
     for(bool ok=Process32First(snap,ref rec);ok;ok=Process32Next(snap,ref rec)){
       ps[rec.id]=rec.parent;
       int end=Array.IndexOf(rec.wideName,(ushort)0);if(end<=0||end>32)continue;
       var chars=new char[end];for(int j=0;j<end;j++)chars[j]=(char)rec.wideName[j];
       string n=new string(chars).ToLowerInvariant();
       if(n=="wegame.exe"||n=="tgp_daemon.exe"||n=="rail.exe"||n=="wegameservice.exe")hosts.Add(rec.id);
     }
     for(int i=0;i<5&&ps.TryGetValue(pid,out pid);i++)if(hosts.Contains(pid))return true;
     return false;
   }finally{CloseHandle(snap);}
 }
 static readonly string[] gameTags={"games","gameAuto","gameManual","gameOff","rail","steam","gameAdd","gameList"};
 int gameMode=0;bool rail=true,steam=true,gameFault,gameWanted,liveGame,gamePage,railChild;
 string gameFolder,gameIni,gameList,frontPath="";
 float checkFocus,checkList,gameAmount;
 uint frontPid;
 IntPtr frontWindow;
 long listStamp=-1;
 bool frontMatch;
 readonly HashSet<string> gamePaths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 Texture2D gameButtons;
 void LoadGame(){
   try{
     string[] args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"--datadir");
     gameFolder=n>=0&&args.Length>n+1?args[n+1]:Application.persistentDataPath;
     gameIni=Path.Combine(gameFolder,"ChaosGame.ini");gameList=Path.Combine(gameFolder,"Games.txt");
     gameButtons=GameTexture("GameMenu.png");gameMode=0;badGamePreferences=false;
     bool seen=false,bad=false;
     if(File.Exists(gameIni))foreach(string line in File.ReadAllText(gameIni).Split('\n')){
       var kv=line.Trim().Split('=');int v;
       if(kv[0].Trim()=="mode"){
         if(seen||kv.Length!=2||!int.TryParse(kv[1],out v)||v<0||v>2)bad=true;
         else gameMode=v;
         seen=true;continue;
       }
       if(kv.Length!=2||!int.TryParse(kv[1],out v))continue;
       if(kv[0]=="wegame")rail=v!=0;
       if(kv[0]=="steam")steam=v!=0;
     }
     if(!seen||bad){badGamePreferences=true;gameMode=0;Log("Game36: missing or invalid mode, disabled");}
     RefreshGames();
     Log("Game36 ready mode="+gameMode+" WeGame="+rail+" Steam="+steam);
   }catch(Exception e){gameMode=0;gameFault=false;badGamePreferences=true;Log("Game36: cannot load preferences, disabled ("+e.GetType().Name+")");}
 }
 void RefreshGames(){
   try{ReadGameList();}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void ReadGameList(){
   long stamp=File.Exists(gameList)?File.GetLastWriteTimeUtc(gameList).Ticks:0;
   if(listStamp==stamp)return;
   string[] lines;try{lines=stamp>0?File.ReadAllText(gameList).Split('\n'):new string[0];}catch(IOException){return;}
   gamePaths.Clear();foreach(string s in lines){string path=s.Trim().Trim('"');if(path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))gamePaths.Add(path);}
   listStamp=stamp;
 }
 void GameChoice(string id){
   if(id=="gameAdd"){
     HideBubbles();
     string picker=Path.Combine(Application.streamingAssetsPath,"GameAdd.exe");
     if(ShellExecuteW(IntPtr.Zero,"open",picker,"\""+gameList+"\"",gameFolder,1).ToInt64()>32)return;
     Log("Game49: picker unavailable, opening the list");
     id="gameList";
   }
   if(id=="gameList"){
     HideBubbles();string app=Path.Combine(Application.streamingAssetsPath,"GameList.exe");
     if(ShellExecuteW(IntPtr.Zero,"open",app,"\""+gameList+"\"",gameFolder,1).ToInt64()<=32)Log("Game36: cannot open list");
     else {listUntil=Time.realtimeSinceStartup+4f;listNext=0;}
     return;
   }
   if(id=="gameAuto"||id=="gameManual"||id=="gameOff"){badGamePreferences=false;gameFault=false;frontPid=0;frontPath="";frontMatch=false;}
   if(id=="gameAuto")gameMode=1;
   if(id=="gameManual")gameMode=2;
   if(id=="gameOff")gameMode=0;
   if(id=="rail")rail=!rail;
   if(id=="steam")steam=!steam;
   frontWindow=IntPtr.Zero;frontPid=0;checkFocus=0;checkList=0;recentGameUntil=0;recentHelper=false;
   if(gamePage)GameStatusHint(true);
   try{File.WriteAllText(gameIni,"mode="+gameMode+"\nwegame="+(rail?1:0)+"\nsteam="+(steam?1:0)+"\n");}catch(Exception e){Log("Game36 save "+e.Message);}
   if(id.StartsWith("game",StringComparison.Ordinal))HideBubbles();
 }
 bool GameTicked(string id){
   return id=="games"&&liveGame||id=="gameOff"&&gameMode==0||id=="gameAuto"&&gameMode==1||id=="gameManual"&&gameMode==2||id=="rail"&&rail||id=="steam"&&steam;
 }
 static bool IsPgr(string n){
   string k=Path.GetFileNameWithoutExtension(n).Replace(" ","").Replace("_","").Replace("-","").ToLowerInvariant();
   if(k.StartsWith("pgr",StringComparison.Ordinal)){
     string suffix=k.Substring(3);
     if(suffix.EndsWith("64",StringComparison.Ordinal))suffix=suffix.Substring(0,suffix.Length-2);
     switch(suffix){
       case "":case "x":case "cn":case "tw":case "jp":case "kr":case "global":case "bilibili":case "bili":case "b":case "eu":case "us":case "sea":case "hmt":case "hk":case "gl":case "ww":case "international":case "oversea":case "pc":case "game":case "win64shipping":return true;
     }
   }
   return k=="punishinggrayraven"||k=="战双帕弥什";
 }
 static bool IgnoreClient(string n){
   if(n=="setup.exe"||n=="ffxivboot.exe"||n=="ffxivboot64.exe"||n=="ffxivupdater.exe"||n=="ffxivconfig.exe"||n=="ffxivconfig64.exe"||n=="wgagent.exe"||n.Contains("cefsubprocess"))return true;
   return n=="wegame.exe"||n=="steam.exe"||n=="explorer.exe"||n=="tgp_daemon.exe"||n=="rail.exe"||n=="wegameservice.exe"||n=="gameoverlayui.exe"||n=="gamelist.exe"||n.Contains("helper")||n.Contains("webview")||n.Contains("webclient")||n.Contains("launcher")||n.Contains("unins")||n.Contains("updater")||n.Contains("crash")||n.Contains("anticheat")||n.Contains("install")||n.Contains("reporter");
 }
 string markerPath;
 bool markerFound;
 bool RailMarker(string p){
   // No library enumeration. Only check a known marker near a game-like path.
   if(p.Length<5||p[1]!=':'||p[2]!='\\'||!(p.Contains("\\game\\")||p.Contains("\\binaries\\")||p.Contains("\\common_apps\\")||p.Contains("\\win64\\")||p.Contains("\\bin64\\")))return false;
   if(markerPath==p)return markerFound;
   markerPath=p;markerFound=false;
   try{
     string dir=Path.GetDirectoryName(p);
     for(int i=0;i<5&&!String.IsNullOrEmpty(dir)&&dir.Length>3;i++){
       if(File.Exists(Path.Combine(dir,@"rail_files\rail_game_identify.json"))){markerFound=true;break;}
       dir=Path.GetDirectoryName(dir);
     }
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(NotSupportedException){}
   return markerFound;
 }
 bool GameMatch(string path,bool byRail){
   if(String.IsNullOrEmpty(path))return false;
   if(gamePaths.Contains(path))return true;
   string p=path.ToLowerInvariant().Replace('/','\\'), n=Path.GetFileName(p);
   if(IsPgr(n))return true;
   if(IgnoreClient(n)||p.Contains("\\dependency_shared(")||p.Contains("\\dependency_shared\\")||p.Contains("\\steamworks shared\\")||p.Contains("\\_commonredist\\"))return false;
   if(p.Contains("\\steamapps\\common\\"))return steam;
   if(n=="ffxiv_dx11.exe"||n=="ffxiv.exe")return true;
   if(!rail)return false;
   if(byRail||p.Contains("\\rail_apps\\")||p.Contains("\\wegameapps\\common_apps\\"))return true;
   if(p.EndsWith(@"\nrc\binaries\win64\nrc-win64-shipping.exe",StringComparison.Ordinal))return true;
   if(p.EndsWith(@"\client\binaries\win64\client-win64-shipping.exe",StringComparison.Ordinal)&&
     (p.Contains("\\wuthering waves")||p.Contains("\\鸣潮")||p.Contains("\\wutheringwaves")))return true;
   return RailMarker(p);
 }
 bool AutoGame(float now){
   IntPtr win=GetForegroundWindow();if(win==IntPtr.Zero||IsIconic(win))return false;
   if(win!=frontWindow||now>=checkFocus){
     if(win!=frontWindow){frontWindow=win;frontPid=0;}
     uint pid;GetWindowThreadProcessId(win,out pid);checkFocus=now+.65f;
     if(pid!=frontPid||frontPath==""){
       frontPid=pid;frontPath=GamePath(pid);railChild=false;
       if(rail&&frontPath!=""&&!GameMatch(frontPath,false)&&!IgnoreClient(Path.GetFileName(frontPath).ToLowerInvariant())){
         Box rc;if(GetWindowRect(win,out rc)&&rc.r-rc.l>=480&&rc.b-rc.t>=270)railChild=FromRail(pid);
       }
     }
     frontMatch=GameMatch(frontPath,railChild);
   }
   return frontMatch;
 }
 [System.Runtime.InteropServices.DllImport("user32.dll",ExactSpelling=true,CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern IntPtr FindWindowW(string cls,string name);
 float listUntil,listNext;
 void PlaceListOnce(){
   float now=Time.realtimeSinceStartup;if(now>=listUntil||now<listNext)return;listNext=now+.2f;
   try{
     var win=FindWindowW(null,"卡俄斯   /   游戏名单");uint pid;Box rc,work,desktop;
     if(win==IntPtr.Zero||GetWindowThreadProcessId(win,out pid)==0||!String.Equals(GamePath(pid),Path.Combine(Application.streamingAssetsPath,"GameList.exe").Replace('/','\\'),StringComparison.OrdinalIgnoreCase))return;
     if(!GetWindowRect(win,out rc)||!GetWindowRect(petWindow,out desktop)||!Area(rc,out work))return;
     int w=rc.r-rc.l,h=rc.b-rc.t;if(w<100||h<100)return;listUntil=0;
     int cx=(desktop.l+desktop.r)/2,cy=(desktop.t+desktop.b)/2;
     if(cx<rc.l-160||cx>rc.r+160||cy<rc.t-240||cy>rc.b+240)return;
     int x=(cx<(work.l+work.r)/2)?work.r-w-18:work.l+18;int y=rc.t;
     if(Math.Abs(cx-(x+w/2))<w/2+160)y=(cy<(work.t+work.b)/2)?work.b-h-18:work.t+18;
     SetWindowPos(win,IntPtr.Zero,Math.Max(work.l,Math.Min(work.r-w,x)),Math.Max(work.t,Math.Min(work.b-h,y)),0,0,0x15);
   }catch(Exception){listUntil=0;}
 }
 void GameState(float dt){
   if(listUntil>0)PlaceListOnce();
   if(gameFault)return;
   try{
     float now=Time.realtimeSinceStartup;
     if(gameMode!=0&&now>=checkList){
       checkList=now+1;var last=listStamp;RefreshGames();
       if(last!=listStamp){
         checkFocus=0;frontPid=0;lastGameWin=IntPtr.Zero;recentGameUntil=0;recentHelper=false;
       }
     }
     bool wasWanted=gameWanted;
     gameWanted=gameMode==2||gameMode==1&&AutoGame(now);
     if(gameWanted&&perched!=IntPtr.Zero&&handler){sitUntil=now;Resting(now,dt);}
     else if(gameWanted&&!wasWanted&&handler&&(a.GetBool("isTaskbarSit")||a.GetBool("isWindowSit")))InvokeHost("ForceExitWindowSitting");
     bool cut=a.GetBool("isBigScreen")||a.GetBool("isDragging")||a.GetBool("isDancing")||a.GetBool("isCustomDancing")||a.GetBool("IsSleeping")||a.GetBool("isEating")||a.GetBool("isDrinking")||a.GetBool("isSitting")||rest>0||seat>0||a.GetBool("isTaskbarSit")||a.GetBool("isWindowSit");
     liveGame=gameWanted&&!cut;
     gameAmount=cut?0:Mathf.MoveTowards(gameAmount,liveGame?1:0,dt*(liveGame?2.85f:4.8f));
     if(gameAmount<=0){PanelInput(false);
       if(hasMouse||punch>=0){punch=-1;mouseL=mouseR=false;clickPulse=flashL=flashR=0;for(int i=0;i<pressed.Length;i++){if(keyDown[i]>0){capMesh[i].uv=upMap[i];caps[i].localPosition=centers[i];}pressed[i]=false;keyDown[i]=0;}}
       if(deck&&deck.activeSelf)deck.SetActive(false);
       if(deck){lastFocus=-1;liftAge=1;tipPos=new V(.127f,.014f,.05f);}hasMouse=false;return;
     }
     if(!deck)BuildDeck();
     bool playing=liveGame&&!displaying&&!MenuVisible();
     SampleDeck(dt,playing);
     if(playing&&padFocus!=IntPtr.Zero){
       recentGameUntil=now+30f;
       recentHelper=padWindow!=IntPtr.Zero&&padConnected;
     }
   }catch(Exception e){GameStop(e);}
 }
 void GameStop(Exception e){
   gameAmount=0;gameMode=0;gameFault=true;gameWanted=liveGame=false;
   try{PanelInput(false);}catch(Exception){}
   if(deck)deck.SetActive(false);Log("Game36 paused. Use the menu to retry or turn off. "+e.GetType().Name);
 }

 // The input display is separate from Unity's device registration.
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern IntPtr FindWindowExW(IntPtr parent,IntPtr after,string klass,string text);
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr SendMessageTimeoutW(IntPtr target,uint msg,IntPtr focus,IntPtr empty,uint flags,uint wait,out IntPtr reply);
 IntPtr padWindow,padFocus;
 float padRetry,padFind;
 uint lights;
 bool padConnected,checkGame,padLeft,padRight;
 IntPtr lastGameWin;
 void PanelInput(bool active){
   lights=0;padLeft=padRight=false;
   if(!active&&padFocus==IntPtr.Zero)return;
   var focus=active?GetForegroundWindow():IntPtr.Zero;
   if(focus!=lastGameWin){
     lastGameWin=focus;uint pid=0;
     if(focus!=IntPtr.Zero)GetWindowThreadProcessId(focus,out pid);
     string path=pid==0?"":GamePath(pid);
     string name=path==""?"":Path.GetFileName(path).ToLowerInvariant();
     checkGame=name!=""&&(IsPgr(name)||GameMatch(path,false));
     if(!checkGame&&rail&&name!=""&&!IgnoreClient(name)){
       Box rc;if(GetWindowRect(focus,out rc)&&rc.r-rc.l>=480&&rc.b-rc.t>=270)checkGame=FromRail(pid);
     }
   }
   if(!checkGame)focus=IntPtr.Zero;
   if(focus==IntPtr.Zero&&padFocus==IntPtr.Zero)return;
   float now=Time.realtimeSinceStartup;
   if(padWindow==IntPtr.Zero&&focus!=IntPtr.Zero&&now>=padFind){
     padFind=now+.09f;
     string id=GetCurrentProcessId().ToString();
     padWindow=FindWindowExW(new IntPtr(-3),IntPtr.Zero,null,"ChaosPlay36-"+id);
     if(padWindow==IntPtr.Zero&&now>=padRetry){
       padRetry=now+7;
       var program=Path.Combine(Application.streamingAssetsPath,"ChaosGamePad.exe");
       if(File.Exists(program))ShellExecuteW(IntPtr.Zero,"open",program,id,Application.streamingAssetsPath,0);
     }
   }
   padFocus=focus;
   if(padWindow==IntPtr.Zero)return;
   IntPtr response;
   if(SendMessageTimeoutW(padWindow,0x8000+361,focus,IntPtr.Zero,0x22,4,out response)==IntPtr.Zero){
     padWindow=IntPtr.Zero;padConnected=false;return;
   }
   if(focus==IntPtr.Zero)return;
   long v=response.ToInt64();
   if((v&0x100000000L)==0)return;
   lights=unchecked((uint)v);
   padLeft=(v&(1L<<33))!=0;padRight=(v&(1L<<34))!=0;
   if(!padConnected){Log("Game36 gamepad linked");padConnected=true;}
 }


 // Local props with separate keycap geometry. +X is viewer right, +Y points up the tilted play surface.
 GameObject deck;
 Texture2D keySheet;
 Material keyInk;
 readonly List<Mesh> builtDeck=new List<Mesh>();
 readonly int[] gameKeys={49,50,51,52,53,81,87,69,82,84,65,83,68,70,71,90,88,67,86,66,16,32,17};
 readonly Transform[] caps=new Transform[23];
 readonly Mesh[] capMesh=new Mesh[23];
 readonly Vector2[][] upMap=new Vector2[23][],pressMap=new Vector2[23][];
 readonly bool[] pressed=new bool[23];
 readonly float[] keyDown=new float[23];
 readonly V[] centers=new V[23];
 Transform puck,pad;
 readonly int[] extra={0,0,54,55,56,0,0,85,73,79,0,0,74,75,76};
 readonly Vector2[][] altMap=new Vector2[15][];
 readonly bool[] brightAlt=new bool[23];
 int lastFocus=-1;float liftAge=1;V liftStart;
 Renderer clickL,clickR;
 V puckPos,tipPos;
 bool hasMouse,mouseL,mouseR;
 int punch=-1;
 float clickPulse,flashL,flashR;
 readonly Transform[] gameBones=new Transform[19];
 readonly Q[] deskRot=new Q[19];
 bool deskDrawn;V gameHips;
 Texture2D GameTexture(string name){
   var tex=new Texture2D(2,2,TextureFormat.RGBA32,name=="GameDeck.png");
   if(!tex.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,name))))throw new Exception("missing game texture "+name);
   if(name=="GameDeck.png"){tex.filterMode=FilterMode.Trilinear;tex.mipMapBias=-.48f;}
   return tex;
 }
 static Vector2[] Cell(int x,int y,int w,int h){
   float u=x/1536f,v=1-y/1536f,r=(x+w)/1536f,b=1-(y+h)/1536f;
   return new[]{new Vector2(u,b),new Vector2(u,v),new Vector2(r,v),new Vector2(r,b)};
 }
 Transform Tile(Transform parent,string label,float w,float h,Vector2[] uv,int order,float arch=0){
   var obj=new GameObject(label);obj.layer=tapFace.gameObject.layer;var tr=obj.transform;tr.SetParent(parent,false);
   var mesh=new Mesh();builtDeck.Add(mesh);mesh.name=label;
   int count=arch>0?10:1,row=count+1;
   var pts=new V[row*row];var map=new Vector2[pts.Length];var triangles=new int[count*count*6];
   for(int y=0;y<=count;y++)for(int x=0;x<=count;x++){
     int i=y*row+x;float u=x/(float)count,v=y/(float)count;
     float d=Mathf.Max(0,1-4*((u-.5f)*(u-.5f)+(v-.5f)*(v-.5f)));
     pts[i]=new V((u-.5f)*w,(v-.5f)*h,-arch*d);
     map[i]=new Vector2(Mathf.Lerp(uv[0].x,uv[2].x,u),Mathf.Lerp(uv[0].y,uv[2].y,v));
     if(y==count||x==count)continue;
     int j=(y*count+x)*6;
     triangles[j]=i;triangles[j+1]=i+row;triangles[j+2]=i+row+1;
     triangles[j+3]=i;triangles[j+4]=i+row+1;triangles[j+5]=i+1;
   }
   mesh.vertices=pts;mesh.uv=map;mesh.triangles=triangles;mesh.RecalculateBounds();
   obj.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=keyInk;r.sortingOrder=order;
   return tr;
 }
 static Vector2[] CapUV(int i,bool down){
   var q=Cell(i%8*148,628+i/8*120+(down?365:0),148,120);
   return new[]{q[0],q[3],q[1],q[2]};
 }
 void BuildDeck(){
   keySheet=GameTexture("GameDeck.png");
   keyInk=new Material(Shader.Find("Sprites/Default"));keyInk.mainTexture=keySheet;
   deck=new GameObject("Q2 | Ruby controller");deck.transform.SetParent(root,false);
   var top=deck.transform;
   var panel=Tile(top,"Glass",.484f,.298f,Cell(644,0,892,512),3);
   panel.localPosition=new V(.136f,0,0);
   pad=new GameObject("Pad").transform;pad.SetParent(top,false);
   Tile(pad,"Orbit",.259f,.229f,Cell(0,0,635,512),3).localPosition=new V(0,-.017f,.015f);
   pad.localPosition=new V(-.288f,-.041f,.048f);pad.localRotation=Q.Euler(43,0,-7);
   for(int i=0;i<caps.Length;i++){
     float x=i<20?-.023f+(i%5)*.074f:i==20?-.016f:i==21?.13f:.276f;
     centers[i]=new V(x,.096f-(i/5)*.048f,-.007f);
     if(i<15&&extra[i]!=0){var q=Cell((i/5*3+i%5-2)*148,1360,148,120);altMap[i]=new[]{q[0],q[3],q[1],q[2]};}
     upMap[i]=CapUV(i,false);pressMap[i]=CapUV(i,true);
     caps[i]=Tile(top,"Key "+i,i==21?.195f:i>=20?.083f:.073f,.049f,Cell(i%8*148,628+i/8*120,148,120),4);
     caps[i].localPosition=centers[i];capMesh[i]=caps[i].GetComponent<MeshFilter>().sharedMesh;
   }
   puck=Tile(pad,"Mouse",.128f,.158f,Cell(1194,630,338,468),5,.029f);
   clickL=Tile(puck,"Left",.051f,.052f,Cell(1208,1112,141,164),6).GetComponent<Renderer>();
   clickR=Tile(puck,"Right",.051f,.052f,Cell(1365,1112,141,164),6).GetComponent<Renderer>();
   clickL.transform.localPosition=new V(-.029f,.037f,-.029f);
   clickR.transform.localPosition=new V(.029f,.037f,-.029f);
   puckPos=new V(0,0,-.009f);tipPos=centers[6];
   int k=0;
   foreach(H id in new[]{H.Spine,H.Chest,H.Neck,H.Head,H.LeftShoulder,H.LeftUpperArm,H.LeftLowerArm,H.LeftHand,H.RightShoulder,H.RightUpperArm,H.RightLowerArm,H.RightHand,H.Hips,H.LeftUpperLeg,H.LeftLowerLeg,H.LeftFoot,H.RightUpperLeg,H.RightLowerLeg,H.RightFoot})gameBones[k++]=B(id);
 }
 static bool GamingButton(int key){return (GetAsyncKeyState(key)&0x8000)!=0;}
 void SampleDeck(float dt,bool active){
   Pt2 pt=new Pt2();bool valid=active&&GetCursorPos(out pt);
   float mx=0,my=0;
   if(valid){
     var mon=new MonitorData{size=System.Runtime.InteropServices.Marshal.SizeOf(typeof(MonitorData))};
     if(WorkRect(MonitorFromPoint(pt,2),ref mon)){
       mx=Mathf.Clamp01((float)(pt.x-mon.screen.l)/Mathf.Max(1,mon.screen.r-mon.screen.l))-.5f;
       my=.5f-Mathf.Clamp01((float)(pt.y-mon.screen.t)/Mathf.Max(1,mon.screen.b-mon.screen.t));
     }
   }
   PanelInput(active);
   bool l=active&&(GamingButton(1)||padLeft),r=active&&(GamingButton(2)||padRight);
   if(l&&!mouseL||r&&!mouseR)clickPulse=1;
   mouseL=l;mouseR=r;clickPulse=Mathf.MoveTowards(clickPulse,0,dt*7);
   flashL=l?.125f:Mathf.Max(0,flashL-dt);
   flashR=r?.125f:Mathf.Max(0,flashR-dt);
   clickL.enabled=flashL>0;clickR.enabled=flashR>0;
   V aim=new V(.070f*mx,.051f*my,-.004f+clickPulse*.006f);
   puckPos=V.Lerp(puckPos,aim,hasMouse?1-Mathf.Exp(-dt*21):1);
   hasMouse=valid;
   puck.localPosition=puckPos;puck.localRotation=Q.Euler(0,0,-puckPos.x*152);
   for(int i=0;i<gameKeys.Length;i++){
     int arrow=i==6?38:i==10?37:i==11?40:i==12?39:0;
     bool alt=active&&i<15&&extra[i]!=0&&(i<5&&GamingButton(100+i)||GamingButton(extra[i])||(lights&(1u<<(23+i/5*3+i%5-2)))!=0);
     bool b=alt||active&&((lights&(1u<<i))!=0||GamingButton(gameKeys[i])||i<5&&GamingButton(97+i)||arrow!=0&&GamingButton(arrow));
     bool swap=b&&alt!=brightAlt[i];
     if(b&&(!pressed[i]||swap))punch=i;
     if(b)brightAlt[i]=alt;
     pressed[i]=b;
     float prev=keyDown[i];keyDown[i]=b?1:Mathf.MoveTowards(prev,0,dt*5.5f);
     if(swap||(prev>0)!=(keyDown[i]>0))capMesh[i].uv=keyDown[i]>0?(brightAlt[i]?altMap[i]:pressMap[i]):upMap[i];
     if(prev!=keyDown[i])caps[i].localPosition=centers[i]+new V(0,-.003f,.004f)*keyDown[i];
   }
   if(punch>=0&&!pressed[punch]&&keyDown[punch]==0){punch=-1;for(int i=0;i<pressed.Length;i++)if(pressed[i]){punch=i;break;}}
   V target=punch>=0?centers[punch]:new V(.127f,.014f,.05f);
   if(punch>=0)target.z+=.036f;
   if(punch!=lastFocus){lastFocus=punch;liftStart=tipPos;liftAge=0;}
   liftAge=Mathf.Min(1,liftAge+dt*(punch<0?5.5f:10.5f));
   tipPos=V.Lerp(liftStart,target,GStep(liftAge))+new V(0,.018f,.034f)*Mathf.Sin(liftAge*3.14159265f);
 }
 void DeckArm(Transform ch,int side,V point,float k){
   int j=side>0?8:4;
   Transform sh=gameBones[j],up=gameBones[j+1],lo=gameBones[j+2],hand=gameBones[j+3];
   V origin=ch.InverseTransformPoint(sh.position);
   V touch=ch.InverseTransformPoint(point);
   float a1=up.localPosition.magnitude,a2=lo.localPosition.magnitude;
   V shoulderDir=new V(side*.108f,-.055f,.044f);
   V pivot=origin+shoulderDir.normalized*a1;
   Q q0=Aim(up.localPosition,pivot-origin);
   Q q1=Q.identity,q2=Q.identity;
   V goal=touch-V.up*.021f;
   float length=side>0?.171f:.202f;
   for(int pass=0;pass<3;pass++){
     V ray=goal-pivot;float d=Mathf.Clamp(ray.magnitude,.119f,a2+length-.002f);ray=ray.normalized;
     float mid=(d*d+a2*a2-length*length)/(2*d);
     V pole=new V(side*(side>0?-.18f:.35f),-1,-.47f);
     V elbow=pivot+ray*mid+(pole-ray*V.Dot(pole,ray)).normalized*Mathf.Sqrt(Mathf.Max(0,a2*a2-mid*mid));
     V upper=(elbow-pivot).normalized;
     V fore=(goal-elbow).normalized;
     q1=Q.Slerp(Aim(V.right,upper*side),Along(upper*side,new V(side*.72f,.35f,.56f)),.50f);
     Q transported=Aim(upper,fore)*q1;
     q2=Q.Slerp(transported,Along(fore*side,V.up),.72f);
     goal=touch-q2*V.up*.021f;
   }
   sh.localRotation=Q.Slerp(sh.localRotation,Q.Inverse(sh.parent.rotation)*ch.rotation*q0,k);
   up.localRotation=Q.Slerp(up.localRotation,Q.Inverse(q0)*q1,k);
   lo.localRotation=Q.Slerp(lo.localRotation,Q.Inverse(q1)*q2,k);
   hand.localRotation=Q.Slerp(hand.localRotation,Q.identity,k);
 }
 void ShowDeck(){
   if(gameAmount<=0||gameFault||!deck||deskDrawn)return;
   Camera cam=Camera.main;if(!cam)return;
   try{
     for(int i=0;i<19;i++)deskRot[i]=gameBones[i].localRotation;
     gameHips=hip.localPosition;deskDrawn=true;
     float k=GStep(gameAmount),t=Time.unscaledTime;
     var view=cam.transform.rotation*Q.Euler(-9,0,0)*Q.Euler(0,25,0);
     var orientation=view*Q.Euler(0,180,0);
     var feet=cam.transform.rotation*Q.Euler(0,199,0);
     hip.position=V.Lerp(hip.position,root.TransformPoint(new V(.004f*Mathf.Sin(t*1.7f),.432f+.003f*Mathf.Sin(t*2.2f),-.009f)),k);
     hip.rotation=Q.Slerp(hip.rotation,feet,k);
     for(int i=13;i<19;i++){
       float sign=i<16?-1:1;
       gameBones[i].rotation=Q.Slerp(gameBones[i].rotation,feet*Q.Euler(0,i%3==0?sign*7:0,-sign*1.3f),k);
     }
     var ch=gameBones[1];
     gameBones[0].rotation=Q.Slerp(gameBones[0].rotation,orientation,k*.86f);
     ch.rotation=Q.Slerp(ch.rotation,orientation*Q.Euler(2,0,0),k);
     gameBones[2].localRotation=Q.Slerp(gameBones[2].localRotation,Q.identity,k);
     head.rotation=Q.Slerp(head.rotation,orientation*Q.Euler(2+clickPulse*1.8f+Mathf.Sin(t*2)*1.4f,-7-puckPos.x*37+tipPos.x*8,2*Mathf.Sin(t*1.48f)),k*.88f);
     var tr=deck.transform;
     tr.position=ch.TransformPoint(new V(-.047f,-.079f-.108f*(1-k),.255f));
     tr.rotation=view*Q.Euler(12+35*(1-k),0,0);
     tr.localScale=V.one*(.82f+.28f*k);
     keyInk.SetColor("_Color",new Color(1,1,1,k));deck.SetActive(true);
     DeckArm(ch,1,pad.TransformPoint(puckPos+new V(0,-.012f,-.036f+clickPulse*.012f)),k);
     DeckArm(ch,-1,tr.TransformPoint(tipPos),k);
   }catch(Exception ex){UndoDeck();GameStop(ex);}
 }
 void UndoDeck(){
   if(!deskDrawn)return;
   deskDrawn=false;if(hip)hip.localPosition=gameHips;
   for(int i=0;i<19;i++)if(gameBones[i])gameBones[i].localRotation=deskRot[i];
 }
 void ReleaseGame(){
   PanelInput(false);UndoDeck();
   if(deck)UnityEngine.Object.Destroy(deck);
   if(keyInk)UnityEngine.Object.Destroy(keyInk);
   if(keySheet)UnityEngine.Object.Destroy(keySheet);
   if(gameButtons)UnityEngine.Object.Destroy(gameButtons);
   foreach(var mesh in builtDeck)if(mesh)UnityEngine.Object.Destroy(mesh);
 }


}