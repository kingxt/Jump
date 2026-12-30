"""Cloud Hopper mesh source. Units cm, Y up, -Z forward, origin at pelvis.
Run with Python 3 and numpy, passing a temporary output directory."""
import math, numpy as np, struct, sys
from pathlib import Path
V,F,C,W=[],[],[],[]
bones=[]
def bone(name,parent,x,y,z):
    global B
    B=len(bones)
    bones.append((name,parent,(x,y,z)))
    return B
def unit(v):
    return v/max(1e-8,np.linalg.norm(v))
def color(c):
    if isinstance(c,str): return tuple(bytes.fromhex(c))+(0,)
    return c
def emit(p,c,b):
    V.append(p); C.append(color(c)); W.append(b if isinstance(b,tuple) else (b,b,0))
def loft(rings,c,n=16,b=None):
    start=len(V)
    for j,(center,u,v) in enumerate(rings):
        idx=len(V)
        for i in range(n):
            a=math.tau*i/n
            p=center+u*np.cos(a)+v*np.sin(a)
            emit(p,c(p,j,i) if callable(c) else c,b(p,j) if callable(b) else B if b is None else b)
        if j:
            for i in range(n):
                a=idx+i; d=idx+(i+1)%n
                F.extend([(a-n,a,d),(a-n,d,d-n)])
    end=len(V)-n
    for i in range(1,n-1):
        F.extend([(start,start+i,start+i+1),(end,end+i+1,end+i)])
def body(c,rows,n=18,b=None):
    # y, x radius, depth radius, centre Z, centre X
    rings=[]
    for row in rows:
        y,w,d,z,x=(*row,0,0)[:5]
        rings.append((np.array([x,y,z]),np.array([w,0,0]),np.array([0,0,d])))
    loft(rings,c,n,b)
def ball(c,x,y,z,w,h,d,n=12,m=8,b=None):
    body(c,[(y+h*math.sin(a),w*math.cos(a),d*math.cos(a),z,x) for a in np.linspace(-1.53,1.53,m+1)],n,b)
def tube(c,rows,n=9,b=None,axis=(0,0,1)):
    # Follow a curved centreline, variable elliptical sections.
    p=np.array([r[:3] for r in rows],float)
    rings=[]
    for i,r in enumerate(rows):
        t=unit(p[min(len(p)-1,i+1)]-p[max(0,i-1)])
        u=unit(np.cross(t,axis))
        v=unit(np.cross(u,t))
        rings.append((p[i],u*r[3],v*(r[4] if len(r)>4 else r[3])))
    loft(rings,c,n,b)
def line(c,pts,r,n=7,b=None,axis=(0,0,1)):
    tube(c,[(*p,r) for p in pts],n,b,axis)
def lock(c,pts,width,depth,b=None,n=12,steps=10):
    rings=[]
    for t in np.linspace(0,1,steps):
        u=1-t
        p=np.array([u**3,3*u*u*t,3*u*t*t,t**3])@np.array(pts)
        w=(0.68+0.52*math.sin(t*4.55))*(1-t**4)**.52+.009
        rings.append((*p,w*width,w*depth))
    tube(c,rings,n,b)
def shade(c,k):
    return tuple(min(255,int(x*k)) for x in color(c)[:3])+(color(c)[3],)

fur='a499b9'
pale='fff1e3'
tuft='fff4ff'
blue='2147cc'
ink='282359'
gold='ffb512'
rim='ffda5a'
brass='bc6312'
pink='ff977d'
mint=(31,255,215,208)
def blend(a,b,t):
    return tuple(round(i+(j-i)*max(0,min(t,1))) for i,j in zip(color(a),color(b)))
def fade(t): return max(0,min(1,t))
def disc(c,x,y,z,w,h,d,n=24,b=None):
    # Axis normal to the dial or the muzzle.
    loft([(np.array([x,y,z+t*d]),np.array([w*r,0,0]),np.array([0,h*r,0]))
          for t,r in [(1,.85),(.65,1),(-.65,1),(-1,.85)]],c,n,b)

hips=bone('Hips',-1,0,0,0)
chest=bone('Chest',hips,0,1,0)
head=bone('Head',chest,0,23,0)
# The front turnaround measures 4 pixels per mesh unit. Give the nose,
# muzzle and eye sockets real depth so the expression holds in profile.
profile=np.array([(20,1,-5,2),(21,8,-4,8),(23,15,-3,13),(26,22,-2,17),
    (30,27,-1,20),(35,30,0,22),(39,30,0,23),(43,27,0,23),(49,24,0,22),
    (56,22,0,20),(62,19,0,17),(67,15,0,13),(71,8,0,8),(72,1,0,1)])
def bulge(x,y):
    def dome(u,v,w,h):return math.exp(-((abs(x)-u)/w)**2-((y-v)/h)**2)
    return (4*dome(16,35,11,8)+5*dome(4,41,7,4)+3*dome(0,43,3,2)
            +2*dome(10,49,6,5)-2*dome(0,34,5,5))
face_begin=len(V)
angles=np.linspace(0,math.tau,96,endpoint=False)
for j,y in enumerate(np.linspace(20,72,65)):
    w,z0,d=[np.interp(y,profile[:,0],col) for col in profile.T[1:]]
    for i,a in enumerate(angles):
        x=w*math.sin(a)
        z=z0-d*math.cos(a)-bulge(x,y)*max(0,math.cos(a))
        emit((x,y,z),blend('fff1ef',fur,max((y-37)/8,(z+13)/11)),head)
        if j:
            k=len(V)-1; q=k+1 if i<95 else k-95
            F.extend([(k-96,k,q),(k-96,q,q-96)])
face_end=len(V)
for i in range(1,95):
    k=face_begin; q=face_end-96
    F.extend([(k,k+i,k+i+1),(q,q+i+1,q+i)])
def face_uv():
    uv=np.zeros((len(V),3))
    for k in range(face_begin,face_end):
        x,y,z=V[k]
        sx,sy=861.5+4*x,522-4*y
        mask=fade((-z-4)/8)*fade((y-20)/3)*fade((66-y)/4)*fade((y-abs(x)*1.43-1)/5 if y>43 else 1)
        uv[k]=((sx-734)/256,1-(sy-162)/288,mask)
    for k in range(curl_begin,curl_end):
        x,y,z=V[k]
        u=(k-curl_begin)%48
        uv[k]=((127.5+4*x)/256,1-(360-4*y)/288,fade((-math.sin(math.tau*u/48)-.33)*2.5)*fade((85-y)/4)*fade((y-63)/2))
    return uv
for s in (-1,1):
    for j in range(3):
        lock('fff6f9',[(s*12,41,-24),(s*21,41-j,-25),(s*31,43-j*2,-24),(s*(43-j),41-4*j,-22)],.144,.13,n=5)
    for j in range(3):
        lock('e4d6e5',[(s*23,40-j*2,-7),(s*27,40-j*2,-8),(s*30,39-j*3,-7),(s*(31.4-j),36-j*3,-6)],1.42,1.1,n=7)
# Swept double curl, with narrower locks following the crest.
curl_begin=len(V)
body('d9c8df',[(63,1,2,-15,-1),(64,5,5,-16,-1),(65,8,7,-16,-.5),
    (67,10.5,8,-15,-.5),(69,11.5,8,-14,0),(71,11.4,8,-13,.3),
    (73,10.6,7,-12,.5),(75,9,7,-11,1),(77,7,6,-10,1),
    (79,5,5,-9,0),(81,3.8,4,-8,-1),(83,2.6,3,-7,-1),
    (85,2.2,2,-6,.3),(86,1,1.5,-6,1.4),(86.5,.2,.2,-6,2)],48)
curl_end=len(V)
lock('bbabc8',[(-9,67,-8),(-13,72,-7),(1,79,-6),(-9,81,-5)],2.3,2.5)
lock('dcc9de',[(-1,64,-19),(-6,65,-21),(-10,66,-19),(-11,69,-18)],1.2,.8)
lock('dfcde6',[(1,80,-6),(0,84,-7),(2,88,-5),(4,85,-5)],1.45,1.6)
for s,side in [(-1,'R'),(1,'L')]:
    bone('Ear'+side,head,s*19,55,1)
    # A raised silver rim surrounds a recessed pink bowl.
    rows=[(10,.05,'867ba0'),(9,.48,fur),(7,.75,fur),(3,.94,fur),(0,1,fur),
          (-3,.99,'c2b5cc'),(-6,.92,'f6e7f9'),(-6.6,.87,'cfb4cc'),
          (-6.3,.84,'b85770'),(-5,.81,'ee91a5'),(-3,.74,'ffa8b1'),
          (-1,.62,'ffabb7'),(0,.5,'fc99ac'),(1,.25,'e98094'),(1,.05,'e27389')]
    loft([(np.array([s*29.3,70,z]),np.array([18.6*r,-4*s*r,-2*s*r]),np.array([5*s*r,23*r,0]))
        for z,r,c in rows],
        lambda p,j,i:blend(blend(rows[j][2],'74576b',fade((p[1]-73)/29) if j>=8 else 0),
            '897c9e',fade((25-abs(p[0]))/6)*fade((p[1]-53)/6)),48)
# Soft belly continues under the cropped jacket. Interpolate skin weights
# across the waist so the bib remains attached during a deep crouch.
def waist(p,j):return (hips,chest,fade((p[1]+18)/24))
def belly(p,j,i):
    x,y,z=p
    return blend(fur,'fff2ea',fade((-z-7)/8)*fade((19-abs(x)+y*.06)/5))
body(belly,[(-49,4,5,-5),(-47,11,10,-4),(-42,18,15,-3),(-36,23,19,-2),
    (-30,26,21,-1),(-25,27,22),(-16,26,21),(-4,22,18),(9,20,16),(17,16,14),(23,12,11),(27,6,6)],48,waist)
def jacket(y,w,d,r):
    a=math.asin(r/w)
    return [(w*math.sin(t),y,-d*math.cos(t)) for t in np.linspace(a,math.tau-a,49)]
# Open-front padded channels and piping.
channels=[(-19,28,24,16),(-9,26,22,11),(1,23,19,8),(11,23,18,8),(19,17,15,9)]
for (y,w,d,r),(y2,w2,d2,r2) in zip(channels,channels[1:]):
    start=len(V)
    for j,t in enumerate([0,.08,.24,.5,.8,.94,1]):
        u=1-t; pad=2.15*math.sin(math.pi*t)**.53
        for i,p in enumerate(jacket(y*u+y2*t,w*u+w2*t+pad,d*u+d2*t+pad,r*u+r2*t)):
            emit(p,blend('de8300','ffc107',pad*.78),waist(p,j))
            if i and j:
                k=len(V)-1
                F.extend([(k-50,k-1,k),(k-50,k,k-49)])
for i in [0,-1]:
    edge=[]
    for (y,w,d,r),(yy,ww,dd,rr) in zip(channels,channels[1:]):
        for t in [0,.15,.5,.85]:
            pad=2.15*math.sin(math.pi*t)**.53
            edge.append(jacket(y+(yy-y)*t,w+(ww-w)*t+pad,d+(dd-d)*t+pad,r+(rr-r)*t)[i])
    line(ink,edge,1.55,10,waist)
line(ink,jacket(*channels[0]),1.38,9,waist,(0,1,0))

B=chest
for y,z,r in [(18,0,3.4),(22,0,3.4)]:
    line(blue,[(20*math.sin(t),y-3*math.cos(t)-2*max(0,math.cos(t*2))+1,z-18*math.cos(t))
        for t in np.linspace(0,math.tau,40)],r,12,axis=(0,1,0))
ball(blue,-21,18,0,4,5,4)
for j in [1,-1]:
    lock(blue,[(-22,18,0),(-30,19,2),(-35,18+j*9,8),(-43,17+j*5,12)],3.4,3.2)
ball(gold,0,11,-23,4.6,4.65,4.6,18,12)
line(brass,[(4.6*math.cos(t),11,-23+4.6*math.sin(t)) for t in np.linspace(0,math.tau,23)],.32,6,axis=(0,1,0))
ball('4a1809',0,9,-27,1,1.1,.5)
line('592407',[(0,9,-27.4),(0,7,-25)],.33)
ball(gold,0,15,-22,1.2,2,1.2)
bone('Core',chest,0,5,21)
for z,r,d,c in [(20,13,2,brass),(22,12,2,gold),(24,10,1,ink),(25,9.6,.65,'4aa9e7')]:
    disc(c,0,5,z,r,r,d,36)
for a in np.linspace(0,math.tau,8,endpoint=False):
    ball(brass,10.9*math.cos(a),5+10.9*math.sin(a),24,.8,.8,.6,7,4)
for x,y,r in [(-3.8,4,2),(0,5,3),(4,4,2)]:
    ball(pale,x,y,25.8,r,r,.6)
bone('Needle',chest,0,5,28)
tube('f32c13',[(0,-1,27,.33),(0,5,27,1),(0,13,27,.1)])
ball(rim,0,5,28,1,1,1)
# The curl follows a second pivot beyond the thick base.
tail=bone('Tail',hips,0,-29,16)
tip=bone('TailTip',tail,0,-32,48)
def cloud_tail():
    # Outer YZ, inner YZ, lateral radius. Guide the two edges separately:
    # a circular tube folds back on itself on the inside of this tight curl.
    profile=np.array([
        (-36,12, -22,16, 7), (-40,19, -22,25, 9), (-46,27, -23,33,12),
        (-52,38, -22,40,15), (-52,54, -20,45,17), (-46,70, -17,48,19),
        (-33,81, -14,50,19), (-16,85, -11,51,18), ( -1,80, -9,51,17),
        (  9,71,  -7,50,15), ( 14,60,  -5,48,13), ( 15,49, -4,45,11),
        ( 10,40,  -4,42, 8), (  3,34,  -5,39, 6), ( -6,33, -7,38, 3),
        (-10,37,-9.9,37.2,.1)])
    # Uniform cubic B-spline, with extrapolated ends to keep the root and tip.
    controls=np.vstack((2*profile[0]-profile[1],profile,2*profile[-1]-profile[-2]))
    steps=3
    rings=[]
    for j in range((len(profile)-1)*steps+1):
        k=min(j//steps,len(profile)-2)
        t=j/steps-k
        basis=np.array([(1-t)**3,4-6*t*t+3*t**3,1+3*t+3*t*t-3*t**3,t**3])/6
        y,z,iy,iz,r=basis@controls[k:k+4]
        rings.append((np.array([0,(iy+y)/2,(iz+z)/2]),
                      np.array([0,(iy-y)/2,(iz-z)/2]),np.array([r,0,0])))
    def weights(p,j):
        w=fade((j/steps-1.5)/6)
        return (tail,tip,w*w*(3-2*w))
    loft(rings,lambda p,j,i:blend('ac9eb7','594b6a',(j/steps-6)/6),tail_sides,weights)
tail_sides=40
tail_begin=len(V)
cloud_tail()
tail_end=len(V)
for s,side in [(-1,'R'),(1,'L')]:
    # Little cloud fins extend from the gauge during a rush.
    bone('Wing'+side,chest,s*10,6,19)
    for j in range(3):
        lock(mint if j==0 else 'b6efff',[(s*10,6,20),(s*36,11-j*9,22),
            (s*68,18-j*14,23),(s*(94-j*14),55-j*25,25)],6.2,2.5)
    for x,y,r in [(28,8,9),(41,14,12),(55,14,8)]:
        ball('fff9ff',s*x,y,16,r,r,r*.5)
    arm=bone('UpperArm'+side,chest,s*21,10,0)
    fore=bone('Forearm'+side,arm,s*32,-3,-1)
    tube(fur,[(s*x,y,z,w) for x,y,z,w in [(19,14,0,4),(22,10,0,6),(27,3,-1,6.5),(31,-2,-1,6),
        (35,-6,-2,5.8),(38,-11,-3,4.8),(40,-14,-4,3.7),(40,-16,-4,3)]],14,lambda p,j:(arm,fore,fade((j-2)/2)))
    bone('Hand'+side,fore,s*40,-14,-4)
    ball(pink,s*40,-17,-5,4,4.4,3.7)
    for j in (-1,0,1):
        ball(pink,s*(41+j*2.24),-20.5+abs(j),-6,1.6,2.75,1.9,9,6)
    ball(pink,s*36.6,-17,-7,1.8,2.6,1.9)
    thigh=bone('Thigh'+side,hips,s*14,-23,0)
    shin=bone('Shin'+side,thigh,s*18,-48,0)
    body(fur,[(y,w,d,0,s*x) for x,y,w,d in [(22,-72,5,6),(22,-61,7,8),(21,-54,8,10),(20,-49,11,13),
        (19,-43,14,15),(18,-36,16,16),(16,-29,16,16),(15,-23,14,14),(14,-18,9,10),(14,-15,4,4)]],20,lambda p,j:(shin,thigh,fade((p[1]+54)/12)))
    x=22*s
    foot=bone('Foot'+side,shin,x,-73,0)
    def shoe(c,rows):
        body(c,[(*r,x) for r in rows],24)
    shoe('00767a',[(-85,14,20,-7),(-82,15,21,-7)])
    shoe(mint,[(-84.9,14.1,20.1,-7),(-84,15.7,21.3,-7),(-81.5,15.6,21,-7)])
    shoe(pale,[(-82,15.4,21,-7),(-81,16.4,22,-7),(-78,16.3,22,-7),(-77,15.1,21,-7)])
    shoe(gold,[(-78,15,20.6,-7),(-74,15,20,-7),(-70,14.6,18,-6),(-67,13.4,15,-3),(-65,12,13,-1),(-58,11,10,1)])
    ball('fff1d3',x,-75,-16,13.3,7,12,18)
    ball('ffe5ba',x,-64,-9,9.8,11,6,16)
    shoe('ffbd08',[(-67,12,12,0),(-65,13,13,0),(-60,13,12,0),(-58,12,11,0),(-57,10,9,0)])
    for c,y in [(ink,-68.8),(blue,-67)]:
        tube(c,[(x+s*a,y-.21*a*a/10,z,4,2) for a,z in [(-12,-6),(-10,-13),(-6,-16),(0,-17),(6,-16),(10,-13),(12,-6)]],10)
    ball(mint,x,-85,-6,7,.4,6)
    for j in (-1.5,-.5,.5,1.5):ball(mint,x+j*5.2,-85,-18+abs(j)*2,2.1,.4,3,9,5)
    ball(mint,x,-85,7,6,.4,2.5)
    bone('Puff'+side,foot,x,-84,16)
    for dx,y,z,r in [(0,-87,19,5),(3,-88,25,4),(-2,-91,33,2.8)]:
        ball('d6fff9',x+dx,y,z,r,r,r,9,6)

def geometry():
    pos=np.array(V,dtype=float)*.006
    idx=np.array(F)
    a,b,c=pos[idx].transpose(1,0,2)
    normal=np.cross(b-a,c-a)
    normal/=np.maximum(np.linalg.norm(normal,axis=1)[:,None],1e-12)
    normals=np.zeros_like(pos)
    for i in range(3):np.add.at(normals,idx[:,i],normal)
    normals/=np.maximum(np.linalg.norm(normals,axis=1)[:,None],1e-10)
    return pos,normals,idx
def bake_shading(pos,normals):
    # Approximate local ambient occlusion from cosine-weighted directional depth maps.
    centers=pos*100
    allowed=np.array([not bones[w[0]][0].startswith(('Wing','Scarf')) for w in W])
    shaded=np.zeros(len(pos))
    total=shaded.copy()
    for i in range(68):
        a=i*2.399963
        h=(i+.5)/34-1
        d=np.array([math.cos(a)*math.sqrt(1-h*h),h,math.sin(a)*math.sqrt(1-h*h)])
        u=unit(np.cross(d,[0,1,0]))
        v=np.cross(u,d)
        x,y,z=(centers@np.array([u,v,d]).T).T
        ix=x.round().astype(int)+128; iy=y.round().astype(int)+128
        depth=np.full((256,256),-999.)
        np.maximum.at(depth,(ix[allowed],iy[allowed]),z[allowed])
        far=depth[ix,iy]-z
        cosine=np.maximum(0,normals@d)
        shaded+=cosine*(far>.67)*np.exp(-np.maximum(far,0)*.108)
        total+=cosine
    ao=1-.62*shaded/np.maximum(total,.01)
    def smooth_rings(grid):
        # Wrap around each ring, never across the ends of the surface.
        for _ in range(3):
            rows=np.pad(grid,((1,1),(0,0)),mode='edge')
            grid[:]=(2*grid+rows[2:]+rows[:-2]+np.roll(grid,1,1)+np.roll(grid,-1,1))/6
    face=ao[face_begin:face_end].reshape(-1,len(angles))
    smooth_rings(face)
    smooth_rings(ao[tail_begin:tail_end].reshape(-1,tail_sides))
    face[:]=.44+.56*face
    for i in range(len(pos)):
        if allowed[i] and not C[i][3]:C[i]=shade(C[i],ao[i])

if __name__=='__main__':
    vs,normals,idx=geometry()
    bake_shading(vs,normals)
    print(len(bones),'bones',len(V),'vertices',len(F),'triangles')
    assert np.isfinite(vs).all() and np.isfinite(normals).all()
    with (Path(sys.argv[1])/'dong.bin').open('wb') as out:
        def pack(fmt,*args):out.write(struct.pack('<'+fmt,*args))
        pack('iii',len(bones),len(V),len(F)*3)
        for name,parent,xyz in bones:
            pack('B',len(name));out.write(name.encode());pack('i3f',parent,*(np.array(xyz)*.006))
        for v,n,c,w in zip(vs,normals,C,W):
            pack('6f4B2Bf',*v,*n,*c,*w)
        out.write(face_uv().astype("<f4").tobytes())
        out.write(idx.astype('<i4').tobytes())
