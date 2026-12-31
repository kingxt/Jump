"""Moon Crow mesh source. Units cm, Y up, -Z forward, origin at pelvis.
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
# Head space is calibrated to the front turnaround. Both the hair curves and
# face paint use the same eye line; front is -Z.
navy='182641'; coat='1e3652'; dark='17152e'; pants='25213e'; belt='24213c'
gold='ffb334'; bronze='c27522'; cream='ffecd4'; white='fff6ec'; light='e49a67'
jade='00a479'; lime='d2f622'; moss='92ad15'; silver='efe7ed'; ash='ada4bc'
cyan=(39,254,207,158)
hips=bone('Hips',-1,0,0,0)
spine=bone('Chest',hips,0,14,0)
head=bone('Head',spine,0,57,0)
section=np.array([
 (58.9,1.5,-6,2.6),(59.45,3.5,-4.9,4.45),(60.9,5.17,-3.83,5.92),
 (62.85,6.62,-2.8,7.28),(65.1,7.78,-1.7,8.42),(68,8.77,-.7,9.5),
 (71,9.36,-.4,9.5),(74.1,9.81,-.21,10.14),(77.2,10.17,.13,10.32),
 (80,10.17,.41,10.26),(83,9.1,.67,9.32),(85,5,.77,5.5),(86,2,1,2.7)])
def profile(y):
    return [np.interp(y,section[:,0],col) for col in section.T[1:]]
def fade(x,y,rx,ry):
    return math.exp(-((x/rx)**2+(y/ry)**2))
def blend(a,b,f):
    return tuple(round(u+(v-u)*f) for u,v in zip(color(a),color(b)))
def sculpt(x,y):
    x=abs(x)
    return (.43*fade(x-4.3,y-71,3,1.55)-.83*fade(x-4.3,y-71,2.3,1.3)
            -.54*fade(x-4.35,y-73.6,3.55,1.18)-.39*fade(x-5.6,y-68.9,2.7,1.6)
            -.73*fade(x,y-70,1.33,2.8)-1.68*fade(x,y-67.4,1.71,1.82)
            -.41*fade(x,y-64.0,3.1,1.6)-.34*fade(x,y-61.8,3.5,1.25))
def surface(x,y):
    w,z,d=profile(y)
    return z-d*math.sqrt(max(0,1-(x/w)**2))+sculpt(x,y)
def complexion(x,y):
    return blend(belt,light,np.clip((y-70.75+.44*abs(x))*2.1,0,1))

face_begin=len(V)
angles=np.r_[np.linspace(-1.57,-.39,17,endpoint=False),np.linspace(-.39,.39,24,endpoint=False),
             np.linspace(.39,1.57,17,endpoint=False),np.linspace(1.57,math.tau-1.57,14,endpoint=False)]
n=len(angles)
for y in np.unique(np.round(np.r_[section[:,0],np.arange(59,63,.39),np.arange(63,66,.19),np.arange(66,77,.36)],3)):
    w,z,d=profile(y)
    for a in angles:
        k=len(V)
        x=w*math.sin(a)
        front=math.cos(a)>0
        emit((x,y,z-d*math.cos(a)+(sculpt(x,y) if front else 0)),complexion(x,y) if front else dark,head)
        if k>=face_begin+n:
            j=k-1 if (k-face_begin)%n else k+n-1
            F.extend([(j-n,j,k),(j-n,k,k-n)])
for i in range(1,n-1):
    F.append((face_begin,face_begin+i,face_begin+i+1))
face_end=len(V)

def face_uv():
    uv=np.zeros((len(V),3),dtype=np.float32)
    for k in range(face_begin,face_end):
        x,y,z=V[k]
        w,center,_=profile(y)
        if z>=center:continue
        sx=875.18+x*4.34
        sy=145.52+(71-y)*4.28
        blend=min(1,(w-abs(x)-.05)*1.48,(y-59.1)*.95,(80-y)*.82)
        # Continue the cloth around the temples without sampling the ears.
        if y<68:blend=min(blend,(7.89-abs(x))*1.94)
        if y>72:blend=min(blend,(8.96-abs(x)-.48*(y-72))*1.2)
        uv[k]=((sx-811)/128,1-(sy-91)/128,max(0,blend))
    return uv

for s in (-1,1):
    ball(light,s*9.36,68.25,0,2.45,3.32,1.52,14)
    ball('ab5335',s*10.05,68.51,-.8,1.53,2.49,.94)
    ball(light,s*9.27,67.19,-1.43,.81,1.18,.54)
    # Cloth straps go behind the ears.
    line(dark,[(s*7.91,68,-4.48),(s*9.52,69.76,-1.15),(s*8.6,69.67,1.6),(s*6,68,4.8)],.47,axis=(0,1,0))
# Undercut and silver crown.
body('32283f',[(60,3.04,2.76,2.76),(64,6.87,4.31,4.59),(68,9.12,7,3.6),(72,10.02,8.69,2.77),(78,11.57,9.4,1.56),(83,8.55,8,2)],22)
body('70657e',[(73,10.02,6.1,4.89),(78,11.1,9.4,2.89),(81,11.0,11.74,.67),(84.5,9.6,10.5,.85),(86.6,6.4,6.3,.64),(87.4,4,4,1)],24)
def tress(rows,base=silver,n=20):
    # Two cubic Hermite contour rails in the concept sheet's front plane.
    # Each knot also has depth and radius for an oval, tapered section.
    controls=np.array(rows,float)
    tangent=np.gradient(controls,axis=0)
    # Keep thickness on the penultimate ring to avoid needle-thin slivers.
    tangent[-1] *= .62
    rings=[]
    for t in np.linspace(0,len(rows)-1,4*(len(rows)-1)+1):
        k=min(int(t),len(rows)-2)
        f=t-k
        a,b=controls[k:k+2]
        u,v,l,h,z,d=a+(b-a)*f*f*(3-2*f)+f*(1-f)*((1-f)*tangent[k]-f*tangent[k+1])
        if k==len(rows)-2:
            # Blend linearly to a small rounded tip so the two rails never cross.
            mid=(u+l)*.5,(v+h)*.5
            width=(a[:2]-a[2:4])*.5*max(.035,1-f)
            u,v=mid+width
            l,h=mid-width
            d=max(d,.088)
        rings.append((np.array([((u+l)*.5-875.18)/4.34,71+(145.52-(v+h)*.5)/4.28,z]),
                      np.array([(u-l)/8.68,(h-v)/8.56,0]),np.array([0,0,d])))
    center,u,v=rings[0]
    # Taper into the scalp instead of leaving a flat visible cap.
    rings.insert(0,(center+np.array([0,-1.15,1.16]),u*.15,v*.15))
    def strand(p,j,i):
        t=j/(len(rings)-1)
        a=math.tau*i/n+.33*math.sin(4*t)
        sheen=.76+.104*math.cos(6*a)+.055*math.cos(9*a+.75)+.155*math.sin(5*t)
        return shade(blend('514462',base,min(1,.05+1.77*t)),sheen)
    loft(rings,strand,n)

# Central knot and brush plume. The ponytail arcs back and forks at the tip.
for s in (-1,1):
    lock('b9b1c7',[(s*1,85,3),(s*10,86,6),(s*12,79,11),(s*5,73,13)],4.05,4.4)
    lock('d9cde0',[(0,85,3),(s*6,84,11),(s*7,78,12),(s*2,74,14)],3.32,3.05)
    lock(ash,[(s*9,77,-1),(s*10,75,-3),(s*10,72,-3),(s*8.03,68.33,-4)],1.33,2.1)
tress([(893,70,873,78,5,3),(905,53,879,54,6,3.2),(901,38,886,42,8,2),(892,33,891.9,33,10,.07)])
tress([(877,71,866,81,4,3),(867,41,848,78,5,4.72),(840,39,823,79,6,3.92),(820,49,815,69,6.6,2.4),(812,44,811.9,44,7,.07)],'cfc0cf')
tress([(883,74,861,79,3,3),(896,49,854,65,4,5.4),(879,26,855,46,6,4.2),(859,17,850,30,7,2.24),(839,22,839.1,22.1,8,.06)],'fff6ff')
tress([(879,73,859,77,1,2.5),(864,53,839,69,1,3.58),(841,55,822,70,1.9,2.58),(818,55,814,63,2.8,1.3),(812,47,811.9,47,4,.07)],'fbecf6')
tress([(874,67,865,76,-.39,1.85),(868,44,853,61,-1.52,3.49),(848,40,832,54,-2.11,2.33),(838,41,831,46,-1.23,1.42),(834,32,833.91,32,.9,.06)])
tress([(863,58,869,76,2,2),(837,67,847,83,3,3.3),(827,76,831,85,4,1.6),(818,78,818,78.1,5,.04)])
body(jade,[(85.6,3.85,4,2),(86.6,4.42,4.71,2.07),(88,4.33,4.4,2.52),(88.38,3.91,4.2,2.58),(89,4.35,4.7,2.84),(89.65,3.6,4,3.15)],18)
# Wind swept locks on both temples, mirrored before adding the asymmetric bangs.
for side in (-1,1):
    for j in range(2):
        lock(['a999b0','c6bbcc'][j],[(side*3,84,1),(side*10,83,-1),(side*12,77-j*3,5),(side*11,79-j*4,9)],3.52,4.3,n=14,steps=15)
    lock('b4a6bf',[(side*1,84,-4),(side*7,90,-3),(side*14,78,1),(side*13.7,81.8,3.6)],3.08,3.36,n=16,steps=16)
    def fringe(rows,base):
        if side==1: rows=[(1750-l,h,1750-u,v,z,d) for u,v,l,h,z,d in rows]
        tress(rows,base)

    fringe([(865,94,865,114,-5.8,3.1),(833,110,845,138,-6,4.93),(814,134,823,146,-6.9,2.81),(803,128,803,128.1,-5.5,.03)],silver)
    fringe([(851,119,857,126,-4.2,2.7),(829,126,840,141,-4.6,3.5),(821,149,839,152,-3.67,2.1),(838,159,838.1,159,-3.5,.05)],'c4b8ce')
tress([(882,84,878,109,-7.4,3),(851,83,859,106,-8.45,5.27),(832,104,846,127,-8,4.4),(818,117,824,133,-7.3,2.84),(806,115,806,115.1,-6,.04)])

tress([(875,108,882,79,-7,3.75),(894,118,903,84,-8.37,5.6),(913,126,920,101,-8.5,4.47),(931,121,933,104,-7.39,2.8),(942,105,941.92,104.91,-6.8,.03)])
tress([(875,107,881,80,-6,2.8),(901,124,901,89,-8.28,4.8),(916,145,929,126,-7.1,3.66),(921,161,931,147,-6,1.9),(920,173,920.1,173,-4,.04)])
tress([(859,113,854,91,-7.8,2.87),(872,109,875,79,-10.17,4.94),(881,119,894,96,-11,3.48),(881,139,894,121,-11.53,2.28),(874,144,874.1,144,-11.61,.04)],'fff8fb',28)
B=spine
body(dark,[(45,9.7,9.5),(51,8.6,9.92),(54,6.7,8.21),(58,5.49,5.6),(64,6.45,6.89)],18)
def waist(p,j):return (hips,spine,np.clip((p[1]-9)/17,0,1))
body(coat,[(4,14,10),(7,15.1,10.5),(16,14.72,9.61),(19,15.75,10.32),(24,14.87,9.75),(30,15,9.88),(36,16.35,10.3),(44,17.4,10.71),(49,16,9.35),(51,12,8.39),(52,7,6.88)],26,waist)
# Raised collar and crossed lapels.
# The collar is continuous across the back. Lower only the front edge.
collar=len(V)
body(navy,[(46,11,9),(49,12.5,9.75),(57.7,11.41,8.67),(58.68,10.77,8.36),(58.86,9.78,7.67),(57.7,9.25,7.3),(48,9,7.46)],36)
for k in range(collar,len(V)):
    x,y,z=V[k]
    V[k][1]-=13*max(0,-z/8.6)**3

for s in (-1,1):
    line(gold,[(s*10.31*math.sin(a),58.66-.12*math.sin(a),8.27*math.cos(a)) for a in np.linspace(0,1.6,15)],.48,7,axis=(0,1,0))
    points=[(10.32,58.6,0),(10.4,56,-5.9),(8.3,53,-9.21),(3.93,49,-10.54),(-.5,45,-11.1)]
    if s==1:points+=[(-7.3,38,-10.56),(-11.8,31,-7.15),(-13.39,24,-4.25),(-11,17,-5)]
    for c,width,shift in [(navy,3.04,0),('33435d',.75,1.96),(gold,.51,2.85)]:
        tube(c,[(s*(x-shift*.58),y+shift*.61,z-(1 if s>0 else -.49)-(1 if shift else 0),width,1.1 if not shift else .58) for x,y,z in points],10,waist)
# Padded asymmetric lower tunic flaps.
for side in (-1,1):
    rings=[]
    for t in np.linspace(0,1,12):
        y=14.5-(22.5-side*2.55)*t
        x=side*(6.1+2.62*t)
        rings.append((np.array([x,y,-7.44-1.79*t]),
                      np.array([-7.09-.16*t,side*1.1,-side*1.72]),np.array([0,0,2.31-.89*t])))
    loft(rings,navy,12,waist)
# Three raised overlapping turns of the obi.
body(moss,[(11,14,10),(12,15.26,10.5),(20,15.99,10.55),(21,15.2,10.2)],24,waist)
for i in range(3):
    knots=[]
    for a in np.linspace(0,math.tau,33):
        knots.append((15.08*math.sin(a),12.5+i*3+.87*math.sin(a*2+i),10.11*math.cos(a),1.65,2.2))
    tube([moss,lime,'ddf431'][i],knots,9,waist,axis=(0,1,0))
def crescent(cx,cy,z,r,angle,b=None):
    rows=[]
    for a in np.linspace(-2.23,2.23,22):
        width=.04+r*.264*(1-(a/2.25)**2)
        rows.append((cx+r*math.sin(a+angle),cy-r*math.cos(a+angle),z,width,width*.72))
    tube(gold,rows,10,b)
crescent(9.55,16,-11.65,3.95,-1.6,waist)
# Bind the two independent belt ends at the right edge of the silhouette.
for j in range(2):
    parent=hips
    x=13.52
    chain=[]
    for i in range(6):
        parent=bone('Scarf%d_%d'%(j,i),parent,x+7*i,15.5+j,4.36*j-2)
        chain.append(parent)
    def cloth(p,i):
        f=np.clip((p[0]-x)/7,0,5);k=min(int(f),4)
        return chain[k],chain[k+1],f-k
    tube(lambda p,k,i:shade(lime if j==0 else 'c7ed19',1 if i<4 else .89),
        [(x+(2.13-j*.23)*k,15.5+j,4.36*j-2,(2.93+.73*math.sin(.19*k))*min(1,(20.1-k)/5),.48) for k in range(21)],8,cloth)
# Folded crow feathers and moon stay visible while the boost wings retract.
B=spine
for s in (-1,1):
    for j in range(3):
        lock(['352c40','30283d','252033'][j],[(s*2,40,11),(s*7,39-j*1.4,12),(s*10,39-j*2.22,11),(s*(17.4-j*3.1),42-j*5,9)],2.2,1.32)
crescent(0,40,13.1,4.72,0)
gem=bone('Core',spine,0,40,13.87)
body((9,215,147,86),[(37.91,.1,.1,13.87),(42,2.36,1.74,13.87),(46.66,.1,.1,13.87)],4)
for s,side in [(-1,'R'),(1,'L')]:
    B=bone('Wing'+side,spine,s*5.6,39,12)
    for j in range(3):
        for col,h,shift,z in [(dark,1,0,0),(jade,.5,.26,-.81),((159,246,67,86),.125,.67,-1.31)]:
            tube(col,[(s*(5.6+x*(1-.12*j)),39+x*(.42-.32*j)+w*shift,12+z+j*1.62,w*h,d) for x,w,d in [(0,1,1),(12,4.3,1.3),(28,6.72,1.33),(48,5.4,.95),(63,2.89,.58),(71,.05,.1)]],8)
    arm=bone('UpperArm'+side,spine,17*s,44.3,0)
    elbow=bone('Forearm'+side,arm,19.2*s,23,0)
    hand=bone('Hand'+side,elbow,20.5*s,5,0)
    if s<0: sword_hand=hand
    def sleeve(p,i):return (arm,elbow,np.clip((28-p[1])/10,0,1))
    def limb(col,rows,b=None,n=14):
        body(col,[(y,w,d,z,x*s) for y,x,w,d,z in rows],n,b)
    limb(jade,[(25,19.3,5.6,6,0),(28,19.6,7.26,7.54,.25),(30,19.75,7.62,7.54,.34),(34,19,6.47,6.86,0),(38,18.44,6.62,6.9,.5),(44,17.42,5.92,6.42,0),(48,16,4.33,5,0)],sleeve)
    limb(coat,[(42.2,17.9,6.53,7.58,.3),(44,17.5,7.07,7.95,.1),(47.3,16.23,7.4,8,0),(49,15.71,6.34,7,0),(51,13,3.45,4,0)],arm)
    limb(dark,[(18.47,19.4,4.62,4.95,0),(20,19.5,6.3,6.22,0),(22.5,19.4,6.57,6.36,0),(23.68,19.44,5.77,6.1,0),(25,19.5,6.88,6.95,0),(27,19.5,6.71,6.86,0),(28.75,19.3,6.6,6,0)],sleeve)
    limb(cream,[(4,20.5,3.2,3.23,0),(10,20,3.55,3.67,0),(17,19.36,4.45,4.33,0),(22,19.3,4.28,4.7,0)],elbow)
    for i in range(3):
        limb('eed6c2',[(y,20-.27*i,3.84+.27*i,3.89+.26*i,0) for y in (8+i*3.8,9+i*3.8)],elbow)
    limb(belt,[(2,20.51,3.61,3.83,0),(4,20.44,3.97,4.2,0),(7.75,20.45,4.19,4.25,0),(8.49,20.45,4.04,4.17,0)],elbow)
    ball(dark,s*20.66,.53,0,3.42,5.59,4.28)
    ball(gold,s*23.81,1.19,0,.41,1.95,1.24)
    for i in range(4):
        z=-2.82+i*1.85
        y=-3.8+.42*abs(i-1)+(1.48 if s==1 and i>=2 else 0)
        ball(belt,s*20.73,y+1.25,z,2.79,2.71,1.21,9,6)
        if s==1 and i<2:continue
        tube(light,[(s*21,y,z,1.2,1.04),(s*20.8,y-1.21,z,1.36,1),(s*19,y-2.4,z,1.26,.96),(s*17.7,y-1.97,z,.68,.82)],9)
    ball(light,s*18.58,-1.65,-3.56,2.02,2.11,1.42)
    ball(belt,s*18.46,.22,-3.05,2.05,2.68,1.6)
    if s==1:
        seal=bone('SealFingers',hand,20.45,-3.46,-1.85)
        for i in range(2):
            z=-2.86+i*2.02
            tube(light,[(20.45,-3.26,z,1.17,1.07),(20.44,-5,z,1.12,1.04),(20.33,-8.75-i*.44,z,.94,.95),(20.24,-9.63-i*.44,z,.69,.65),(20.2,-9.89-i*.44,z,.2,.24)],10)
    thigh=bone('Thigh'+side,hips,s*7.54,0,0)
    shin=bone('Shin'+side,thigh,s*8.09,-37,-1)
    foot=bone('Foot'+side,shin,s*8.1,-73,0)
    def trouser(p,i):
        if p[1]>-8:return hips,thigh,np.clip((7-p[1])/15,0,1)
        return thigh,shin,np.clip((-p[1]-31)/12,0,1)
    limb(pants,[(-65,8.1,4.44,4.58,.5),(-62,8,5.5,5.7,.5),(-60,8,6.7,6.65,0),(-58,8.16,7.35,7.12,.3),(-55,8.39,8.04,7.84,.56),(-50,8.5,7.46,7.33,.25),(-45,8.65,7.38,7.33,.15),(-39,8.3,7.68,7.48,-1),(-37,8.4,7.35,7.59,-1.13),(-34,8.43,7.28,7.01,-.88),(-31,8.3,7.63,8.31,-.25),(-27,8.47,8.12,8.36,-.03),(-19,8.2,9.32,9.44,.32),(-11,8,9.41,9.93,.12),(-4,7.55,9.02,10,0),(3,7.2,7.75,9.36,.04),(7.3,6.8,6.55,8.43,0)],trouser,18)
    if s<0:
        limb(belt,[(-23,15.56,2.32,4.4,-2),(-21,15.77,3.07,5.5,-2),(-10.5,15.77,3.33,5.93,-2),(-9,15.65,2.36,5.33,-2)],thigh,10)
        limb('413452',[(-15,16.23,3.6,6.38,-2),(-10.7,16.23,3.62,6.16,-2),(-9,16.1,2.8,5.34,-2)],thigh,10)
        limb(gold,[(-15.6,17,1.7,.66,-7.84),(-13.3,17,1.7,.66,-7.84)],thigh,8)
    limb(navy,[(-67,8.1,4.46,4.6,.22),(-66.4,8.1,4.85,4.96,.18),(-62.51,8.1,5.49,5.83,.25),(-61.62,8.1,5.41,5.63,.25)],shin)
    limb(cream,[(-72,8.1,3.8,4.19,0),(-65.5,8.1,4.06,4.04,0)],shin)
    # Sneakers with sculpted toe roll, heel counter, straps and glowing tread.
    for col,rows in [
        (cyan,[(-85,6.1,12.8,-4.87),(-84.34,6.67,13.76,-4.88),(-82.92,6.82,13.93,-4.92)]),
        (cream,[(-83.32,6.87,13.93,-4.93),(-82.66,7.48,14.63,-5),(-80.2,7.67,14.77,-5.1),(-79.15,7.32,14.24,-5.05)]),
        (belt,[(-80,7.26,14.14,-5),(-77.35,7.43,13.5,-5.04),(-75,6.96,11.3,-4.47),(-73,6.31,9.45,-1.83),(-69,5.69,6.91,.57)]),
        (cream,[(-71.5,5.99,7.92,.1),(-69,6.31,7.61,.25),(-67.6,6.08,7.12,.32),(-67,4.53,5.71,.4)])]:
        limb(col,[(y,8.1,w,d,z) for y,w,d,z in rows],foot,20)
    ball(cream,s*8.12,-78.6,-13,6.72,3.6,6.32,16)
    ball(navy,s*8.1,-70.79,-6.48,4.68,5.96,2.07)
    tube(lime,[(s*(8.1+x),-73+.21*x,z,2.04,1.14) for x,z in [(-6.5,-5),(-5,-9),(0,-12.63),(5,-9),(6.5,-5)]],10)
    for j in [-1,1]:
        ball(cream,s*8.1+j*6.35,-75,1,1.23,4.23,4.4)
    for z in [-12,-5,2]:
        ball('158d90',s*8.1,-84.97,z,4.02,.24,.66,10,5)
B=hips
body(pants,[(-6,6.9,5.4),(-2,11.34,8.07),(1,13.55,9.33),(7,13.21,8.71)],22)
body(navy,[(5.16,13.8,9),(6.25,14.16,9.45),(9.5,13.43,8.88),(10,13.22,8.71)],24)

# Short blade through the closed right fist, pointing along local -Z.
# Keep the grip, crescent guard and bevel on the existing hand bone.
def dagger(c,rows,n=12):
    loft([(np.array([-20.1,y-2,-length]),np.array([w,0,0]),np.array([0,h,0]))
          for length,y,w,h in rows],c,n,sword_hand)
dagger(navy,[(-9,0,1.6,1.6),(8,0,1.6,1.6)])
dagger(gold,[(-10,0,1.4,1.4),(-9,0,2.6,2.6),(-7,0,2.3,2.3)])
dagger(cyan,[(-11,0,.2,.2),(-10,0,1.6,1.6),(-9.4,0,1.7,1.7)],6)
dagger(gold,[(5,0,2,4),(6,0,2.6,7.4),(7.6,0,2.6,7.4),(8,0,2,4)])
dagger(jade,[(7.8,0,2.3,4.7),(10,0,2,4.3),(11,0,1.6,3.4)],8)
edge=(207,255,252,155)
steel=(86,160,193,56)
dagger(lambda p,j,i: [steel,cyan,edge,cyan,steel,'394874',edge,'394874'][i],
       [(10,0,1.6,3.9),(14,0,1.6,4.6),(40,.3,1.15,3.6),(48,.9,.8,2.9),(58,3,.04,.05)],8)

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
    with (Path(sys.argv[1])/'saku.bin').open('wb') as out:
        def pack(fmt,*args):out.write(struct.pack('<'+fmt,*args))
        pack('iii',len(bones),len(V),len(F)*3)
        for name,parent,xyz in bones:
            pack('B',len(name));out.write(name.encode());pack('i3f',parent,*(np.array(xyz)*.006))
        for v,n,c,w in zip(vs,normals,C,W):
            pack('6f4B2Bf',*v,*n,*c,*w)
        out.write(face_uv().astype("<f4").tobytes())
        out.write(idx.astype('<i4').tobytes())
