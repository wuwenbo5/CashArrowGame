"""Decode shipped assets and layout; original APKs are never modified."""
import json,pathlib,struct,subprocess,hashlib,shutil,re
P=pathlib.Path(__file__).resolve().parents[1]; S=P.parent/'base-analysis-20261130';O=json.loads((S/'evidence/unity/objects.json').read_text());F={x['file']:x for x in json.loads((S/'evidence/unity/files.json').read_text())};L={(x['file'].replace('.split0',''),x['path_id']):x for x in O};D=P/'Assets/Resources/Recovery';D.mkdir(parents=True,exist_ok=True)
def key(x):return x['file'].replace('.split0','')+'_'+str(x['path_id'])
def raw(x):
 p=S/'extracted/base/assets/bin/Data'/x['file']
 if not p.exists():p=p.parent/'Resources'/x['file']
 b=p.read_bytes()
 if p.name.endswith('.split0'):b+=p.with_name(p.name[:-1]+'1').read_bytes()
 return b[x['offset']:x['offset']+x['size']]
def ptr(b,p,x):
 f,i=struct.unpack_from('<iq',b,p)
 if i==0:return ''
 fn=x['file'] if f==0 else F[x['file']]['externals'][f-1]['path'].split('/')[-1]
 return fn.replace('.split0','')+'_'+str(i)
def string(b,p):
 n=struct.unpack_from('<i',b,p)[0];return b[p+4:p+4+n].decode('utf-8',errors='replace')
def meta(p):
 if not p.with_name(p.name+'.meta').exists():p.with_name(p.name+'.meta').write_text('fileFormatVersion: 2\nguid: '+hashlib.md5(str(p.relative_to(P)).encode()).hexdigest()+'\n')
textures=[];sprites=[];panels=[];fail=[]
tmp=P/'validation/decoded';tmp.mkdir(exist_ok=True)
for x in O:
 if x['class_id']!=28 or not x.get('width') or not x.get('height'):continue
 b=raw(x);n=struct.unpack_from('<i',b)[0];base=(n+7)//4*4;size=struct.unpack_from('<i',b,base+92)[0];data=b[base+96:base+96+size];w,h=x['width'],x['height'];fmt=x['texture_format'];dest=D/'Textures'/(key(x)+'.png');dest.parent.mkdir(exist_ok=True)
 try:
  if not dest.exists():
   if fmt==50:
    inp=tmp/(key(x)+'.astcdata');inp.write_bytes(data)
    proc=subprocess.run([str(P/'tools/decode_astc'),'/Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/Tools/astcenc-sse2.dylib',str(inp),str(w),str(h),'6'],capture_output=True,check=True);pixels=proc.stdout
   elif fmt==4:pixels=data[:w*h*4]
   elif fmt==13:
    pixels=bytes(c for (v,) in struct.iter_unpack('<H',data[:w*h*2]) for c in [(v>>12)*17,((v>>8)&15)*17,((v>>4)&15)*17,(v&15)*17])
   elif fmt==1:pixels=bytes(c for a in data[:w*h] for c in [255,255,255,a])
   else:raise ValueError('unsupported original texture format '+str(fmt))
   assert len(pixels)==w*h*4
   inp=tmp/(key(x)+'.rgba');inp.write_bytes(pixels)
   subprocess.run(['bash','/Users/wuwenbo/.codex/skills/apk-to-cocos-android/scripts/imagemagick.sh','-size',f'{w}x{h}','-depth','8','rgba:'+str(inp),'-flip',str(dest)],capture_output=True,check=True)
  textures.append(dict(id=key(x),name=x.get('name',''),path='Recovery/Textures/'+key(x),width=w,height=h,sourceFormat=fmt,sourceHash=x['sha256']))
 except Exception as e:fail.append(dict(id=key(x),error=str(e)))
for x in O:
 if x['class_id']==213:
  sprites.append(dict(id=key(x),name=x.get('name',''),texture=x['texture']['file'].replace('.split0','')+'_'+str(x['texture']['path_id']),rect=x['rect'],pivot=x['pivot'],border=x['border'],ppu=x['pixels_per_unit']))
for res in json.loads((S/'evidence/resources.json').read_text()):
 if not res['resource_path'].startswith('ui/prefabs/'):continue
 fn=res['target']['file'];obs=[x for x in O if x['file']==fn];gos=[x for x in obs if x['class_id']==1];trs={x['game_object_ptr']['path_id']:x for x in obs if x['class_id']==224};by={x['path_id']:x for x in obs};nodes=[]
 for go in gos:
  t=trs.get(go['path_id'])
  if not t:continue
  b=raw(go);n=struct.unpack_from('<i',b)[0];pos=4+n*12+4;ln=struct.unpack_from('<i',b,pos)[0];end=(pos+4+ln+3)//4*4;active=bool(b[end+2])
  parent=by[t['father']['path_id']]['game_object_ptr']['path_id'] if t['father']['path_id'] else 0
  node=dict(id=go['path_id'],name=go['name'],parent=parent,active=active,anchorMin=t['anchor_min'],anchorMax=t['anchor_max'],position=t['anchored_position'],size=t['size_delta'],pivot=t['pivot'],scale=t['local_scale'],rotation=t['local_rotation'],order=0,components=[])
  if parent:
   pt=trs[parent];node['order']=next((i for i,v in enumerate(pt['children']) if v['path_id']==t['path_id']),0)
  for ref in go['components']:
   c=by.get(ref['path_id']);typ=c.get('script_class') if c else None
   if not typ:continue
   cb=raw(c);z=c['payload_offset'];v=dict(type=typ)
   if typ in ['Image','Text']:
    v.update(color=list(struct.unpack_from('<4f',cb,z+12)),raycast=bool(cb[z+28]))
   if typ=='Image':v.update(sprite=ptr(cb,z+56,c),imageType=struct.unpack_from('<i',cb,z+68)[0],preserve=bool(cb[z+72]),fillAmount=struct.unpack_from('<f',cb,z+84)[0])
   elif typ=='Text':v.update(font=ptr(cb,z+56,c),fontSize=struct.unpack_from('<i',cb,z+68)[0],fontStyle=struct.unpack_from('<i',cb,z+72)[0],bestFit=bool(cb[z+76]),minSize=struct.unpack_from('<i',cb,z+80)[0],maxSize=struct.unpack_from('<i',cb,z+84)[0],alignment=struct.unpack_from('<i',cb,z+88)[0],rich=bool(cb[z+96]),hOverflow=struct.unpack_from('<i',cb,z+100)[0],vOverflow=struct.unpack_from('<i',cb,z+104)[0],lineSpacing=struct.unpack_from('<f',cb,z+108)[0],text=string(cb,z+112))
   elif typ in ['Outline','Shadow']:v.update(color=list(struct.unpack_from('<4f',cb,z)),distance=list(struct.unpack_from('<2f',cb,z+16)))
   elif typ in ['HorizontalLayoutGroup','VerticalLayoutGroup']:v.update(padding=list(struct.unpack_from('<4i',cb,z)),alignment=struct.unpack_from('<i',cb,z+16)[0],spacing=struct.unpack_from('<f',cb,z+20)[0])
   node['components'].append(v)
  nodes.append(node)
 panels.append(dict(name=res['resource_path'].split('/')[-1],source=fn,nodes=nodes))
font=next(x for x in O if x['class_id']==128 and x.get('name')=='lilita one rus regular');b=raw(font);sfnt=b.find(b'\x00\x01\x00\x00\x00\x10\x01\x00');assert sfnt>0;size=struct.unpack_from('<i',b,sfnt-4)[0];(D/'OriginalFont.ttf').write_bytes(b[sfnt:sfnt+size]);assert size==34616
for d in ['Levels','Data','Audio']:(D/d).mkdir(exist_ok=True)
for p in (S/'analysis/levels').glob('*.json'):shutil.copyfile(p,D/'Levels'/p.name)
for n in ['tables.json','constants.json']:shutil.copyfile(S/'evidence'/n,D/'Data'/n)
shutil.copyfile(S/'analysis/language.json',D/'Data/language.json')
(D/'original-ui.json').write_text(json.dumps(dict(textures=textures,sprites=sprites,panels=panels),ensure_ascii=False))
(P/'validation/import-assets.json').write_text(json.dumps(dict(textures=len(textures),sprites=len(sprites),panels=len(panels),failures=fail),indent=2))
for p in (P/'Assets').rglob('*'):
 if p.is_file() and p.suffix!='.meta':meta(p)
print('assets',len(textures),len(sprites),len(panels),'failures',fail)
