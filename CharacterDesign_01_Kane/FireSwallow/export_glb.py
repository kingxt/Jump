"""Export the Unity joint samples and the same sculpt as a portable, animated GLB."""
import numpy as np, json, struct, sys
from pathlib import Path
from PIL import Image
from sculpt import bones, geometry, W, C, bake_shading, face_uv

root = Path(sys.argv[1])
pos,normals,idx=geometry()
bake_shading(pos,normals)
doc=dict(asset={'version':'2.0','generator':'BlazeRush Fire Swallow'},scene=0,
         scenes=[dict(nodes=[0,len(bones)])],nodes=[],skins=[],meshes=[],
         accessors=[],bufferViews=[],animations=[],buffers=[])
data=bytearray()
def add(a,kind='VEC3',dt='<f4',limit=False):
    v=np.array(a,dtype=dt)
    assert np.all(np.isfinite(v))
    raw=v.tobytes()
    view=dict(buffer=0,byteOffset=len(data),byteLength=len(raw))
    data.extend(raw)
    data.extend(bytes(-len(data)%4))
    item=dict(bufferView=len(doc['bufferViews']),count=len(v),type=kind,
              componentType={'<f4':5126,'<u2':5123,'u1':5121}[dt])
    if limit:
        a=v.reshape(len(v),-1)
        item.update(min=a.min(axis=0).tolist(),max=a.max(axis=0).tolist())
    doc['bufferViews'].append(view);doc['accessors'].append(item)
    return len(doc['accessors'])-1
flip=np.array([1,1,-1])
normals/=np.maximum(np.linalg.norm(normals,axis=1)[:,None],1e-12)
normals[np.linalg.norm(normals,axis=1)<.9]=[0,1,0]
colors=np.asarray(C)[:,:3]/255
# glTF has no per-vertex mask for blending two materials. Keep the central
# features textured and sample the blend at the vertices of the transition.
uv=face_uv()
uv[:,1]=1-uv[:,1]
atlas=root/'KaneFace.png'
with Image.open(atlas) as image:
    rgb=np.asarray(image)[:,:,:3]/255
x,y=(uv[:,:2]*[rgb.shape[1],rgb.shape[0]]-.5).T
x=np.clip(x,0,rgb.shape[1]-1.001)
y=np.clip(y,0,rgb.shape[0]-1.001)
i,j=x.astype(int),y.astype(int)
dx,dy=(x-i)[:,None],(y-j)[:,None]
paint=((1-dx)*rgb[j,i]+dx*rgb[j,i+1])*(1-dy)+((1-dx)*rgb[j+1,i]+dx*rgb[j+1,i+1])*dy
colors+=(paint-colors)*uv[:,2:]
linear=np.where(colors>.04045,((colors+.055)/1.055)**2.4,colors/12.92)
attrs=dict(POSITION=add(pos*flip,limit=True),NORMAL=add(normals*flip),
           COLOR_0=add(linear),JOINTS_0=add([[a if w<1 else 0,b if a!=b and w>0 else 0,0,0] for a,b,w in W],'VEC4','u1'),
           WEIGHTS_0=add([[1-w,w,0,0] for a,b,w in W],'VEC4'))
facial=np.all(uv[idx,2]>.99,axis=1)
face_attrs={k:v for k,v in attrs.items() if k!='COLOR_0'}
face_attrs['TEXCOORD_0']=add(uv[:,:2],'VEC2')
primitives=[]
for material,(attributes,mask) in enumerate(((attrs,~facial),(face_attrs,facial))):
    indices=add(idx[mask][:,[0,2,1]].reshape(-1),'SCALAR','<u2')
    primitives.append(dict(attributes=attributes,indices=indices,material=material))
    for attr in attributes.values():
        doc['bufferViews'][doc['accessors'][attr]['bufferView']]['target']=34962
    doc['bufferViews'][doc['accessors'][indices]['bufferView']]['target']=34963
doc['meshes'].append(dict(name='FireSwallow',primitives=primitives))
png=atlas.read_bytes()
doc['images']=[dict(bufferView=len(doc['bufferViews']),mimeType='image/png')]
doc['bufferViews'].append(dict(buffer=0,byteOffset=len(data),byteLength=len(png)))
data.extend(png)
data.extend(bytes(-len(data)%4))
doc['textures']=[dict(source=0)]
doc['materials']=[
    dict(name='Kane',pbrMetallicRoughness=dict(metallicFactor=.03,roughnessFactor=.65)),
    dict(name='KaneFace',pbrMetallicRoughness=dict(baseColorTexture=dict(index=0),metallicFactor=0,roughnessFactor=.65))]
bind=[]
for i,(name,parent,xyz) in enumerate(bones):
    p=np.array(xyz)*flip*.006
    local=p if parent<0 else p-np.array(bones[parent][2])*flip*.006
    node=dict(name=name,translation=local.tolist())
    if parent>=0:doc['nodes'][parent].setdefault('children',[]).append(i)
    doc['nodes'].append(node)
    m=np.eye(4);m[:3,3]=-p;bind.append(m.T)
doc['nodes'].append(dict(name='Kane',mesh=0,skin=0))
doc['skins'].append(dict(skeleton=0,joints=list(range(len(bones))),inverseBindMatrices=add(bind,'MAT4')))
with open(root/'motion.bin','rb') as src:
    for clip in ('Showcase','Ascend','Fall','Backflip','SpinKick','WallLeft','WallRight','JetWings'):
        n=struct.unpack('<i',src.read(4))[0]
        motion=np.fromfile(src,'<f4',n*len(bones)*10).reshape(n,len(bones),10)
        motion[:,:,2]*=-1
        motion[:,:,3:5]*=-1
        anim=dict(name=clip,samplers=[],channels=[])
        clock=add(np.arange(n)/60,'SCALAR',limit=True)
        for b in range(len(bones)):
            q=motion[:,b,3:7]
            q/=np.linalg.norm(q,axis=1)[:,None]
            for k in range(1,n):
                if np.dot(q[k],q[k-1])<0:q[k]*=-1
            for field,d in [('rotation',q),('translation',motion[:,b,:3]),('scale',motion[:,b,7:])]:
                if clip=='Showcase':doc['nodes'][b][field]=d[0].tolist()
                if field=='translation' and b!=0:continue
                if field=='scale' and not bones[b][0].startswith(('Core','Wing')):continue
                samples=add(d,'VEC4' if field=='rotation' else 'VEC3')
                anim['channels'].append(dict(sampler=len(anim['samplers']),target=dict(node=b,path=field)))
                anim['samplers'].append(dict(input=clock,output=samples,interpolation='LINEAR'))
        doc['animations'].append(anim)
    assert not src.read()
doc['buffers']=[dict(byteLength=len(data))]
header=json.dumps(doc,separators=(',',':')).encode()
header+=b' '*(-len(header)%4)
with open(sys.argv[2],'wb') as out:
    out.write(struct.pack('<4sIII4s',b'glTF',2,28+len(header)+len(data),len(header),b'JSON'))
    out.write(header)
    out.write(struct.pack('<I4s',len(data),b'BIN\0'))
    out.write(data)
print('GLB',len(pos),'vertices,',len(bones),'bones,',len(doc['animations']),'actions')
