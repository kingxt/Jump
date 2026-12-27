"""Echo Bat mesh source. Units cm, Y up, -Z forward, origin at pelvis.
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
coat='fff4ff'; cream='f9edff'; white='ffffff'; navy='271937'
pants='34234b'; soft='5f407b'; belt='482359'; dark='181125'
purple='8332be'; violet='592594'; gold='ffb424'; skin='f4a388'; light='ffccb5'
hair='301751'; mint=(18,238,209,130); cyan=(23,255,234,205)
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
            -.23*fade(x-5.35,y-65.9,2.07,1.57)     # cheek
            -.21*fade(x-4.4,y-70.9,3.3,.94)
            -.86*fade(x,y-66.37,1.06,2.48)         # bridge
            -1.17*fade(x,y-64.63,1.18,.84)         # tip
            -.88*fade(x-1.21,y-64.26,.67,.59)
            -.26*fade(x,y-64.03,.37,.46)
            -.19*fade(x,y-62.11,2.65,1.23)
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

# Ribbons parameterized from the lower to upper contour, with a shallow
# curved relief. Keep the linework visible at the scale of the selection card.
ink_begin=len(V)
def patch(xs,limits,depth,pigment,side=1,steps=3):
    lower=len(V)
    for x in xs:
        lo,hi=limits(x)
        for i in range(steps+1):
            t=i/steps
            y=lo+(hi-lo)*t
            z=surface(x,y)-depth(x,y,t)
            k=len(V)
            emit((side*x,y,z),pigment(x,y,t) if callable(pigment) else pigment,head)
            if i and k>lower+steps:
                j=k-steps-1
                F.extend([(j-1,j,k),(j-1,k,k-1)] if side>0 else [(j-1,k,j),(j-1,k-1,k)])
def stroke(points,pigment,side=1,offset=.09,base=None):
    xx,yy,rr=np.array(points).T
    def limits(x):
        y=np.interp(x,xx,yy); r=np.interp(x,xx,rr)
        return y-r,y+r
    patch(np.linspace(xx[0],xx[-1],22),limits,
          lambda x,y,t:offset+(base(x,y) if base else 0),pigment,side,1)
def eye_edges(x):
    t=min(1,max(0,(x-1.94)/5.62))
    mid=67.20+1.04*t
    return mid-1.05*math.sin(math.pi*t)**.94,mid+1.43*math.sin(math.pi*t)**.89
def cornea(x,y):
    return .11+.42*fade(x-4.56,y-68,2.17,1.53)
def disc(x,y,rx,ry,c,h,s):
    def limits(u):
        d=ry*math.sqrt(max(0,1-((u-x)/rx)**2))
        bottom,top=eye_edges(u)
        return max(bottom,y-d),min(top,y+d)
    patch(np.linspace(x-rx,x+rx,17 if rx>.5 else 9),limits,lambda u,v,t:h+cornea(u,v),c,s,4 if rx>.5 else 2)
for s in [-1,1]:
    patch(np.linspace(1.94,7.56,24),eye_edges,lambda x,y,t:cornea(x,y),
          lambda x,y,t:blend('f3e8df','764955',min(.88,t**2*.68+.40*abs(x-4.55)/2.8)),s,5)
    disc(4.33,68.06,1.43,1.57,'15132b',.052,s)
    disc(4.33,68.02,1.24,1.39,lambda x,y,t:blend('75f0e8','183758',t**1.07),.099,s)
    disc(4.33,68.15,.81,.92,'0e0b22',.147,s)
    disc(4.33-.48*s,68.54,.32,.31,white,.20,s)
    disc(4.33+.57*s,67.37,.145,.135,mint,.20,s)
    stroke([(1.86,67.21,.05),(2.55,67.98,.15),(3.38,68.67,.24),(4.56,69.13,.29),
            (5.46,69.18,.36),(6.44,68.94,.41),(7.32,68.78,.39),(8.43,69.37,.014)],'170d1e',s,.245,cornea)
    stroke([(5.91,68.86,.11),(6.76,68.33,.33),(7.37,68.31,.26),(8.22,68.66,.01)],'210e21',s,.22,cornea)
    stroke([(1.94,67.20,.034),(3.57,66.67,.062),(4.98,66.72,.085),
            (6.13,67.21,.089),(7.16,67.99,.16),(7.58,68.37,.16)],'5e2c3b',s,.14,cornea)
    stroke([(1.49,70.16,.29),(1.77,70.28,.46),(3.07,70.79,.49),(4.91,71.42,.42),
            (5.77,71.5,.38),(6.51,71.48,.28),(7.24,71.14,.21),(7.97,70.44,.01)],'33162b',s,.145)
    stroke([(.50,64.02,.012),(.71,64.13,.131),(.96,64.17,.17),(1.22,64.14,.148),(1.39,64.02,.01)],'8b443e',s,.044)
    for i in range(3):
        x=6.53-i*1.19; y=65.45+.17*i; r=.34-.061*i
        ball(cyan,s*x,y,surface(x,y)-.077,r,r*1.08,.18,8,5)
# Cupid's bow, warm coral lip and curved smile line.
def smile(x):
    return 61.77+.54*(abs(x)/3.57)**2.58
def lip(x,upper):
    w=max(0,1-(x/3.57)**2)
    return smile(x)+w*(.56+.20*fade(abs(x)-.82,0,.64,1) if upper else -1.23*w**1.29)
for upper in [True,False]:
    def limits(x):
        return (smile(x),lip(x,True)) if upper else (lip(x,False),smile(x))
    patch(np.linspace(-3.57,3.57,41),limits,lambda x,y,t:.065+(.27+.26*math.sin(math.pi*t))*(1-(x/3.57)**2),
          (lambda x,y,t:blend('94192c','da5553',t)) if upper else
          (lambda x,y,t:blend('ad263d','fc776c',math.sin(math.pi*t))),steps=5)
patch(np.linspace(-3.63,3.63,35),lambda x:(smile(x)-.134,smile(x)+.104),
      lambda x,y,t:.153+.40*(1-(x/3.63)**2),'731e32',steps=1)
ink_end=len(V)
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
        f=.06+.51*sheen+.29*ridge+.23*sheen*ridge+.22*u**3+.16*math.cos(across*10+u*3)
        return blend(base,glint,max(0,min(1,f)))
    tube(streak,rings,n)
deep='211138'; iris='492175'; lilac='9960bc'
body(deep,[(56.5,5,4,6),(58,10.3,6,5),(63,12.6,8,4),(70,12.6,9,3),(74,12.2,9,.95),(77,12,10.3,.6),(81,10,9,0),(83.4,6,6,0),(84.7,1,1,0)],32)
# Veer across the centre seam at the nape.
strand([(4,79,6,2,2),(1,70,10,5,4),(-1,63,10,5,3.52),
        (1,59,9,2.5,2.13),(1.54,56.42,7,.05,.07)],deep,'673886',3,14)
strand([(-3,75,8,2,2),(-6,70,10,4,3.1),(-6,64,11,3.82,2.35),
        (-4,59,10,1.75,1.62),(-4.44,56.97,9,.03,.08)],deep,'642f87',3,14)
strand([(1,81,6,3,2),(6,75,9,4,3.2),(6,68,11,4.15,2.34),
        (3,62,11,2.41,1.84),(4.2,57.84,9,.04,.08)],deep,'76429c',3,14)
strand([(-4,82,5,1.95,1.9),(-4,76,9,3.9,3.5),(-.5,71,12,3.6,3.34),
        (5,68,13,2.54,2),(10.67,69.4,12,.05,.06)],deep,'754299',3,14)
for s in (-1,1):
    def side_lock(guide,base=deep,glint='684094'):
        strand([(s*x,y,z,w,d) for x,y,z,w,d in guide],base,glint,3,12)
    # Face framing tendrils. Flip the lower ends forward around the cups.
    side_lock([(7,76,-3,2,2),(9.35,71,-4,1.58,2),(9.18,66,-5.3,1.11,1.44),
               (8.85,62,-5.04,.87,1.23),(9.6,59.8,-4.83,.05,.05)])
    side_lock([(6,69,5,4,4),(10,65,5,4,4.7),(11,60,2,2.57,3.28),
               (9,57,1.3,1.18,2.3),(8.4,55.2,1.2,.05,.05)])
    # The stacked back sections fan outward in shallow S curves.
    side_lock([(5,67,9,3.4,3),(11,64,9,4,3.8),(15,60,7,1.98,2.1),(17,58.4,6,.06,.07)])
    for j in range(3):
        y=61+4.21*j+s*.45
        side_lock([(4,y+5,7,2,2.2),(9,y+2,9,4.1,3.2),(14,y-.6,8,3.18,2.84),
                   (17.25+j*.57,y-1.22,7,1.26,1.65),(19.05+j*.83,y+1.34,7,.04,.04)],
                  ['241033','271241','2e1455'][j],['743ea1','9750b8','ae73cd'][j])
    side_lock([(0,81,5,2.4,3),(4,78,9,4.4,4),(10,74,10,3.4,3),
               (15,73,9,1.8,1.7),(18.3,74.3,7,.05,.05)],deep,lilac)
    # Tapered receiver shells with luminous inset panels.
    for col,w,z,lift in [(iris,5.25,.4,0),(navy,4.72,-.41,.56),(mint,3.78,-1.23,1.58),('0b4453',2.42,-2.01,2.93)]:
        body(col,[(75.3+lift,w*.14,.91,z,s*14),(77.7+.61*lift,w*.61,1.25,z,s*12.42),
                  (80.5,w*.94,1.34,z,s*11.56),(83,w*.84,1.27,z,s*12.36),(87-lift*.46,w*.53,1.01,z,s*14.14),
                  (92.2-1.56*lift,w*.1,.39,z,s*(15.58-lift*.45)),
                  (92.5-1.56*lift,.07,.07,z,s*(15.65-lift*.45))],12)
    def band(a,r):
        return (s*12.32*math.sin(a),70.4+13.43*math.cos(a),-3.72-2*math.sin(a),r)
    tube(navy,[band(a,1.25) for a in np.linspace(-.015,1.54,18)],14)
    for a,b in [(.65,.81),(1.05,1.33)]:
        tube(gold,[band(t,1.35) for t in np.linspace(a,b,5)],12)
    # Cant the transducers forward so their rings also read at the front.
    first=len(V)
    for col,x,r,w in [(navy,12,6.1,3.05),(soft,13.64,5.8,2.1),(dark,14.75,5.32,1.98),(cyan,15.8,4,1.44),(hair,16.32,3.4,1.24),(mint,16.87,1.96,1.04),(navy,17.24,1.38,.84)]:
        ball(col,s*x,65.44,-1,w,r,r,16,10)
    for j in range(first,len(V)):
        x,y,z=V[j]
        V[j]=(s*(12+.946*(s*x-12)+.324*(z+1)),y,-1.63-.324*(s*x-12)+.946*(z+1))
# Sweeping right-to-left bangs and a lifted, off-centre part.
strand([(-2,77.51,-6,2.21,2.4),(-5.4,78,-7.3,2.94,3.1),(-9,74,-6.6,1.94,2.16),
        (-12.62,71.66,-6.42,.08,.07)],'241341','864eb4')
strand([(-2.45,76.25,-8.56,1.26,1.22),(-5.23,76.89,-9.3,2.1,1.87),(-8.15,73,-8.05,1.48,1.52),
        (-11,71.65,-6.45,.04,.04)],'24103f','6b3591')
strand([(-3.21,77.1,-9,.88,1.54),(-2.1,80.15,-9,2.25,2.25),(1.65,81.36,-8,2.6,2.9),
        (6,80.08,-6.2,2.81,2.87),(9.33,75.41,-5.4,2.06,2.31),(10.8,70,-5,.1,.1)],'1c1036','724294')
strand([(-3.59,76.39,-10.1,.56,.62),(-1.68,78.51,-11,1.97,1.47),(1.61,78.34,-11.54,2.52,1.94),
        (5.69,75.49,-10,2.58,2.24),(9.83,71.14,-7.63,.06,.06)],'211337','603288')
strand([(-4.12,76.6,-9.84,.12,.16),(-6.41,75.54,-10.19,.74,.67),(-8.4,73.3,-9.3,.74,.64),
        (-11.81,72.12,-7.19,.04,.04)],'321751','9253b9')
strand([(-4.01,76.26,-9.76,.13,.13),(-3.86,79.01,-10.24,.98,1.08),(-1.2,81.02,-9.46,1.16,1.36),
        (2.61,81.72,-8.37,.08,.08)],'301650','8545a7')
# Three separate mint tips: a short flyaway, a cheek sweep and a curled fringe.
strand([(-1.88,81.28,-10.7,.09,.1),(2.79,80.58,-11.3,1.12,1.2),(6,78.07,-10.3,1.34,1.29),
        (8.55,76.33,-9.51,.72,.86),(10.5,76.11,-8.6,.05,.05)],'098889','61fff1')
strand([(-2.22,81.19,-11.31,.08,.1),(1.95,79.85,-12.17,1.81,1.39),(5.81,75.62,-11.44,2.16,1.77),
        (8.66,71.44,-10.31,1.41,1.2),(12.54,67.45,-8.23,.05,.05)],'048884','66fff2')
strand([(-2.32,81.21,-11.27,.05,.06),(.77,79.54,-13.16,1.08,.9),(2.7,76.2,-13.24,1.23,.94),
        (3.19,73.59,-12.54,.8,.58),(2.23,71,-11.59,.045,.05)],'088780','83fff4')
B=spine
body(lambda p,j,i: [skin,'dc9175','934d46','733337'][j],
     [(48,5.7,5.4),(54.7,4.4,4.4),(57.3,4.15,4.08),(61,4,4)],16)
def waist(p,j):return (hips,spine,np.clip((p[1]-9)/17,0,1))
body(coat,[(12,13,9),(15,15,10),(19,15,10),(27,13,8.9),(36,15.5,11.3,-.55),(41,16.2,11.1,-.55),(46,16,9.5),(51,10,7),(52,6,6)],26,waist)
body(violet,[(8.3,13.7,9.1),(9,14,9.5),(14,14.35,9.63),(15,14,9.44)],26,waist)
for s in [-1,1]:
    line(violet,[(s*7.2,18,-8.94),(s*11,23.2,-6.39)],.77,9,waist)
    ball(purple,s*13,45,0,5.95,6.34,8.27,16)
    tube(belt,[(s*x,y,z,1.31,.99) for x,y,z in [(14,24,0),(14,31,-5),(12.5,36,-7.2),(10.7,43,-8.7),(10.3,49,-6),(11,51,-2),(11,51,4),(9,47,8),(6,41,10.5)]])
for col,r,z in [(belt,.95,0),(gold,.38,-.73)]:
    line(col,[(0,y,p+z) for y,p in [(9,-9.5),(14,-9.6),(19,-10),(27,-9),(36,-11.85),(41,-11.67),(46,-9.51),(49,-9.1)]],r,8,waist)
body(gold,[(39,1.85,.58,-13.3),(40,1.84,.64,-13.3),(46,.91,.66,-11.7)],8)
# Open upturned collar with two brass clips
for col,y,r in [(navy,50,3.55),(belt,54.4,2.33),(soft,56.2,.65)]:
    tube(col,[(11*math.sin(t),y-7*max(0,math.cos(t))**6,-9.6*math.cos(t),r,2.4) for t in np.linspace(.32,5.96,31)],9,axis=(0,1,0))
for s in [-1,1]:
    tube(gold,[(s*6.7,49,-10,1.29,.58),(s*7.4,52.4,-9.75,1.25,.65)])
# Cloth pennants. Seamless weighted sections with independent joints.
tails=[]
for j in range(2):
    parent=spine
    x=(-1 if j==0 else 1)*8.7
    chain=[]
    for i in range(6):
        parent=bone('Scarf%d_%d'%(j,i),parent,x+11*i,53,8.5)
        chain.append(parent)
    tails.append(chain)
    def cloth(p,i):
        f=np.clip((p[0]-x)/11,0,5); k=min(int(f),4)
        return chain[k],chain[k+1],f-k
    tube(lambda p,k,i:shade(mint,1 if i<4 else .89),
        [(x+2.25*k,53,8.5,(1.68+.24*j+math.sin(k*.47)*.46)*min(1,(20.1-k)/5),.45) for k in range(21)],8,cloth)
# Speaker and webbed wings. Membrane sections meet at each scallop.
B=spine
for col,z,r,d in [(belt,11,9.1,3),(soft,12.4,8.21,2.6),(dark,13.5,7.4,2.2),(cyan,14.6,6,1.85),(hair,15.36,5,1.64)]:
    ball(col,0,39,z,r,r,d,24,14)
gem=bone('Core',spine,0,39,16)
ball(mint,0,39,16.51,3,3,1.52,18)
ball(navy,0,39,17.4,2.08,2.08,1.16,18)
def wing(s,span,lift,z):
    def at(x,y):return (s*(5.6+x*span),39+y*span+x*lift,z+span*x*.1)
    for j in range(3):
        rings=[]
        for t in np.linspace(0,1,11):
            x=(j+t)/3
            top=.11*math.sin(math.pi*x)+.1
            bottom=-.52+.37*x+.14*math.sin(math.pi*t)
            a=np.array(at(x,top)); b=np.array(at(x,bottom))
            rings.append(((a+b)/2,(a-b)/2,np.array([0,0,-s*.8])))
        loft(rings,[violet,purple,'a247dc'][j],8)
        x=j/3
        line(navy,[at(.16,.1),at(.13+x*.56,-.01),at(x,-.52+.37*x)],.89)
    line(belt,[at(x,.11*math.sin(math.pi*x)+.1) for x in np.linspace(0,1,11)],1.32)
    if span>30:line(mint,[at(x,.11*math.sin(math.pi*x)+.115) for x in np.linspace(0,1,11)],.77)
for s,side in [(-1,'R'),(1,'L')]:
    B=spine
    wing(s,19,-12,12.8)
    B=bone('Wing'+side,spine,s*5.6,39,12)
    wing(s,66,17,12)
    arm=bone('UpperArm'+side,spine,17*s,44.3,0)
    elbow=bone('Forearm'+side,arm,19.2*s,23,0)
    hand=bone('Hand'+side,elbow,20.5*s,5,0)
    def sleeve(p,i):return (arm,elbow,np.clip((28-p[1])/10,0,1))
    def limb(col,rows,b=None,n=14):
        body(col,[(y,w,d,z,x*s) for y,x,w,d,z in rows],n,b)
    limb(coat,[(20,19.4,4.6,4.8,0),(21,19.4,5.8,5.73,0),(23,19.3,6.26,6,0),(24,19.6,8.3,8.62,.25),(26,19.75,8.66,8.4,.34),(27.4,19,7.43,7.6,0),(29.7,19.44,6.62,6.9,.5),(34,18.8,7.88,7.98,.5),(38,18.28,6.42,6.82,.34),(44,17.42,5.92,6.42,0)],sleeve)
    limb(purple,[(37.85,18.28,6.88,7.59,.34),(45.8,17.51,6.74,7.4,0),(48.8,17.1,4.42,5.47,0),(50,16.3,2.2,3.32,0)],arm)
    limb(violet,[(18.86,19.4,4.86,4.95,0),(19.7,19.5,6.3,6.22,0),(21.62,19.4,6.45,6.36,0),(22.6,19.44,5.8,6.1,0)],sleeve)
    limb(light,[(4,20.5,3.2,3.23,0),(10,20,3.55,3.67,0),(17,19.36,4.45,4.33,0),(22,19.3,4.28,4.7,0)],elbow)
    limb(belt,[(2,20.51,3.61,3.83,0),(4,20.44,3.97,4.2,0),(7.75,20.45,4.19,4.25,0),(8.49,20.45,4.04,4.17,0)],elbow)
    ball(dark,s*20.66,.53,0,3.42,5.59,4.28)
    ball(purple,s*22.35,1.19,-2,1.68,2.37,2)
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
        tube([violet,soft][j],[(s*x,y-j*7,z,w,.53) for x,y,z,w in [(9.9,-18,-9.02,.13),(12.69,-10,-8.21,1.55),(14.83,-5,-5.58,.91),(15.2,-1,-3.48,.11)]],7,trouser)
    limb(navy,[(-67,8.1,4.46,4.6,.22),(-66.4,8.1,4.85,4.96,.18),(-62.51,8.1,5.49,5.83,.25),(-61.62,8.1,5.41,5.63,.25)],shin)
    limb(light,[(-72,8.1,3.8,4.19,0),(-65.5,8.1,4.06,4.04,0)],shin)
    # Padded knees and cargo pockets
    limb(purple,[(-43,8.4,1.2,1,-7.8),(-37,8.4,5.37,2.2,-8.4),(-33,8.4,4.16,1.64,-8.1),(-32,8.4,2,1,-8)],trouser,8)
    limb(soft,[(-24,16,1.3,3,0),(-23,16,2.4,5,0),(-10,16,2.4,5,0)],thigh,8)
    limb(belt,[(-15,16.8,2.25,5.1,0),(-10,16.8,2.25,5.1,0)],thigh,8)
    limb(gold,[(-16,18.7,.9,1.45,0),(-13,18.7,.9,1.45,0)],thigh,8)
    # Sneakers with sculpted toe roll, heel counter, straps and glowing tread.
    for col,rows in [
        (cyan,[(-85,6.1,12.8,-4.87),(-84.34,6.67,13.76,-4.88),(-82.92,6.82,13.93,-4.92)]),
        (cream,[(-83.32,6.87,13.93,-4.93),(-82.66,7.48,14.63,-5),(-80.2,7.67,14.77,-5.1),(-79.15,7.32,14.24,-5.05)]),
        (purple,[(-80,7.26,14.14,-5),(-77.35,7.43,13.5,-5.04),(-75,6.96,11.3,-4.47),(-73,6.31,9.45,-1.83),(-69,5.69,6.91,.57)]),
        (cream,[(-71.5,5.99,7.92,.1),(-69,6.31,7.61,.25),(-67.6,6.08,7.12,.32),(-67,4.53,5.71,.4)])]:
        limb(col,[(y,8.1,w,d,z) for y,w,d,z in rows],foot,20)
    ball(cream,s*8.12,-78.6,-13,6.72,3.6,6.32,16)
    ball(purple,s*8.1,-70.79,-6.48,4.68,5.96,2.07)
    for j in range(2):
        tube(gold,[(s*(8.1+x),-74.3+3.53*j-.09*x,z+4.53*j,1.74,1.13) for x,z in [(-6,-8.16),(-4,-13.5),(0,-15.1),(4,-13.5),(6,-8.16)]],8)
    for j in [-1,1]:
        ball(cream,s*8.1+j*6.35,-75,1,1.23,4.23,4.4)
        ball(purple,s*8.1+j*7.33,-74.5,1,1,2.17,2.17)
    for z in [-12,-5,2]:
        ball('158d90',s*8.1,-84.97,z,4.02,.24,.66,10,5)
B=hips
body(pants,[(-6,6.9,5.4),(-2,11.34,8.07),(1,13.55,9.33),(7,13.21,8.71)],22)
body(navy,[(5.16,13.8,9),(6.25,14.16,9.45),(9.5,13.43,8.88),(10,13.22,8.71)],24)
for s in [-1,1]:
    line(soft,[(s*1.12,7.8,-9.45),(s*2.87,5.27,-9.32),(s*2.78,.97,-10.27),(s*3,-4.3,-9.17)],.53)
    ball(gold,s*3,-4.3,-9.28,.48,.96,.5)
# Match the drawing's eye-to-chin distance (about 1.37 pupil spacings).
# Map the skin and the lip/eye surfaces together, without moving the head joint.
def face_height(y):
    return np.interp(y,[57.5,61.77,64.63,66.6,68.06,70,83],
                       [56.04,60.61,63.81,66.52,68.06,70,83])

def geometry():
    pos=np.array(V,dtype=float)
    face=pos[face_begin:ink_end]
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
    for k in range(face_begin,ink_begin):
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
    # Blend facial linework into the surrounding skin normals to avoid
    # specular edges on fine lashes at oblique camera angles.
    paint=normals[ink_begin:ink_end]
    paint[:]=paint*.22+np.array([0,0,-.78])
    paint[:,0]+=pos[ink_begin:ink_end,0]*9
    paint/=np.linalg.norm(paint,axis=1)[:,None]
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
    # Average nearby samples on the skin rings only. The eye and lip
    # graphics are separate surfaces and must keep their sharp edges.
    skin_ao=ao[face_begin:ink_begin].reshape(-1,len(angles))
    for _ in range(3):
        rows=np.pad(skin_ao,((1,1),(0,0)),mode='edge')
        skin_ao[:]=(2*skin_ao+rows[2:]+rows[:-2]+np.roll(skin_ao,1,1)+np.roll(skin_ao,-1,1))/6
    skin_ao[:]=.52+.48*skin_ao
    ao[ink_begin:ink_end]=.72+.28*ao[ink_begin:ink_end]
    for i in range(len(pos)):
        if allowed[i] and not C[i][3]:C[i]=shade(C[i],ao[i])

if __name__=='__main__':
    vs,normals,idx=geometry()
    bake_shading(vs,normals)
    print(len(bones),'bones',len(V),'vertices',len(F),'triangles')
    assert np.isfinite(vs).all() and np.isfinite(normals).all()
    with (Path(sys.argv[1])/'echo.bin').open('wb') as out:
        def pack(fmt,*args):out.write(struct.pack('<'+fmt,*args))
        pack('iii',len(bones),len(V),len(F)*3)
        for name,parent,xyz in bones:
            pack('B',len(name));out.write(name.encode());pack('i3f',parent,*(np.array(xyz)*.006))
        for v,n,c,w in zip(vs,normals,C,W):
            pack('6f4B2Bf',*v,*n,*c,*w)
        out.write(idx.astype('<i4').tobytes())
