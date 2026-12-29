"""MateEngine X3.3.0 Hotfix 1 only. Rebuild shared resources without the stock avatars."""
import sys,os,pathlib
sys.path.insert(0,'tools')
import UnityPy
src,dst=map(pathlib.Path,sys.argv[1:3])
assert src.resolve()!=dst.resolve()
def load(n):return UnityPy.load(str(src/n)).file
f=load("sharedassets0.assets")
l=load("level0")
assert f.objects[322].read().m_Name=="Body.baked" and l.objects[840].read().m_Name=="VRMModel"
tex={204,205,222,237,269,274}
for j in range(6,32):
 tex.update(x.m_Texture.m_PathID for _,x in f.objects[j].read().m_SavedProperties.m_TexEnvs if x.m_Texture.m_PathID)
print('remove textures',len(tex))
def cut(tree,anchors,scene=False):
 def remove(t):
  a=tree.objects[t].read()
  for child in a.m_Children: remove(child.m_PathID)
  g=a.m_GameObject.m_PathID
  for c in tree.objects[g].read().m_Component:tree.objects.pop(c.component.m_PathID,None)
  tree.objects.pop(g)
 for key in anchors:
  obj=tree.objects[key].read()
  tr=tree.objects[obj.m_Component[0].component.m_PathID].read()
  for child in tr.m_Children:remove(child.m_PathID)
  tr.m_Children=[];tr.save()
  if not scene:
   for c in obj.m_Component[1:]:tree.objects.pop(c.component.m_PathID,None)
   obj.m_Component=obj.m_Component[:1];obj.m_Name='EmptySlot';obj.m_IsActive=False;obj.save()
  else:
   obj.m_IsActive=False;obj.save()
   for c in obj.m_Component:
    z=tree.objects[c.component.m_PathID]
    if z.type.name=="Animator":
     a=z.read();a.m_Avatar.m_PathID=0;a.m_Avatar.m_FileID=0;a.save()
cut(f,[935,943,1016])
cut(l,[840],True)
# The reserved VRMModel object remains only as an inactive component template.
# Remove gallery pointers, DLC records, original prompt text and profile fields.
import struct
def field(s):
 b=s.encode('utf8');return struct.pack('<I',len(b))+b+bytes((-len(b))%4)
p=(dst/'StreamingAssets'/'Kaesi_prompt.txt').read_text('utf-8-sig').strip()
for k,offset in [(4264,208),(4410,144)]:
 o=l.objects[k];raw=o.get_raw_data()
 size=struct.unpack_from('<I',raw,offset)[0]
 assert b'Who you are:' in raw[offset+4:offset+40]
 o.set_raw_data((raw[:offset]+field(p)+raw[offset+4+(size+3)//4*4:]).replace(b'ZomeAI',b'KaesiQ'))
# Retire the legacy debug button. Only the chat page may clear a conversation.
g=l.objects[39].read()
assert g.m_Name=='Delete AI History' and any(c.component.m_PathID==4303 for c in g.m_Component)
g.m_IsActive=False;g.save()
o=l.objects[4303];raw=o.get_raw_data()
assert raw[48:54]==b'ZomeAI' and len(raw)==56 and struct.unpack_from('<q',raw,4)[0]==39
o.set_raw_data(raw[:12]+bytes(4)+raw[16:32]+bytes(12)+field(''))
o=l.objects[5279];b=o.get_raw_data()
assert len(b)==364 and b[60:64]==b'Zome' and struct.unpack_from('<I',b,144)[0]==3
o.set_raw_data(b[:32]+bytes(24+16)+b[96:144]+bytes(4)+b[-4:])
for k in [935,943,1016]:
 del f.objects[f.objects[k].read().m_Component[0].component.m_PathID];del f.objects[k]
for k in [*range(6,32),*range(303,344),*range(550,554),*range(2771,2913),*tex]:del f.objects[k]
new=bytearray()
data=(src/'sharedassets0.assets.resS').read_bytes()
for k,i in list(f.objects.items()):
 if i.type.name=='Sprite' and i.read().m_RD.texture.m_PathID in tex:del f.objects[k];continue
 if i.type.name not in ('Texture2D','Mesh','Cubemap'):continue
 a=i.read();s=a.m_StreamData
 if not s or not s.size:continue
 assert s.path=='sharedassets0.assets.resS'
 chunk=data[s.offset:s.offset+s.size]
 assert len(chunk)==s.size
 s.offset=len(new);new.extend(chunk);new.extend(bytes((-len(new))%16));a.save()
(dst/'sharedassets0.assets.resS').write_bytes(new)
for n,v in [('sharedassets0.assets',f),('level0',l)]:
 (dst/n).write_bytes(v.save())
 check=UnityPy.load(str(dst/n)).file
 from collections import Counter
 print(n,len(check.objects),Counter(i.type.name for i in check.objects.values()).most_common(5))
 for i in check.objects.values():
  assert i.type.name!='Avatar'
  if i.type.name=='Mesh':assert not i.read().m_Name.endswith('.baked')
  if i.type.name=='SkinnedMeshRenderer':assert i.read().m_Mesh.m_PathID not in range(303,344)
  if i.type.name=='Texture2D':assert i.path_id not in tex
  if i.type.name=='GameObject':assert not any(s in i.read().m_Name.lower() for s in ['lazuli','ayrina','aldina','zome_'])
print('Stock models removed. Stream bytes',len(new))

# Release hygiene: Blender can store a local .blend path inside the embedded
# preview's File metadata. Only anonymize that field in the packaged copy.
# Keep the GLB layout, author and license, scene, pixel streams and all offsets.
import json, zlib, re
vrm=dst.parent.parent/'Chaos_Q2.vrm'
blob=bytearray(vrm.read_bytes())
magic,version,size,n,kind=struct.unpack_from('<4sIII4s',blob)
assert (magic,version,size,kind)==(b'glTF',2,len(blob),b'JSON') and blob[n+24:n+28]==b'BIN\0'
gltf=json.loads(blob[20:20+n]);start=n+28;cleaned=0
for image in gltf['images']:
 if image.get('mimeType')!='image/png':continue
 view=gltf['bufferViews'][image['bufferView']];pos=start+view.get('byteOffset',0);end=pos+view['byteLength']
 assert blob[pos:pos+8]==b'\x89PNG\r\n\x1a\n' and end<=len(blob)
 pos+=8
 while pos+12<=end:
  count,tag=struct.unpack_from('>I4s',blob,pos);crc=pos+8+count
  assert crc+4<=end
  if tag==b'tEXt' and re.match(rb'File\x00(?:[A-Za-z]:[\\/]|\\\\|/)',blob[pos+8:crc]):
   assert zlib.crc32(blob[pos+4:crc])==struct.unpack_from('>I',blob,crc)[0]
   blob[pos+13:crc]=b'Q2'[:count-5].ljust(count-5,b' ')
   struct.pack_into('>I',blob,crc,zlib.crc32(blob[pos+4:crc]));cleaned+=1
  pos=crc+4
  if tag==b'IEND':break
 assert pos==end and tag==b'IEND'
assert size==len(blob)
if cleaned:vrm.write_bytes(blob)
print('Q2 local source metadata cleaned:',cleaned)
