using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Obj=UnityEngine.Object;
using SM=UnityEngine.SkinnedMeshRenderer;

sealed class FormRig {
 // Scale only this display mesh. Match the Q2 floor by offsetting the pelvis.
 const float DisplayScale=1.12f;
 readonly List<Obj> resources=new List<Obj>();
 T Own<T>(T obj) where T:Obj{ resources.Add(obj);return obj; }
 GameObject model;
 Mesh mesh;
 SM skin,face;
 readonly List<SM> originals=new List<SM>();
 readonly List<bool> visible=new List<bool>();
 V[] basis,points;
 Vector2[] tex,uv;
 Transform root;
 readonly Transform[] joints=new Transform[288],driver=new Transform[288];
 readonly V[] rest=new V[288];
 readonly Q[] adjust=new Q[288];
 readonly List<int> driven=new List<int>();
 readonly Dictionary<string,Transform> source=new Dictionary<string,Transform>();
 readonly List<int> skirt=new List<int>();
 readonly int[] parents=new int[288];
 class Morph { public int kind;public ushort[] ids;public V[] delta; }
 readonly Morph[] morphs=new Morph[139];
 readonly float[] last=new float[80],power=new float[139];
 static readonly int[] maps={0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,34,30,103,104,98,105,101,102,100,99,31,32,33,-1,93,122,123,35,36,37,38,39,52,51,43,44,45,46,48,47,49,40,54,55,40,53,41,50,94,41,97,106,107,61,62,63};
 public bool Drives(SM s){return live&&s==face;}
 public bool HasExpression(int index){
   if(index<0||index>=maps.Length||maps[index]<0)return false;
   var m=morphs[maps[index]];
   return m!=null&&m.ids.Length!=0;
 }
 static V Vec(BinaryReader r){return new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
 static void Check(bool ok){if(!ok)throw new InvalidDataException("Q39 cache");}
 static int Range(int n,int max){Check(n>=0&&n<=max);return n;}
 static BoneWeight Weight(BinaryReader r){
   BoneWeight w=new BoneWeight();
   w.boneIndex0=Range(r.ReadUInt16(),287);w.weight0=r.ReadSingle();
   w.boneIndex1=Range(r.ReadUInt16(),287);w.weight1=r.ReadSingle();
   w.boneIndex2=Range(r.ReadUInt16(),287);w.weight2=r.ReadSingle();
   w.boneIndex3=Range(r.ReadUInt16(),287);w.weight3=r.ReadSingle();
   return w;
 }
 public void Load(Transform host,SM expression,string file){
   root=host;face=expression;
   foreach(var s in root.GetComponentsInChildren<SM>()){
     if(s.name=="Body"||s.name=="Silver"||s.name=="Garnet"||s.name=="Silk"||s==face){ originals.Add(s);visible.Add(s.enabled); }
   }
   Check(originals.Count==5);
   foreach(var tr in root.GetComponentsInChildren<Transform>())source[tr.name]=tr;
   if(new FileInfo(file).Length>64000000)throw new InvalidDataException();
   byte[] bytes=File.ReadAllBytes(file);Check(bytes.Length>=64);
   using(var hash=System.Security.Cryptography.SHA256.Create()){
     byte[] sum=hash.ComputeHash(bytes,0,bytes.Length-32);
     for(int i=0;i<32;i++)Check(bytes[bytes.Length-32+i]==sum[i]);
   }
   using(var r=new BinaryReader(new MemoryStream(bytes))){
     Check(r.ReadInt32()==0x3933514B);
     model=new GameObject("Kaesi • Local Q");model.SetActive(false);model.layer=face.gameObject.layer;
     model.transform.SetParent(host,false);model.transform.localScale=V.one*DisplayScale;
     mesh=Own(new Mesh());mesh.name="Local Q / 39";
     int n=r.ReadInt32();Check(n==10340);
     basis=new V[n];points=new V[n];V[] normal=new V[n];tex=new Vector2[n];uv=new Vector2[n];var weights=new BoneWeight[n];
     for(int i=0;i<n;i++){
       basis[i]=Vec(r);normal[i]=Vec(r);tex[i]=new Vector2(r.ReadSingle(),r.ReadSingle());weights[i]=Weight(r);
     }
     mesh.vertices=basis;mesh.normals=normal;mesh.uv=tex;
     int count=r.ReadInt32();Check(count==41331);
     var ids=new List<int>(count);
     for(int i=0;i<count;i++)ids.Add(Range(r.ReadUInt16(),n-1));
     int mats=r.ReadInt32();Check(mats==22);
     mesh.subMeshCount=mats;int[] idx=new int[mats];int start=0;
     for(int j=0;j<mats;j++){
       idx[j]=r.ReadInt32();int size=Range(r.ReadInt32(),count-start);Check(size%3==0);
       mesh.SetTriangles(ids.GetRange(start,size),j);start+=size;
     }
     Check(start==count);
     var textures=new Texture2D[Range(r.ReadInt32(),16)];
     for(int i=0;i<textures.Length;i++){
       var t=Own(new Texture2D(2,2,TextureFormat.RGBA32,true));
       Check(t.LoadImage(r.ReadBytes(Range(r.ReadInt32(),16777216))));textures[i]=t;
     }
     var materials=new Material[mats];var sample=face.sharedMaterials;
     var body=root.Find("Body").GetComponent<SM>().sharedMaterial;
     for(int i=0;i<mats;i++){
       Material m=Own(new Material(i>=14?sample[6]:i==5?sample[5]:i>=7?body:sample[0]));
       m.name="Form Q / "+i;
       foreach(string key in new[]{"_MainTex","_ShadeTexture","_EmissionMap"})m.SetTexture(key,textures[idx[i]]);
       m.SetFloat("_CullMode",0);m.SetFloat("_OutlineWidth",i==5?.1f:i>=7&&i<14?.14f:0);
       if(i>=7&&i<14)m.SetColor("_OutlineColor",new Color(.20f,.09f,.13f,1));
       materials[i]=m;
     }
     Check(r.ReadInt32()==288);
     Matrix4x4[] binds=new Matrix4x4[288];
     for(int i=0;i<288;i++){
       rest[i]=Vec(r);parents[i]=r.ReadInt32();adjust[i]=Q.identity;
       joints[i]=new GameObject("Q."+i).transform;joints[i].SetParent(model.transform,false);
       binds[i]=Matrix4x4.TRS(-rest[i],Q.identity,V.one);
     }
     for(int i=0;i<288;i++){
       int p=parents[i];Check(p>=-1&&p<i);
       if(p>=0)joints[i].SetParent(joints[p],false);
       joints[i].localPosition=rest[i]-(p>=0?rest[p]:V.zero);
     }
     Check(r.ReadInt32()==139);
     for(int i=0;i<morphs.Length;i++){
       var m=morphs[i]=new Morph();m.kind=r.ReadByte();
       int l=Range(r.ReadInt32(),50000);m.ids=new ushort[l];m.delta=new V[l];
       for(int j=0;j<l;j++){
         m.ids[j]=r.ReadUInt16();Check(m.ids[j]<(m.kind==0?i:n));
         m.delta[j]=m.kind==1?Vec(r):new V(r.ReadSingle(),m.kind==3?r.ReadSingle():0,0);
       }
     }
     Check(r.ReadInt32()==0x454E4439);
     Setup();
     mesh.bindposes=binds;mesh.boneWeights=weights;
     skin=model.AddComponent<SM>();skin.sharedMesh=mesh;skin.bones=joints;skin.rootBone=model.transform;skin.sharedMaterials=materials;
     skin.localBounds=new Bounds(new V(0,.72f,0),new V(2.4f,2.4f,2.4f));skin.updateWhenOffscreen=true;
     Pose();
   }
 }
 void Map(int i,string name){
   Transform tr;
   if(!source.TryGetValue(name,out tr))throw new Exception("Missing Q2 driver "+name);
   driver[i]=tr;driven.Add(i);
 }
 void Setup(){
   Map(11,"下半身");Map(30,"上半身");Map(31,"上半身2");Map(32,"首");Map(33,"頭");
   for(int k=0;k<2;k++){
     string side=k==0?"右":"左";int a=35+14*k,l=22+4*k;
     Map(a-1,side+"肩");Map(a,side+"腕");Map(a+5,side+"ひじ");Map(a+10,side+"手首");
     Map(l,side+"足");Map(l+1,side+"ひざ");Map(l+2,side+"足首");Map(283+k*2,side+"目");
     V axis=driver[a+5].localPosition.normalized;
     adjust[a]=Q.FromToRotation(rest[a+5]-rest[a],axis);
     adjust[a+5]=adjust[a+10]=Q.FromToRotation(rest[a+10]-rest[a+5],axis);
     for(int j=0;j<12;j++){
       int b=Math.Min(9,j*10/12);
       Map((k==0?269:256)+j,"後髪_内_"+side+"_0"+(1+b/2)+"_"+(1+b%2));
     }
     for(int j=0;j<3;j++)Map((k==0?247:243)+j,"横髪_"+side+"_0"+(j+1));
   }
   Map(237,"前髪_中央_01");Map(238,"前髪_中央_02");
   for(int i=75;i<213;i++)if(rest[i].y<.375f&&rest[parents[i]].y>=.375f)skirt.Add(i);
 }
 void MorphFace(){
   bool changed=false;for(int i=0;i<maps.Length;i++){
      float next=face.GetBlendShapeWeight(i)*.01f;
      if(Mathf.Abs(next-last[i])>.0001f){last[i]=next;changed=true;}
   }
   if(!changed)return;
   Array.Clear(power,0,power.Length);
   for(int i=0;i<maps.Length;i++)if(maps[i]>=0)power[maps[i]]+=last[i];
   Array.Copy(basis,points,points.Length);Array.Copy(tex,uv,uv.Length);
   for(int i=morphs.Length-1;i>=0;i--){
     float v=Mathf.Clamp01(power[i]);if(v==0)continue;
     Morph m=morphs[i];
     for(int j=0;j<m.ids.Length;j++){
       int p=m.ids[j];V d=m.delta[j]*v;
       if(m.kind==1)points[p]+=d;
       else if(m.kind==3)uv[p]+=new Vector2(d.x,d.y);
       else power[p]+=d.x;
     }
   }
   mesh.vertices=points;mesh.uv=uv;
 }
 // The slim PMX has a much narrower arm pivot. Only move the downwards
 // part of the swing out of the side ornament, leave raised arms alone.
 void Seating(){
   for(int k=0;k<2;k++){
     int a=k==0?35:49;float side=k==0?1:-1;
     Q chest=joints[31].rotation;
     V dir=Q.Inverse(chest)*(joints[a+5].position-joints[a].position).normalized;
     float down=Mathf.Clamp01((-dir.y-.50f)*2);
     joints[a].localPosition=rest[a]-rest[a-1]+new V(side*.019f,-.004f,.012f)*down;
     V goal=dir;
     goal.x+=side*down*Mathf.Clamp(.36f-side*dir.x,0,.25f);
     goal.z+=down*Mathf.Clamp(.115f-dir.z,0,.12f);
     Q correction=Q.FromToRotation(chest*dir,chest*goal);
     Q lower=joints[a+5].rotation;
     joints[a].rotation=correction*joints[a].rotation;
     joints[a+5].rotation=Q.Slerp(lower,correction*lower,.22f);
   }
 }
 public void Pose(){
   joints[11].position=driver[11].position-root.TransformVector(V.up*(.432f-.375f*DisplayScale));
   foreach(int i in driven){
     Q rot=driver[i].rotation*adjust[i];
     if(i>=237&&i<282)rot=Q.Slerp(driver[33].rotation,rot,.58f);
     joints[i].rotation=rot;
   }
   Seating();
   joints[33].localScale=driver[33].localScale;
   foreach(int i in skirt){
     Q leg=Q.Slerp(driver[22].rotation,driver[26].rotation,Mathf.Clamp01(.5f-rest[i].x*6));
     joints[i].rotation=Q.Slerp(driver[11].rotation,leg,rest[i].z>0?.85f:.36f);
   }
   MorphFace();
 }
 bool live;
 float[] originalExpression;
 public void Show(bool on){
   if(on!=live){
     live=on;model.SetActive(on);
     if(on){
       originalExpression=new float[maps.Length];
       for(int i=0;i<maps.Length;i++)originalExpression[i]=face.GetBlendShapeWeight(i);
     }else{
       if(face&&originalExpression!=null)for(int i=0;i<maps.Length;i++)face.SetBlendShapeWeight(i,originalExpression[i]);
       for(int i=0;i<originals.Count;i++)if(originals[i])originals[i].enabled=visible[i];
     }
   }
   if(on){
     Pose();foreach(var s in originals)if(s.enabled)s.enabled=false;
   }
 }
 public void Dispose(){
    if(model){Show(false);Obj.Destroy(model);}
    foreach(var obj in resources)if(obj)Obj.Destroy(obj);
 }
}
