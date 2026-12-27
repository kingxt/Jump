"""Export the Unity joint samples and the same sculpt as a portable, animated GLB."""
import numpy as np, json, struct, sys
from pathlib import Path
from sculpt import bones, geometry, W, C, bake_shading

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
linear=np.where(colors>.04045,((colors+.055)/1.055)**2.4,colors/12.92)
attrs=dict(POSITION=add(pos*flip,limit=True),NORMAL=add(normals*flip),
           COLOR_0=add(linear),JOINTS_0=add([[a if w<1 else 0,b if a!=b and w>0 else 0,0,0] for a,b,w in W],'VEC4','u1'),
           WEIGHTS_0=add([[1-w,w,0,0] for a,b,w in W],'VEC4'))
primitive=dict(attributes=attrs,indices=add(idx[:,[0,2,1]].reshape(-1),'SCALAR','<u2'),material=0)
for attr in attrs.values():
    doc['bufferViews'][doc['accessors'][attr]['bufferView']]['target']=34962
doc['bufferViews'][doc['accessors'][primitive['indices']]['bufferView']]['target']=34963
doc['meshes'].append(dict(name='FireSwallow',primitives=[primitive]))
doc['materials']=[dict(name='Kane',pbrMetallicRoughness=dict(metallicFactor=.03,roughnessFactor=.65))]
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
