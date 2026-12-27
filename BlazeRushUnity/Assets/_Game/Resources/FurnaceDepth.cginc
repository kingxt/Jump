// The background is an oblique view down a volcanic shaft. Screen distance
// from the vent is exponential in depth so nearer strata move faster.
float4 _Focus; // runner in camera-relative units, model scale, cord opacity
float4 _Bend; // signed displacement and fraction along the span
float4 _Cord;  // endpoints in the same space

float distanceSquared(float2 p,float2 a,float2 b)
{
    float2 ab=b-a;
    float2 d=p-a-ab*saturate(dot(p-a,ab)/max(1.,dot(ab,ab)));
    return dot(d,d);
}

half quietZone(float2 world)
{
    float2 delta=(world-_Focus.xy)/(float2(86,110)*_Focus.z);
    half mask=1-smoothstep(.06,1,dot(delta,delta));
    if (_Focus.w>0)
    {
        // Follow both sides of the bend, including the inverted release wave.
        float2 joint=lerp(_Cord.xy,_Cord.zw,_Bend.y)-float2(0,_Bend.x);
        float d2=min(distanceSquared(world,_Cord.xy,joint),distanceSquared(world,joint,_Cord.zw));
        mask=max(mask,_Focus.w*exp2(-d2/1080));
    }
    return mask;
}

half3 furnaceDepth(float2 p)
{
    float2 world=float2(180+360*(p.x-.5),_View.y*(p.y-.5));
    float climb=(_View.w-320)*.000125;
    float travel=_View.w*.00053;
    half cool=.5-.5*cos(6.2831853*climb);
    float2 q=float2(p.x-.5,(p.y-.138)*2.59);
    q.x+=.038*sin(travel*1.23+.55*q.y)+.035*q.y;
    float r=max(.0001,length(q));
    float angle=atan2(q.y,q.x)*.15915494+.5;
    float z=log2(r+.037)+travel;
    float2 cylinder=float2(angle,z*.32);
    // Unwrap the screen derivatives across the atan2 seam. Otherwise the
    // texture sampler selects its coarsest mip along a horizontal line.
    float2 dx=ddx(cylinder),dy=ddy(cylinder);
    dx.x-=round(dx.x);
    dy.x-=round(dy.x);
    half4 rock=tex2Dgrad(_Noise,cylinder*float2(2,1),dx*float2(2,1),dy*float2(2,1));
    half4 fractures=tex2Dgrad(_Noise,cylinder*float2(5,2.7)+.015*rock.r,dx*float2(5,2.7),dy*float2(5,2.7));
    half rough=tex2Dgrad(_Noise,cylinder*float2(1,.63),dx*float2(1,.63),dy*float2(1,.63)).r;
    float cut=z*1.84+.76*(rough-.5)+.30*(rock.r-.5)+.19*(rock.b-.5)+.07*(fractures.r-.5);
    float lip=frac(cut);
    half slope=smoothstep(0,.075,lip)*(1-smoothstep(.075,.94,lip));
    half ridge=1-smoothstep(.0,.058,abs(lip-.072));
    half4 flakes=tex2Dgrad(_Noise,cylinder*float2(10,4)+.05*rough,dx*float2(10,4),dy*float2(10,4));
    half face=.19*rock.b+.12*rock.g+.12*fractures.b+.45*slope+.12*flakes.b;
    half crack=smoothstep(.58,.82,fractures.r)*smoothstep(.49,.81,flakes.r);
    half fog=tex2D(_Noise,float2(p.x*.59,world.y*.001+_View.w*.00016)+float2(.008,-.031)*_Clock).r;
    half3 shade=half3(.048,.043,.097);
    half3 tint=lerp(half3(.57,.15,.092),half3(.075,.325,.43),
        smoothstep(.25,.97,p.y+.29*cool+.13*(fog-.5)));
    half3 col=lerp(shade,tint,.19+.65*face);
    col+=half3(.14,.096,.074)*ridge*rough;
    // Hot vents in the rock are subdued outside the pit.
    half hot=saturate(1-r*.63-.30*cool);
    col+=half3(.87,.20,.032)*hot*(crack*.66+ridge*smoothstep(.48,.85,rock.r)*.56);
    half haze=smoothstep(.16,.83,p.y);
    col=lerp(col,half3(.042,.245,.36),haze*(.14+fog*.30));
    col+=half3(.04,.12,.15)*haze*fog;
    // Distant cold light through steam in the upper part of the shaft.
    half shafts=tex2D(_Noise,float2(p.x*.82-p.y*.27+.04*sin(_Clock*.25),.06*p.y)).r;
    col+=half3(.04,.17,.20)*haze*shafts*shafts;
    col+=half3(.115,.072,.035)*slope*fractures.g*flakes.b;
    // A tilted vent with an upwelling centre. Only the continuous noise
    // channel enters the melt: advection stretches it into molten ribbons.
    float2 pool=q*float2(.93,1.18);
    half gas=tex2D(_Noise,pool*.84+float2(.014,-.032)*_Clock).r;
    float radius=length(pool)*(1+.24*cool+.32*(gas-.5)+.23*(rough-.5));
    half glow=exp2(-4.7*radius);
    col+=half3(.89,.18,.015)*glow*(.7+.6*rock.r);
    UNITY_BRANCH if (radius<.31)
    {
        float2 curl=float2(-pool.y,pool.x);
        float2 flow=pool+curl*(2.8*radius+.28*gas);
        half roll=tex2Dlod(_Noise,float4(flow*1.45+float2(-.027,.021)*_Clock,0,0)).r;
        flow+=curl*(roll-.5)+float2(gas-.5,roll-.5)*.075;
        half stream=tex2Dlod(_Noise,float4(flow*float2(1.45,2.65)-float2(.018,.035)*_Clock,0,0)).r;
        float2 eddy=flow+float2(.032,-.048)*(stream-.5);
        half fine=tex2Dlod(_Noise,float4(eddy*4.2+float2(.023,-.03)*_Clock,0,0)).r;
        half heat=.59*stream+.27*roll+.14*fine+.21-1.54*radius;
        half3 melt=lerp(half3(.30,.033,.036),half3(1,.235,.012),smoothstep(.24,.53,heat));
        melt=lerp(melt,half3(1,.86,.29),smoothstep(.47,.80,heat));
        melt+=half3(.18,.24,.08)*(1-smoothstep(.0,.09,abs(heat-.54)))*fine;
        half bank=1-smoothstep(.123,.225,radius+.055*(.5-stream)+.024*(.5-fine));
        col=lerp(col,melt,bank);
        col+=half3(.35,.115,.018)*(1-smoothstep(.05,.30,radius))*gas;
    }
    half quiet=quietZone(world);
    half3 calm=lerp(half3(.21,.095,.128),half3(.064,.16,.235),smoothstep(.22,.65,p.y));
    col=lerp(col,calm,quiet*min(.74,.38+.70*glow+.30*hot));
    col*=1-.23*cool*(1-haze);
    return col;
}
