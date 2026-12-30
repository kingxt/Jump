"""Goldfish Lantern mesh source, sharing the Echo Bat anatomical base. Units cm, Y up, -Z forward, origin at pelvis.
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
def shade(c,k):
    return tuple(min(255,int(x*k)) for x in color(c)[:3])+(color(c)[3],)
# Vertex alpha carries emission. Share Kane's bind pose and joint names.
coat='fff0dc'; cream='fff6e9'; navy='092335'; pants='104556'; soft='185667'
belt='101726'; dark='111525'; red='ec3924'; coral='ff6251'; wine='901c1f'
gold='ffc454'; skin='f3a887'; light='ffbe99'; cyan=(23,255,234,205)
hips=bone('Hips',-1,0,0,0)
spine=bone('Chest',hips,0,14,0)
head=bone('Head',spine,0,57,0)
# The facial surface is continuous from brow to chin. Sample the same profile
# for the eyes and lips so their edges follow the cheek even in profile.
section=np.array([
    # y, half width, centre z, depth
    # A small, rounded chin tip and two sloping jaw planes below the cheekbones.
    (57.50,.48,-6.93,.76),(57.61,1.23,-6.58,1.75),(57.94,2.06,-6.01,2.84),
    (58.53,2.90,-5.07,4.08),(59.4,4.11,-3.84,5.42),(60.31,5.21,-2.9,6.41),
    (61.1,6.12,-2.31,7.33),(61.89,6.79,-1.92,7.92),(63.16,7.45,-1.47,8.45),
    (64.28,7.89,-1.19,8.80),(65.89,8.37,-.97,9.04),(67.15,9.04,-.73,9.35),
    (68.4,9.54,-.52,9.56),(70,9.92,-.24,10.11),
    (73,10,-.1,10.49),(76,10,0,10.4),(79,9.38,0,9.75),(82,6,0,6.55),(83,2,0,2)])
def profile(y):
    return [np.interp(y,section[:,0],col) for col in section.T[1:]]
def fade(x,y,rx,ry):
    return math.exp(-((x/rx)**2+(y/ry)**2))
def sculpt(x,y):
    x=abs(x)
    return ( .46*fade(x-4.2,y-68.3,3.2,1.54)        # orbit
            -.76*fade(x-4.38,y-68.12,2.25,1.42)     # cornea and lids
            -.19*fade(x-4.3,y-69.24,2.39,.34)
            -.23*fade(x-5.35,y-65.9,2.07,1.57)     # cheek
            -.21*fade(x-4.4,y-70.9,3.3,.94)
            -.86*fade(x,y-66.37,1.06,2.48)         # bridge
            -1.17*fade(x,y-64.63,1.18,.84)         # tip
            -.88*fade(x-1.21,y-64.26,.67,.59)
            -.26*fade(x,y-64.03,.37,.46)
            -.19*fade(x,y-62.11,2.65,1.23)
            -.39*fade(x,y-61.32,2.11,.53)           # lower lip
            -.32*fade(x-.61,y-62.09,1.86,.38)
            +.19*fade(x-3.44,y-62.18,.57,.53))
def surface(x,y):
    w,z,d=profile(y)
    return z-d*math.sqrt(max(0,1-(x/w)**2))+sculpt(x,y)
def blend(a,b,f):
    return tuple(round(u+(v-u)*f) for u,v in zip(color(a),color(b)))
def makeup(x,y):
    x=abs(x)
    c=blend('ffd1bb','ef857b',.52*fade(x-6.12,y-65.16,2.26,1.53))
    # Soft occlusion from the bob at the jaw and below the ear cups.
    c=blend(c,'984448',.56*fade(x-7.61,y-63.14,2.3,4.82))
    c=blend(c,'a25248',.29*fade(x-4.54,y-59.46,2.14,1.24))
    c=blend(c,'893d49',.82*fade(x-4.6,y-69,3.5,1.49))
    c=blend(c,'a74841',.76*fade(x,y-63.96,1.89,.43))
    c=blend(c,'e98573',.56*fade(x,y-64.79,1.48,.81))
    c=blend(c,'a95451',.49*fade(x-3.35,y-62.21,.57,.62))
    c=blend(c,'a44643',.66*fade(x,y-60.65,2.29,.68))
    return blend(c,'af574b',.5*fade(x,y-57.36,4.2,.93))

# Put the finest rings across the nose and inner corners of the eyes.
face_begin=len(V)
angles=np.r_[np.linspace(-1.57,-.37,15,endpoint=False),np.linspace(-.37,.37,22,endpoint=False),
             np.linspace(.37,1.57,15,endpoint=False),np.linspace(1.57,math.tau-1.57,12,endpoint=False)]
n=len(angles)
for y in np.unique(np.round(np.r_[section[:,0],np.arange(58,63,.5),np.arange(63,65.6,.20),np.arange(65.6,72,.49)],3)):
    w,z,d=profile(y)
    for a in angles:
        k=len(V)
        x=w*math.sin(a)
        front=math.cos(a)>0
        emit((x,y,z-d*math.cos(a)+(sculpt(x,y) if front else 0)),makeup(x,y) if front else light,head)
        if k>=face_begin+n:
            j=k-1 if (k-face_begin)%n else k+n-1
            F.extend([(j-n,j,k),(j-n,k,k-n)])

# Close the underside of the jaw for the upward tilt in the jump pose.
for i in range(1,n-1):
    F.append((face_begin,face_begin+i,face_begin+i+1))

face_end=len(V)


# Map both eyes, freckles and lip contours onto the shaped face in bind space.
def face_uv(pos):
    uv=np.zeros((len(pos),3),dtype=np.float32)
    for k in range(face_begin,face_end):
        x,y,z=V[k]
        width,center,_=profile(y)
        if z>=center: continue
        h=pos[k,1]/.006
        sx=887.55+x*4.51
        sy=153.46+(68.06-h)*4.36
        w=min(1,(width-abs(x))*1.45,(8.35-abs(x))*1.4,(h-56.3)*1.65,(77-h)*1.5)
        if h>70: w=min(w,(8.2-abs(x)-.84*(h-70))*1.5)
        uv[k]=((sx-824)/128,1-(sy-92)/128,max(0,w))
    return uv

# Sculpt each hair section along a smooth guide. Height, width and depth
# vary independently at each knot so the tips can lift away from the bob.
def strand(points,base,glint,subdiv=4,n=16):
    guide=np.array([points[0],*points,points[-1]],float)
    rings=[]
    for k in range(len(points)-1):
        a,b,c,d=guide[k:k+4]
        for i in range(subdiv+int(k==len(points)-2)):
            t=i/subdiv
            p=b+.5*t*((c-a)+t*(2*a-5*b+4*c-d+t*(-a+3*b-3*c+d)))
            rings.append(p)
    def streak(p,j,i):
        u=j/(len(rings)-1)
        across=math.cos(math.tau*i/n)
        sheen=math.exp(-((u-.40+.17*across)/.21)**2)
        ridge=math.exp(-((across-.35)/.28)**2)
        f=.03+.43*sheen+.25*ridge+.27*sheen*ridge+.15*u**3+.15*math.cos(across*14+u*3)
        return blend(base,glint,max(0,min(1,f)))
    tube(streak,rings,n)
ink='080f20'; midnight='111f35'; sheen='536889'
# Swept up nape, parted fringe, curled side locks and a knotted high bun.
body(ink,[(58,2,2,6),(60,6,4,6),(65,10,7,4.5),(71,11.6,9.3,2.6),
          (76,11,10.8,.6),(80,10.6,10.5),(83,7.2,7),(84,4,4)],32)
def lock(points,tone=sheen):
    strand(points,ink,tone,4,14)
for s in (-1,1):
    ball(skin,9.6*s,65.2,0,1.7,3.35,1.78)
    ball('bb5b49',10*s,65,-1.05,1.2,2.31,.92)
    def mirror(rows):return [(x*s,y,z,w,d) for x,y,z,w,d in rows]
    for i in range(3):
        lock(mirror([(4,60,6,1,1),(7+i*1.5,66,6-i*2,2.5,3),(8+i*1.55,73,5-i*2.5,2.45,4),
                     (6+i*1.6,80,3-i*2,3,3),(2,85,2,1,1)]))
    lock(mirror([(7,75,-5,1,1),(9,70,-5.7,1.5,2.2),(9.3,64,-5.4,1.1,1.6),
                 (10.9,59,-5.7,1.3,1.6),(10,56,-6.4,1,1.3),(7.4,54,-7,.13,.13)]))
    lock(mirror([(8,71,-5,1,1),(8.75,66,-6,.9,1.6),(8.2,62,-6.1,.63,1.15),(7.4,59,-6,.05,.1)]))
    lock(mirror([(0,83,-5,2,3),(6,80,-6,3.5,3.6),(10,76,-5,3,3),(12,71,-4,2,2.3),(11.5,67,-4,.16,.16)]))
    for i in range(3):
        lock(mirror([(1,60,7,1,2),(2+i*2.5,66,10.5-i*1.4,2.6,2.8),
                     (2+i*2.7,75,11-i*1.42,3.3,2.7),(1+i*2,82,7,2.25,2),(0,84,4,.6,1)]))
ball(red,-1,82,2,8.9,2.9,9.2,22)
ball(ink,-2,88,3,11,9.1,9.6,24,14)
tube(red,[(9.2*math.sin(t)-1,82.2+.65*math.sin(t*2),2-10.9*math.cos(t),.92,1.15) for t in np.linspace(0,math.tau,46)],10,axis=(0,1,0))
for i in range(9):
    a=math.tau*i/9
    rise=math.sin(a*3+.51)*1.64
    lock([(-1+r*math.cos(a+t),y,3+r*math.sin(a+t),w,w*.94)
          for r,y,t,w in [(5,81,0,2.2),(10,84,.37,3.2),(10.4+rise*.56,89+rise,.64,3.75),
                           (6.3,94+.66*rise,1,3.3),(2,96,1.3,2.3),(1,94,1.5,.38)]])
lock([(-9,83,-2,1,1),(-5,86,-8.7,2.8,2.5),(-3.1,93,-8.3,3.2,2.7),(2,97,-3,1.8,1.8),(6,96,0,.12,.16)])
lock([(-3,82,-4,2,2),(2.4,85,-10,3.7,2.8),(1.2,91,-10.3,3.2,2.7),(-2,94,-8,.1,.1)])
lock([(-1,87,9,1,1),(-7,82,9,2.4,2),(-10,85,5,2,2),(-12.4,90,1,.08,.09)])
for s in (-1,1):
    lock([(s*7,65,7,1,1),(s*4,71,11.6,2.65,2),(0,77,12.3,2.9,2.3),(-s*7,81,10,1.2,1.3),(-s*8,85,7,.1,.1)])
lock([(4,84,-4,2,2),(9,87,-3,2.6,2.1),(13,91,-2,1.2,1.5),(12,96,-2,.05,.06)])
lock([(-1.9,78,-9,1,2),(-5,76,-10,3,3),(-9,71,-9.2,2.36,2.4),(-12.5,68.8,-8,.73,1),(-14,69,-7,.1,.1)])
lock([(-2.4,78,-8,1,2),(-4.9,75.4,-11.7,1.1,1.36),(-8.4,71,-11,1,1.1),(-11.8,69,-9.5,.07,.1)])
lock([(-2.1,78,-8.9,2,2),(-1,82,-9.6,2,2.6),(3.7,82.2,-9,2.74,2.97),(9.6,77,-6,2.5,3),(12.1,69,-5,.09,.09)])
lock([(-2,79,-10,1,2),(2,78.2,-10.6,3.6,3),(6,74.3,-10.2,3.5,2.8),(11.1,69.7,-8.8,2.1,2.3),(15,68,-7,.7,.9),(16,69,-6,.06,.06)],'51698a')
lock([(-2,79,-11,1,1),(1,77.9,-13,2,1.4),(5.7,73.3,-12,1.9,1.5),(11,69,-10,.1,.1)])
lock([(-2,78,-10,.4,.8),(-1,74,-11,.9,.87),(2,70.3,-10.8,.1,.06)])
# Red cap goldfish kanzashi. The fins are solid tapered, ribbed silk.
for pts in [[(-13,79),(-16,81),(-19,83),(-22,83.7),(-23,85)],
            [(-14,78),(-17,78),(-21,78),(-25,77),(-28,78)],
            [(-14,78),(-17,76),(-20,73),(-23,71),(-26,70)]]:
    strand([(x,y,-10+i*.45,w,w*.42) for i,((x,y),w) in enumerate(zip(pts,[.9,2.3,2.7,1.7,.08]))],red,'ffa080',3,12)
    line('ffd1aa',[(x,y,-10+i*.45-w*.4) for i,((x,y),w) in enumerate(zip(pts,[.9,2.3,2.7,1.7,.08]))],.16)
tube(cream,[(-16,76,-10,1),(-13,77,-10.4,3.5),(-10,79,-11,4),(-8,80,-11,3.5),(-6,80.7,-11,2.5),(-5.5,81,-11,1)],18)
tube(red,[(-15,77,-10,.7),(-13,79,-10.8,2.4),(-10,81,-11.2,2.7),(-8,82,-11.3,2.1),(-6,82,-11,1)],16)
tube(cream,[(-6,81,-12,.5),(-5.4,80.7,-12,.61),(-5.1,80,-12,.34)])
for c,z,r in [(gold,-14.6,1.55),(ink,-15.55,1.02)]:
    ball(c,-10.5,80.2,z,r,r,r*.72,14)
ball('ffffff',-10.85,80.55,-16.32,.32,.31,.2)
tube(cream,[(-12,77,-13,.4),(-15,75.7,-13,1.1),(-18,75,-12,.4)])
for i in [0,1]:
    x=-15-i*2.5
    y=65+i*2.5
    line(gold,[(-13,77,-9),(x,71,-9.3),(x-.4,y+2,-9.5)],.26)
    ball(gold,x-.4,y+2,-9.5,.7,.7,.72)
    body(gold,[(y-2,1,.73,-9.5,x-.4),(y,1,.72,-9.5,x-.4),(y+1.7,.44,.4,-9.5,x-.4)],10)
B=spine
def waist(p,j):return (hips,spine,np.clip((p[1]-9)/17,0,1))
body(coat,[(18,13,9),(24,13.6,9.5),(30,14.4,10),(36,16,11.8,-.55),(41,16.5,11.6,-.55),(46,16,9.5),(49,12,7.2),(51,7,6.1)],32,waist)
# The collar wraps behind the neck. Front inset continues the neck into the V.
tube(pants,[(7.2*math.sin(a),51.5,-5.5*math.cos(a),2,1.64) for a in np.linspace(.96,math.tau-.96,28)],12,axis=(0,1,0))
body(lambda p,j,i:[light,light,light,light,skin,'e6a07b','c67051','914334'][j],
     [(39,.2,.21,-12.4),(43,3.3,2.7,-8.91),(47,5,5.8,-3.8),(49,5,6.24,-2),
      (51.2,4.6,5.36,-1.25),(54.7,4.4,4.4),(57.3,4.15,4.08),(61,4,4)],24)
# Crossed lapels and gold piping
for s in [1,-1]:
    path=[(6,51.4,-3.7),(7.2,49,-6.8),(5.4,45,-9.76),(2.9,41,-12.1),(0,37,-12.7)]
    if s<0:path.extend([(-3,32,-11.3),(-6.4,26,-8.73),(-8.4,23,-7.4)])
    tube(pants,[(s*x,y,z+s*.39,2.68,1.12) for x,y,z in path],14,waist)
    if s<0:
        line(gold,[(s*x-1.96,y,z-1+s*.39) for x,y,z in path],.26,7,waist)
    tube(pants,[(s*x,y,z,1.65,2.18) for x,y,z in [(8,46,-4),(9,49,0),(9,49,5),(8,45,9),(6,41,10)]],10,waist,axis=(1,0,0))
# Short split jacket hem, drifting out over the hips.
for s in [-1,1]:
    rings=[]
    for a in np.linspace(0,math.pi,29):
        x,z=math.sin(a),math.cos(a)
        lo=np.array([s*(x*19+5.6*max(0,z)**6),2+abs(z)*1.55,-z*11.9])
        hi=np.array([s*(x*13.1+.2),17,-z*9.15])
        rings.append(((lo+hi)*.5,(hi-lo)*.5,np.array([x,0,-s*z])*.6))
    loft(rings,coat,10,hips)
    edge=[p-v for p,v,w in rings]
    line(red,edge,1.02,8,hips,axis=(0,1,0))
    line(gold,[p-[0,.81,0] for p in edge],.34,6,hips,axis=(0,1,0))
    line(red,[edge[0],(s*2,10,-11),(s*.6,16,-10)],.84,8,hips)
body(wine,[(12,13.9,9.5),(13,14.6,10.4),(25,14.2,10.34),(26,13,9.7)],30,waist)
for i in range(3):
    y=15+4.25*i
    tube([red,'cf271c',red][i],[(13.66*math.sin(t),y+.75*math.sin(3*t+2*i),-10.1*math.cos(t),1.6,2.18) for t in np.linspace(0,math.tau,44)],10,waist,axis=(0,1,0))
line(gold,[(5.15*math.cos(a),19+5.15*math.sin(a),-12.42) for a in np.linspace(.06,6.22,32)],1.29,12,waist)
line(gold,[(1.22,19,-13),(6,19,-13)],.94,9,waist)
ball(red,0,16,12,5.5,6,4.5,b=hips)
# Pleated divided tail. Bind chains run down from the sash, unlike the
# horizontal scarves. Each ring interpolates between adjacent fin joints.
for j,s in enumerate([-1,1]):
    parent=hips
    chain=[]
    for k in range(6):
        parent=bone('Scarf%d_%d'%(j,k),parent,s*3,15-10*k,14)
        chain.append(parent)
    def weight(p,i):
        t=np.clip((15-p[1])/10,0,5)
        k=min(4,int(t))
        return chain[k],chain[k+1],t-k
    for lobe in [-1,1]:
        rings=[]; edge=[]
        for t in np.linspace(0,1,23):
            w=.16+6.54*math.sin(math.pi*t)**.74
            x=3+7*math.sin(2.37*t)+lobe*.68*w+2.2*math.sin(6.28*t)+5*t**6
            y=15-(47+4*lobe)*t
            z=14+9*t+2*math.sin(6*t)+lobe*2.0
            p=np.array([s*x,y,z])
            u=np.array([w,0,.21*w*s*lobe]); v=np.array([0,0,-.29*w])
            edge.append(p+u*s*lobe)
            rings.append((p,u,v))
        def scale_silk(p,k,i):
            fade=min(1,max(0,(k/22-.32)*1.6))
            return shade(blend('fff1e5','f8362b',fade),.92+.08*math.cos(i*math.pi/2))
        loft(rings,scale_silk,16,weight)
        line(gold,edge,.28,6,weight)
        line('ffcd95',[p-v for p,u,v in rings],.16,6,weight)
# Finned, ribbed paper lantern with three independently lit glass discs
B=spine
line(gold,[(-5,48,13),(-5,53,13),(-4,54,13),(4,54,13),(5,53,13),(5,48,13)],.62)
body(gold,[(30,6,5,13),(31.5,8,6,13),(47,8,6,13),(49,6,5,13)],24)
body(lambda p,j,i:shade(red,.73+.27*(j%2)),
     [(30.9+k*.81,6.8+4*math.sin(math.pi*k/22)**.67+.28*(k%2),5.4+2.7*math.sin(math.pi*k/22)**.67+.21*(k%2),13) for k in range(23)],32)
for s in [-1,1]:
    for k in range(3):
        tube('ffe8c7',[(s*9,38,14,.8),(s*13,38+k*1.62,14,2,1.2),(s*(15.1+k),37+k*2.5,14,1.45,1),(s*(16.6+k),36+k*3.5,14,.05,.08)])
bone('Core',spine,0,40,13)  # Keep the shared motion rig's pivot. Lamps stay fixed to the casing.
for i in range(3):
    x=(i-1)*6.25; z=20.8-1.4*abs(i-1)
    ball(gold,x,40,z,3.06,3.14,1.47,18,b=spine)
    ball(wine,x,40,z+.75,2.48,2.5,1.14,16,b=spine)
    lamp=bone('Lamp'+str(i),spine,x,40,z+1.47)
    ball((255,223,111,218),x,40,z+1.47,2.46,2.48,1.08,16)
    ball((255,248,193,240),x,40,z+2.08,1.71,1.72,.59)
# Fan-shaped gliding fins hinge at the pack. Each lobe is cambered.
for s,side in [(-1,'R'),(1,'L')]:
    B=bone('Wing'+side,spine,s*7,39,14)
    for k in range(3):
        rings=[]; edge=[]
        for t in np.linspace(0,1,19):
            w=.17+(8-k)*math.sin(math.pi*t)**.84
            p=np.array([s*(7+t*(56-8*k)),39+t*(26-18*k)-8*math.sin(t*6.28),15+6*t+2*k])
            u=np.array([0,w,0]); v=np.array([0,0,-s*w*.24])
            rings.append((p,u,v));edge.append(p+u)
        loft(rings,lambda p,j,i:blend((255,244,204,70),(255,52,37,65),j/18),12)
        line((255,193,84,130),edge,.73)
    arm=bone('UpperArm'+side,spine,17*s,44.3,0)
    elbow=bone('Forearm'+side,arm,19.2*s,23,0)
    hand=bone('Hand'+side,elbow,20.5*s,5,0)
    def limb(col,rows,b=None,n=14):
        body(col,[(y,w,d,z,x*s) for y,x,w,d,z in rows],n,b)

    # Flared festival sleeves. Scales repeat around each cuff, not just on the front.
    limb(coat,[(22,19.4,10,10,0),(28,19.1,9.8,9.8,0),(37,18,8.5,8.6,0),
               (44,16.5,7.1,7.3,0),(48,15,5.5,5,0),(49.7,13,2.8,3,0)],arm,24)
    limb(red,[(21.3,19.4,10.35,10.35,0),(23.4,19.4,10.37,10.37,0),
              (29,19,10.08,10.08,0),(29.2,19,10,10,0)],arm,32)
    def cuff(a,y):
        r=10.38-(y-22)*.05
        return (s*(19.4-(y-22)*.052+r*math.sin(a)),y,-r*math.cos(a))
    for y in [23.4,29.1]:
        line(gold,[cuff(a,y) for a in np.linspace(0,math.tau,42)],.25,6,arm,axis=(0,1,0))
    for k in range(8):
        line('ffecb3',[cuff((k+.5-.48*math.cos(t))*math.pi/4,29-4*math.sin(t)) for t in np.linspace(0,math.pi,9)],.29,6,arm,axis=(math.sin((k+.5)*math.pi/4)*s,0,-math.cos((k+.5)*math.pi/4)))
    for k in range(8):
        line('ffd798',[cuff((k-.29*math.cos(t))*math.pi/4,26.75-3.35*math.sin(t)) for t in np.linspace(0,math.pi,9)],.21,6,arm,axis=(math.sin(k*math.pi/4)*s,0,-math.cos(k*math.pi/4)))
    limb(light,[(4,20.5,3.2,3.23,0),(10,20,3.55,3.67,0),(17,19.36,4.45,4.33,0),(26,19.3,4.28,4.7,0)],elbow)
    limb(belt,[(2,20.51,3.61,3.83,0),(4,20.44,3.97,4.2,0),(7.75,20.45,4.19,4.25,0),(8.49,20.45,4.04,4.17,0)],elbow)
    limb(red,[(6,20.45,4.25,4.33,0),(8,20.45,4.35,4.42,0)],elbow)
    ball(dark,s*20.66,.53,0,3.42,5.59,4.28)
    ball(gold,s*22.35,1.19,-2,1.68,2.37,2)
    for i in range(4):
        z=-2.82+i*1.85
        y=-3.8+.42*abs(i-1)
        ball(belt,s*20.73,y+1.25,z,2.79,2.71,1.21,9,6)
        tube(light,[(s*21,y,z,1.2,1.04),(s*20.8,y-1.21,z,1.36,1),(s*19,y-2.4,z,1.26,.96),(s*17.7,y-1.97,z,.68,.82)],9)
    ball(light,s*18.58,-1.65,-3.56,2.02,2.11,1.42)
    ball(belt,s*18.46,.22,-3.05,2.05,2.68,1.6)
    thigh=bone('Thigh'+side,hips,s*7.54,0,0)
    shin=bone('Shin'+side,thigh,s*8.09,-37,-1)
    foot=bone('Foot'+side,shin,s*8.1,-73,0)
    def trouser(p,i):
        if p[1]>-8:return hips,thigh,np.clip((7-p[1])/15,0,1)
        return thigh,shin,np.clip((-p[1]-31)/12,0,1)
    limb(pants,[(-65,8.1,4.44,4.58,.5),(-62,8,5.5,5.7,.5),(-60,8,6.7,6.65,0),(-59,8.16,7.35,7.12,.3),(-57,8.28,6.27,6.39,.3),(-55,8.39,7.43,7.64,.56),(-50,8.5,6.91,7,.25),(-45,8.65,6.52,6.88,.15),(-42,8.26,5.88,5.92,-.62),(-39,8.3,6.88,6.8,-1),(-37,8.4,7.35,7.59,-1.13),(-34,8.43,6.05,6.51,-.88),(-31,8.3,7.63,8.31,-.25),(-27,8.47,8.12,8.36,-.03),(-19,8.2,9.32,9.44,.32),(-11,8,9.41,9.93,.12),(-4,7.55,9.02,10,0),(3,7.2,7.75,9.36,.04),(7.3,6.8,6.55,8.43,0)],trouser,18)
    limb(navy,[(-63,8.1,4.46,4.6,.22),(-62.4,8.1,4.85,4.96,.18),(-60.51,8.1,5.49,5.83,.25),(-59.62,8.1,5.41,5.63,.25)],shin)
    limb(light,[(-72,8.1,3.8,4.19,0),(-62,8.1,4.06,4.04,0)],shin)
    limb(soft,[(-24,16,1.3,3,0),(-23,16,2.4,5,0),(-10,16,2.4,5,0)],thigh,8)
    limb(pants,[(-15,16.8,2.25,5.1,0),(-10,16.8,2.25,5.1,0)],thigh,8)
    limb(gold,[(-16,18.7,.9,1.45,0),(-13,18.7,.9,1.45,0)],thigh,8)
    # Brass pull on the front cargo seam.
    line(gold,[(s*11,-7,-9.25),(s*13.8,-5,-7.17),(s*15.1,-2,-5.25)],.36,7,thigh)
    ball(gold,s*14.9,-2,-5.25,.91,1,.85,b=thigh)
    # Sneakers with sculpted toe roll, heel counter, straps and glowing tread.
    for col,rows in [
        (cyan,[(-85,6.1,12.8,-4.87),(-84.34,6.67,13.76,-4.88),(-82.92,6.82,13.93,-4.92)]),
        (cream,[(-83.32,6.87,13.93,-4.93),(-82.66,7.48,14.63,-5),(-80.2,7.67,14.77,-5.1),(-79.15,7.32,14.24,-5.05)]),
        (red,[(-80,7.26,14.14,-5),(-77.35,7.43,13.5,-5.04),(-75,6.96,11.3,-4.47),(-73,6.31,9.45,-1.83),(-69,5.69,6.91,.57)]),
        (cream,[(-71.5,5.99,7.92,.1),(-69,6.31,7.61,.25),(-67.6,6.08,7.12,.32),(-67,4.53,5.71,.4)])]:
        limb(col,[(y,8.1,w,d,z) for y,w,d,z in rows],foot,20)
    ball(cream,s*8.12,-78.6,-13,6.72,3.6,6.32,16)
    ball(red,s*8.1,-70.79,-6.48,4.68,5.96,2.07)
    for j in range(2):
        tube([cream,gold][j],[(s*(8.1+x),-74.3+3.53*j-.09*x,z+4.53*j,1.74,1.13) for x,z in [(-6,-8.16),(-4,-13.5),(0,-15.1),(4,-13.5),(6,-8.16)]],8)
    for j in [-1,1]:
        ball(cream,s*8.1+j*6.35,-75,1,1.23,4.23,4.4)
        ball(red,s*8.1+j*7.33,-74.5,1,1,2.17,2.17)
    for z in [-12,-5,2]:
        ball('158d90',s*8.1,-84.97,z,4.02,.24,.66,10,5)
B=hips
body(pants,[(-6,6.9,5.4),(-2,11.34,8.07),(1,13.55,9.33),(7,13.21,8.71)],22)
body(navy,[(5.16,13.8,9),(6.25,14.16,9.45),(9.5,13.43,8.88),(10,13.22,8.71)],24)
# Match the drawing's eye-to-chin distance (about 1.37 pupil spacings).
# Map the skin and the lip/eye surfaces together, without moving the head joint.
def face_height(y):
    return np.interp(y,[57.5,61.77,64.63,66.6,68.06,70,83],
                       [56.26,60.85,63.64,66.52,68.06,70,83])

def geometry():
    pos=np.array(V,dtype=float)
    face=pos[face_begin:face_end]
    face[:,1]=face_height(face[:,1])
    pos*=.006
    idx=np.array(F)
    a,b,c=pos[idx].transpose(1,0,2)
    normal=np.cross(b-a,c-a)
    normal/=np.maximum(np.linalg.norm(normal,axis=1)[:,None],1e-12)
    normals=np.zeros_like(pos)
    for i in range(3):np.add.at(normals,idx[:,i],normal)
    normals/=np.maximum(np.linalg.norm(normals,axis=1)[:,None],1e-10)
    # Reconstruct a smooth normal across the nonuniform contour samples.
    # The tiny rings at the nose should not create bands on the cheeks.
    for k in range(face_begin,face_end):
        x,y,z=V[k]
        if z>profile(y)[1] or y>78 or y<57.6: continue
        w=profile(y)[0]
        weight=min(1,max(0,(w-abs(x)-.38)*.72))
        normal=np.array([(surface(x+.28,y)-surface(x-.28,y))/.56,
                         (surface(x,y+.36)-surface(x,y-.36))/(face_height(y+.36)-face_height(y-.36)),-1.0])
        smooth=unit(unit(normal)*weight+normals[k]*(1-weight))
        # Keep the warm jaw shadow visible in the shared rim-lit material.
        underside=fade(x,y-58.2,5.2,1.56)
        curve=fade(abs(x)-6.8,y-62.18,2.61,3.41)
        normals[k]=unit(smooth+[0,-.1*underside,-.55*underside-.39*curve])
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
    # Smooth occlusion across adjacent skin samples.
    skin_ao=ao[face_begin:face_end].reshape(-1,len(angles))
    for _ in range(3):
        rows=np.pad(skin_ao,((1,1),(0,0)),mode='edge')
        skin_ao[:]=(2*skin_ao+rows[2:]+rows[:-2]+np.roll(skin_ao,1,1)+np.roll(skin_ao,-1,1))/6
    skin_ao[:]=.52+.48*skin_ao
    for i in range(len(pos)):
        if allowed[i] and not C[i][3]:C[i]=shade(C[i],ao[i])

if __name__=='__main__':
    vs,normals,idx=geometry()
    bake_shading(vs,normals)
    assert np.isfinite(face_uv(vs)).all()
    print(len(bones),'bones',len(V),'vertices',len(F),'triangles')
    assert np.isfinite(vs).all() and np.isfinite(normals).all()
    with (Path(sys.argv[1])/'akari.bin').open('wb') as out:
        def pack(fmt,*args):out.write(struct.pack('<'+fmt,*args))
        pack('iii',len(bones),len(V),len(F)*3)
        for name,parent,xyz in bones:
            pack('B',len(name));out.write(name.encode());pack('i3f',parent,*(np.array(xyz)*.006))
        for v,n,c,w in zip(vs,normals,C,W):
            pack('6f4B2Bf',*v,*n,*c,*w)
        out.write(face_uv(vs).astype("<f4").tobytes())
        out.write(idx.astype('<i4').tobytes())
