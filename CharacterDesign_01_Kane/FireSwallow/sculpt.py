"""Fire Swallow mesh source. Units cm, Y up, -Z forward, origin at pelvis.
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
# Hand-painted palette. Alpha is emissive intensity.
coat='ff6817'; orange='f14a0c'; sun='ff9732'; cream='fff1ce'; white='fff9e7'
navy='26223b'; pants='322d46'; soft='443c54'; belt='372531'; dark='201627'
red='e51924'; fire='ff4121'; wine='921024'; gold='ffb333'; bronze='aa5121'
skin='ca703e'; light='df8350'; shadow='914025'; hair='401f21'; coffee='271521'
cyan=(45,255,220,195); jewel=(255,192,47,160)
hips=bone('Hips',-1,0,0,0)
spine=bone('Chest',hips,0,14,0)
head=bone('Head',spine,0,57,0)
# A broad jaw, defined brow, high cheek planes and a sculpted bridge.
# Place the pupils and chin at the proportions of the frontal concept.
section=np.array([
    (57.5,1.37,-6.07,1.94),(57.76,2.58,-5.04,3.80),(58.52,3.94,-4.30,5.02),
    (59.68,5.78,-3.23,6.12),(60.75,6.89,-2.53,6.98),(62.3,7.69,-1.73,8.12),
    (64.2,8.34,-1.09,8.91),(66.45,8.89,-.69,9.38),(68.54,9.39,-.54,9.47),
    (70.4,9.87,-.28,10.13),(73,10.18,-.1,10.52),(76,10.33,0,10.46),
    (79,9.51,0,9.66),(82,6,0,6.53),(83,2,0,2)])
def profile(y):
    return [np.interp(y,section[:,0],col) for col in section.T[1:]]
def fade(x,y,rx,ry):
    return math.exp(-((x/rx)**2+(y/ry)**2))
def blend(a,b,f):
    return tuple(round(u+(v-u)*f) for u,v in zip(color(a),color(b)))
def sculpt(x,y):
    x=abs(x)
    return ( .48*fade(x-4.2,y-68.45,3.11,1.5)       # orbit
            -.81*fade(x-4.21,y-68.38,2.4,1.47)
            -.38*fade(x-4.8,y-66.04,2.76,1.8)
            -.46*fade(x-4.5,y-70.7,3.32,1.07)       # brow
            -.97*fade(x,y-66.94,1.24,2.33)          # bridge
            -1.52*fade(x,y-65.0,1.4,.95)
            -.79*fade(x-1.47,y-64.54,.72,.72)
            -.37*fade(x,y-64.04,.57,.57)
            -.29*fade(x,y-62.68,3.03,1.33)
            -.31*fade(x,y-61.34,2.66,.65)
            +.22*fade(x-4.04,y-62.63,.63,.81)
            -.18*fade(x,y-59.07,2.65,.75))
def surface(x,y):
    w,z,d=profile(y)
    return z-d*math.sqrt(max(0,1-(x/w)**2))+sculpt(x,y)
def complexion(x,y):
    x=abs(x)
    c=blend('ec9056','973e22',.59*fade(x-8.7,y-65.12,2.33,7.24))
    c=blend(c,'8e331c',.76*fade(x,y-57.6,4.6,1.03))
    return blend(c,'7e301d',.70*fade(x-5.3,y-72.2,4.7,1.93))

face_begin=len(V)
angles=np.r_[np.linspace(-1.57,-.39,17,endpoint=False),np.linspace(-.39,.39,24,endpoint=False),
             np.linspace(.39,1.57,17,endpoint=False),np.linspace(1.57,math.tau-1.57,14,endpoint=False)]
n=len(angles)
for y in np.unique(np.round(np.r_[section[:,0],np.arange(58,63,.39),np.arange(63,66,.19),np.arange(66,73,.42)],3)):
    w,z,d=profile(y)
    for a in angles:
        k=len(V)
        x=w*math.sin(a)
        front=math.cos(a)>0
        emit((x,y,z-d*math.cos(a)+(sculpt(x,y) if front else 0)),complexion(x,y) if front else light,head)
        if k>=face_begin+n:
            j=k-1 if (k-face_begin)%n else k+n-1
            F.extend([(j-n,j,k),(j-n,k,k-n)])
for i in range(1,n-1):
    F.append((face_begin,face_begin+i,face_begin+i+1))
face_end=len(V)

def face_uv():
    # Use both sides of the face, including the uneven ends of the grin.
    # Fade back to the skin tone just inside the hair and goggles.
    uv=np.zeros((len(V),3),dtype=np.float32)
    for k in range(face_begin,face_end):
        x,y,z=V[k]
        w,center,_=profile(y)
        if z>=center: continue
        sx=881.42+x*4.02
        sy=154.12+(68.55-y)*4.13
        weight=min(1,(w-abs(x))*1.25,(y-57.53)*1.18,(75.13-y)*.76)
        if y>68:
            weight=min(weight,(8.81-abs(x)-.35*(y-68))*1.24)
        uv[k]=((sx-817)/128,1-(sy-94)/128,max(0,weight))
    return uv

for s in [-1,1]:
    ball(light,s*9.56,65.74,.03,2.38,3.44,1.75,16)
    ball('993818',s*10.08,65.72,-1.06,1.49,2.44,.97)
    ball(skin,s*9.42,64.2,-1.64,.87,1.17,.58)
# Sculpted silhouette with swept locks and contrasting flame fringe.
body(hair,[(62,5.3,4.25,5.65),(66,10,7,4),(71,11.05,9.5,2.2),(75,11.95,10.45,1.4),(77.8,11.95,10.6,.78),(80,11.9,11.6,0),(84,9.3,8.6,1),(86,4.3,4.1,1)],24)
for s in [-1,1]:
    lock(coffee,[(s*9,76,-3),(s*10,71,-4),(s*9.8,69,-4),(s*8.9,65.5,-4)],1.34,1.38)
    for j in range(3):
        y=69+j*4.5
        lock([coffee,hair,'4c2524'][j],[(s*6,y,4),(s*8.5,y+1,6),(s*11.3,y-3,10),(s*(12.1+j*.67),y+1,12)],2.54+j*.42,3.7)
    lock(hair,[(s*5,78,1),(s*11.5,78,3),(s*11.3,82,6),(s*11.1,84.8,9)],3.69,5)
# Sweep between two independently drawn contours. Each station describes
# both edges in the front view, then the centre depth and half-thickness.
# The changing cross section keeps the inside of a curl open as it turns.
def sweep(rows,base='4a2422',n=24):
    controls=np.array(rows,float)
    tangent=np.gradient(controls,axis=0)
    rings=[]
    for t in np.linspace(0,len(rows)-1,3*(len(rows)-1)+1):
        k=min(int(t),len(rows)-2)
        f=t-k
        a,b=controls[k:k+2]
        row=a+(b-a)*f*f*(3-2*f)+f*(1-f)*((1-f)*tangent[k]-f*tangent[k+1])
        x1,y1,x2,y2,z,d=row
        rings.append((np.array([(x1+x2)/2,(y1+y2)/2,z]),
                      np.array([(x1-x2)/2,(y1-y2)/2,0]),np.array([0,0,d])))
    def strand(p,j,i):
        t=j/(len(rings)-1)
        a=math.tau*i/n+.21*math.sin(t*4.1)
        # Longitudinal ribbons with a broad warm glint across the bend.
        ridge=.22*math.cos(8*a+.35)+.132*math.cos(11*a+1.3)
        light=math.exp(-((t-.42)/.23)**2)
        edge=math.exp(-((math.cos(a)+.82)/.14)**2)
        value=.55+.36*light+.19*t+ridge+.14*math.cos(a+.6)
        return blend(shade(base,value),'f7baa3',edge*(.11+.48*light))
    loft(rings,strand,n)

lock('3f1d1e',[(6,81,3),(2,90,4),(-6,81,13),(-10,89,14)],5.7,5.5,n=14,steps=16)
# Main crest. The outer arc leans left while the inner edge rolls back
# to the right. In profile the tip turns forward again.
sweep([(8,78,.4,78,-4,3.7),(10.25,84,.76,82,-4.6,5.2),
       (9.05,88.5,-2.33,86,-4.1,5.3),(5.45,92.35,-4.6,90.6,-2.4,4.58),
       (1.35,93.98,-5.18,94.8,.1,3.48),(-.52,95.9,-4.05,97.75,1.75,2.36),
       (-.76,97.88,-2.05,99.78,1.76,1.6),(.22,98.93,-.02,99.99,.71,.87),
       (1.85,98.87,1.85,98.91,-.65,.035)],'522b26',32)
# Shorter arcs overlap at the root and part above the goggle bridge.
sweep([(2.1,79,-1,78,-6.4,2.3),(2.5,86,-3.6,81,-6.65,4.1),
       (-1.6,91,-6,83.2,-6.64,4.35),(-6.55,90.9,-8.7,84.4,-6,3.4),
       (-10.65,89.1,-10.86,85.1,-4.8,2),(-12.8,85.7,-12.82,85.6,-3,.05)],'532a24')
sweep([(-4,85,-4,78,-4,3.2),(-10,85,-9.7,77,-3.5,3.7),
       (-12.35,86.67,-15.4,80,-3.1,3.7),(-13,89.2,-16.66,85,-2.6,3.05),
       (-12,90.9,-15.25,89,-.6,1.72),(-11.1,91.3,-11.1,91.36,1.5,.04)])
sweep([(-1,81.7,.4,79.5,-7.4,1.9),(-5.7,84.7,-5,80,-7.36,3.5),
       (-10,84.23,-10,75.7,-5.89,3.8),(-14,81.75,-15,74.65,-4.77,3.5),
       (-17.9,80.25,-19.1,77.8,-2.85,2.16),(-19.3,81.97,-19.35,81.97,-.1,.04)],'432120')
sweep([(9,76.6,7,83,-4,3.1),(12.2,76.5,9,81.5,-3.2,4.6),
       (14.3,78.4,12,81,-1.9,3.09),(14.85,80.6,13.62,80.4,-.6,1.49),
       (13.95,82.2,13.9,82.2,.6,.05)])
sweep([(8,78,5.6,82,-5.3,2.4),(11.8,79,7.7,84,-5.3,3.3),
       (13.1,82.8,10,84.2,-4.7,2.8),(12.2,85.2,10.83,85,-3.9,1.52),
       (10.52,86.2,10.48,86.18,-2.58,.04)],'502727')
for col,p,w,d in [
    ('ff6908',[(1.72,79.4,-13.6),(5,82.5,-14.1),(10.8,82.7,-12.1),(7.7,88.6,-8.2)],1.68,1.75),
    ('ff8b10',[(1.72,79.4,-13.6),(6.4,80.2,-14.3),(10.4,74,-11.1),(7.24,70.1,-10.09)],1.65,2.2),
    ('ff5707',[(1.72,79.4,-13.6),(5,77.5,-15),(8.45,76,-12.5),(6.97,70.25,-9.9)],1.34,1.34)]:
    lock(col,p,w,d,n=14,steps=16)
# Joined wraparound flight goggles with a raised bridge. Colour follows
# the curvature of the glass and a cool diagonal reflection.
for s in (-1,1):
    line(belt,[(s*8.6,75,-7.5),(s*11,74,-4),(s*11.3,73,2),(s*8.5,72,8),(0,72,11.6)],1.61)
    tube(gold,[(s*10.6,72.1,-5.61,.77,.95),(s*10.53,75.5,-6.02,.87,1.02)],10)
lens=np.array([(0,82,78.49),(1.08,82,77.75),(2.06,81.94,75.62),(3.72,81.71,74.43),
               (6.11,81.11,73.93),(8.22,80.17,73.68),(9.32,79.15,74.05),(10,77.4,74.81),(10.14,76.16,75.92)])
def glass(p,j,i):
    x,y,z=p
    c=blend('093746','1ccfc8',.95*fade(x-1,y-75.8,8,4.3))
    return blend(c,'81fbeb',.84*fade(x-.68*(y-77)+2.18,y-77.49,1.79,3.18))
for col,shift,shrink,r in [(dark,0,0,1.04),('df9f55',-.67,.23,.99),('082f38',-1.01,.71,.92),(glass,-1.23,.84,.92)]:
    rings=[]
    for u in np.linspace(-10.14,10.14,39):
        x=u*(1-shrink*.071)
        top,base=[np.interp(abs(u),lens[:,0],v) for v in lens.T[1:]]
        y=(top+base)*.5
        h=max(.05,(top-base)*.5-shrink)
        z=shift-11.35+.046*x*x
        rings.append((np.array([x,y,z]),np.array([0,-h,0]),np.array([0,0,r])))
    loft(rings,col,18)
for s in (-1,1):
    tube('9af2e7',[(s*3.55,80.1,-12.48,.04),(s*6.1,79.55,-11.37,.18),(s*8.03,78.51,-10.22,.04)],8)
B=spine
body(lambda p,j,i:[skin,'bc5b31','723320','692817'][j],
     [(48,6.3,5.4),(55,4.9,5),(57.8,4.76,4.78),(61,4.7,4.6)],16)
def waist(p,j):return (hips,spine,np.clip((p[1]-9)/17,0,1))
body(coat,[(11.5,12,7.6),(13,14.05,9),(14,14.9,9.8),(16,16.15,10.25),(20,15.7,10.33),(26,14.7,9.5),(33,15.2,10.1),(41,17.2,10.8),(45,17.4,10.35),(49,15.3,8.8),(52,10,7.2),(53,6,6.4)],26,waist)
body(orange,[(9,13.4,9.1),(9.8,14.3,9.67),(13,14.74,9.6),(13.6,14.4,9.37)],26,waist)
for s in [-1,1]:
    # diagonal pockets, shoulder panel and harness
    line(belt,[(s*6.8,18,-9.92),(s*11.92,23.2,-6.97)],.79,9,waist)
    line(sun,[(s*6.55,18.95,-9.95),(s*11.57,23.96,-7.3)],.35,7,waist)
    ball(cream,13*s,45,0,5.89,5.8,7.75,16)
    tube(belt,[(s*x,y,z,w,d) for x,y,z,w,d in [(16,24,-.3,1.4,1.4),(15.2,28,-3.7,1.6,1.35),(12.6,35,-7,1.7,1),(10,42,-9,1.7,.9),(10.7,48,-7,1.75,.97),(11.5,51,-3,1.85,1.5),(11.4,51.6,0,1.8,1.76),(11,51,4,1.6,1.23),(9.4,47,7.85,1.6,.79),(6,41,10.52,1.68,.86)]],10)
    tube(belt,[(s*16.2,24,1,1.35),(s*14.2,28,5.4,1.55),(s*8,33,9,1.65),(s*5.4,37,10.2,1.63)])
    for col,z,w,h in [(bronze,-9.5,2.09,2.25),(gold,-9.98,1.94,1.68)]:
        tube(col,[(10.8*s,39-h,z,w,.58),(10.3*s,39+h,z,w,.58)],8)
    line(cream,[(s*8.7,40.3,-10.4),(s*11.96,40.5,-10.4)],.2)
for col,width,z in [(orange,.96,0),(belt,.44,-.42),(gold,.19,-.72)]:
    line(col,[(0,y,p+z) for y,p in [(9,-9.36),(13.3,-9.56),(16,-10.48),(20,-10.56),(26,-9.58),(33,-10.22),(41,-10.92),(46,-10.38)]],width,8,waist)
ball(gold,.2,42,-11.9,.87,1.7,.48)
# Scarf overlapping folded cowl
body(wine,[(47,8.5,7.3),(50,12.25,10.45),(54,12.06,10.43),(57,10.4,9.1),(58,7.9,7)],24)
for j in range(3):
    pts=[]
    for t in np.linspace(-math.pi,math.pi,31):
        f=max(0,math.cos(t))
        pts.append(((11.52-.68*j)*math.sin(t),50.85+2.68*j-4*f**4+1.35*math.sin(t*2+j*2),-(9.55+1.55*f-.37*j)*math.cos(t),1.92,2.33))
    tube([wine,red,'fa2823'][j],pts,10,axis=(0,1,0))
# Cloth pennants. Seamless weighted sections with independent joints.
tails=[]
for j in range(2):
    parent=spine
    x=1.5+j*1.8
    chain=[]
    for i in range(6):
        parent=bone('Scarf%d_%d'%(j,i),parent,x+11*i,54-j*3,9.5+2.2*j)
        chain.append(parent)
    tails.append(chain)
    def cloth(p,i):
        f=np.clip((p[0]-x)/11,0,5); k=min(int(f),4)
        return chain[k],chain[k+1],f-k
    tube(lambda p,k,i:shade(fire if k>=16 else red,1 if i<4 else .89),
        [(x+3.01*k,54-j*3,9.5+2.2*j,(2.95+.9*j+math.sin(k*.47)*.46)*min(1,(20.1-k)/5),.45) for k in range(21)],8,cloth)
# Compass housing, rose and glowing centre
B=spine
for col,z,r,d in [(belt,11,8.95,2.64),(bronze,12.24,8.24,2.14),(gold,13.3,7.92,1.52),('842d12',14.35,6.7,1),('ee6812',14.87,5.85,.83)]:
    ball(col,0,39,z,r,r,d,16,8)
for k in range(0,8,2):
    dx,dy=math.cos(k*math.pi/4), math.sin(k*math.pi/4)
    tube(gold,[(r*dx,39+r*dy,z,w,d) for r,z,w,d in [(2.35,15.8,.36,1.1),(6.25,15.5,1.49,1.14),(11 if k%2==0 else 7.65,14,.05,.05)]],4)
gem=bone('Core',spine,0,39,16)
body((255,148,16,102),[(34,.1,.1,16),(39,3.48,2.12,16),(44,.1,.1,16)],4)
for s,side in [(-1,'R'),(1,'L')]:
    # Fan of tapered mechanical feathers, sliding into the compass in standby.
    B=bone('Wing'+side,spine,s*5.6,39,12)
    for j in range(3):
        for col,h,shift,z in [(bronze,1.04,0,0),(gold,1,0,-.35),(jewel,.22,-.7,-1.35)]:
            tube(col,[(s*(5.6+x*(1-.109*j)),39+x*(.39-.26*j)+w*shift,12+z+j*1.66,w*h,d) for x,w,d in [(0,1,1),(12,4.6,1.2),(30,6.4,1.25),(48,4.6,.85),(63,1.95,.55),(71,.1,.1)]],6)
    arm=bone('UpperArm'+side,spine,17*s,44.3,0)
    elbow=bone('Forearm'+side,arm,19.2*s,23,0)
    hand=bone('Hand'+side,elbow,20.5*s,5,0)
    def sleeve(p,i):return (arm,elbow,np.clip((28-p[1])/10,0,1))
    def limb(col,rows,b=None,n=14):
        body(col,[(y,w,d,z,x*s) for y,x,w,d,z in rows],n,b)
    limb(coat,[(20,19.4,4.6,4.8,0),(21,19.4,5.8,5.73,0),(23,19.3,6.26,6,0),(24,19.6,6.8,6.9,.25),(26,19.75,6.55,6.4,.34),(27.4,19,5.84,5.96,0),(29.7,19.44,6.62,6.9,.5),(34,18.8,6.79,6.87,.5),(38,18.28,6.42,6.82,.34),(44,17.42,5.92,6.42,0)],sleeve)
    limb(cream,[(37.85,18.28,6.88,7.59,.34),(45.8,17.51,6.74,7.4,0),(48.8,17.1,4.42,5.47,0),(50,16.3,2.2,3.32,0)],arm)
    limb(orange,[(18.86,19.4,4.86,4.95,0),(19.7,19.5,6.3,6.22,0),(21.62,19.4,6.45,6.36,0),(22.6,19.44,5.8,6.1,0)],sleeve)
    limb(light,[(4,20.5,3.2,3.23,0),(10,20,3.55,3.67,0),(17,19.36,4.45,4.33,0),(22,19.3,4.28,4.7,0)],elbow)
    limb(belt,[(2,20.51,3.61,3.83,0),(4,20.44,3.97,4.2,0),(7.75,20.45,4.19,4.25,0),(8.49,20.45,4.04,4.17,0)],elbow)
    ball(dark,s*20.66,.53,0,3.42,5.59,4.28)
    ball(coat,s*22.35,1.19,-2,1.68,2.37,2)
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
    limb(pants,[(-65,8.1,4.44,4.58,.5),(-62,8,5.5,5.7,.5),(-60,8,6.7,6.65,0),(-58,8.16,7.35,7.12,.3),(-55,8.39,7.43,7.64,.56),(-50,8.5,6.91,7,.25),(-45,8.65,6.52,6.88,.15),(-39,8.3,6.88,6.8,-1),(-37,8.4,7.35,7.59,-1.13),(-34,8.43,6.55,7.01,-.88),(-31,8.3,7.63,8.31,-.25),(-27,8.47,8.12,8.36,-.03),(-19,8.2,9.32,9.44,.32),(-11,8,9.41,9.93,.12),(-4,7.55,9.02,10,0),(3,7.2,7.75,9.36,.04),(7.3,6.8,6.55,8.43,0)],trouser,18)
    for j in [0,1]:
        tube([coat,sun][j],[(s*x,y-j*7,z,w,.53) for x,y,z,w in [(9.9,-18,-9.02,.13),(12.69,-10,-8.21,1.55),(14.83,-5,-5.58,.91),(15.2,-1,-3.48,.11)]],7,trouser)
    limb(navy,[(-67,8.1,4.46,4.6,.22),(-66.4,8.1,4.85,4.96,.18),(-62.51,8.1,5.49,5.83,.25),(-61.62,8.1,5.41,5.63,.25)],shin)
    limb(light,[(-72,8.1,3.8,4.19,0),(-65.5,8.1,4.06,4.04,0)],shin)
    # Sneakers with sculpted toe roll, heel counter, straps and glowing tread.
    for col,rows in [
        (cyan,[(-85,6.1,12.8,-4.87),(-84.34,6.67,13.76,-4.88),(-82.92,6.82,13.93,-4.92)]),
        (cream,[(-83.32,6.87,13.93,-4.93),(-82.66,7.48,14.63,-5),(-80.2,7.67,14.77,-5.1),(-79.15,7.32,14.24,-5.05)]),
        (coat,[(-80,7.26,14.14,-5),(-77.35,7.43,13.5,-5.04),(-75,6.96,11.3,-4.47),(-73,6.31,9.45,-1.83),(-69,5.69,6.91,.57)]),
        (cream,[(-71.5,5.99,7.92,.1),(-69,6.31,7.61,.25),(-67.6,6.08,7.12,.32),(-67,4.53,5.71,.4)])]:
        limb(col,[(y,8.1,w,d,z) for y,w,d,z in rows],foot,20)
    ball(cream,s*8.12,-78.6,-13,6.72,3.6,6.32,16)
    ball(orange,s*8.1,-70.79,-6.48,4.68,5.96,2.07)
    for j in range(2):
        tube(white,[(s*(8.1+x),-74.3+3.53*j-.09*x,z+4.53*j,1.21,1.03) for x,z in [(-6,-8.16),(-4,-13.5),(0,-15.1),(4,-13.5),(6,-8.16)]],8)
    for j in [-1,1]:
        ball(cream,s*8.1+j*6.35,-75,1,1.23,4.23,4.4)
        ball(coat,s*8.1+j*7.33,-74.5,1,1,2.17,2.17)
    for z in [-12,-5,2]:
        ball('158d90',s*8.1,-84.97,z,4.02,.24,.66,10,5)
B=hips
body(pants,[(-6,6.9,5.4),(-2,11.34,8.07),(1,13.55,9.33),(7,13.21,8.71)],22)
body(navy,[(5.16,13.8,9),(6.25,14.16,9.45),(9.5,13.43,8.88),(10,13.22,8.71)],24)
for s in [-1,1]:
    line(soft,[(s*1.12,7.8,-9.45),(s*2.87,5.27,-9.32),(s*2.78,.97,-10.27),(s*3,-4.3,-9.17)],.53)
    ball(gold,s*3,-4.3,-9.28,.48,.96,.5)
def geometry():
    pos=np.array(V,dtype=float)*.006
    idx=np.array(F)
    a,b,c=pos[idx].transpose(1,0,2)
    normal=np.cross(b-a,c-a)
    normal/=np.maximum(np.linalg.norm(normal,axis=1)[:,None],1e-12)
    normals=np.zeros_like(pos)
    for i in range(3):np.add.at(normals,idx[:,i],normal)
    normals/=np.maximum(np.linalg.norm(normals,axis=1)[:,None],1e-10)
    # Smooth facial lighting across the uneven cross sections of the jaw.
    for k in range(face_begin,face_end):
        x,y,z=V[k]
        w,center,_=profile(y)
        if z>center or y<57.71 or y>78: continue
        normal=unit(np.array([surface(x+.31,y)-surface(x-.31,y),
                              surface(x,y+.31)-surface(x,y-.31),-.62]))
        weight=min(1,max(0,(w-abs(x)-.39)*.78))
        smooth=unit(weight*normal+(1-weight)*normals[k])
        normals[k]=unit(smooth+[0,0,-.45*fade(x,y-59,8.5,2.67)])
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
    face=ao[face_begin:face_end].reshape(-1,len(angles))
    for _ in range(3):
        rows=np.pad(face,((1,1),(0,0)),mode='edge')
        face[:]=(2*face+rows[2:]+rows[:-2]+np.roll(face,1,1)+np.roll(face,-1,1))/6
    face[:]=.44+.56*face
    for i in range(len(pos)):
        if allowed[i] and not C[i][3]:C[i]=shade(C[i],ao[i])

if __name__=='__main__':
    vs,normals,idx=geometry()
    bake_shading(vs,normals)
    print(len(bones),'bones',len(V),'vertices',len(F),'triangles')
    assert np.isfinite(vs).all() and np.isfinite(normals).all()
    with (Path(sys.argv[1])/'fire.bin').open('wb') as out:
        def pack(fmt,*args):out.write(struct.pack('<'+fmt,*args))
        pack('iii',len(bones),len(V),len(F)*3)
        for name,parent,xyz in bones:
            pack('B',len(name));out.write(name.encode());pack('i3f',parent,*(np.array(xyz)*.006))
        for v,n,c,w in zip(vs,normals,C,W):
            pack('6f4B2Bf',*v,*n,*c,*w)
        out.write(face_uv().astype("<f4").tobytes())
        out.write(idx.astype('<i4').tobytes())
