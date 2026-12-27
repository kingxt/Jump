Shader "BlazeRush/Heat"
{
    Properties { _Noise ("Flow", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Noise;
            float _Clock;
            float4 _Trail;    // runner xy, intensity, nitro
            float4 _Surface;  // impact x, moving lava y, seconds since impact

            struct P { float4 pos:SV_POSITION; float3 local:TEXCOORD0; };
            P vert(float4 v:POSITION)
            {
                P o;
                o.pos=UnityObjectToClipPos(v);
                o.local=v.xyz;
                return o;
            }

            half4 plume(float2 p)
            {
                // Flow away from the shoulders. The core stays attached to the
                // runner while turbulent flame tips break off into the wake.
                float power=_Trail.z;
                float t=saturate((-p.y+4)/(66+116*power));
                float2 uv=float2(p.x/147, p.y/373+_Clock*1.02);
                float swirl=tex2D(_Noise,uv+float2(.11,_Clock*.06)).r-.5;
                float ribbon=tex2D(_Noise,uv*float2(1.74,1.37)+.12*swirl).r;
                float sparks=tex2D(_Noise,uv*float2(3.5,2.9)+.08*ribbon).r;
                float x=p.x+swirl*(7+26*t)+5*sin(t*8-_Clock*9)*t;
                float body=smoothstep(-24,15,-p.y);
                float falloff=(1-smoothstep(.63,1,t))*body;
                float width=5+21*pow(1-t,1.3);
                float f=1-abs(x)/width + (ribbon-.52)*1.44+(sparks-.5)*.48-.78*t;
                half fire=smoothstep(-.23,.22,f)*falloff;
                half glow=exp2(-p.x*p.x/680-2.6*t)*falloff;
                half3 c=lerp(half3(1,.20,.015),half3(1,.69,.058),smoothstep(.03,.66,f));
                c=lerp(c,lerp(half3(1,.98,.69),half3(.73,1,1),_Trail.w),
                    smoothstep(.50,1.05,f)*(1-smoothstep(.32,.73,t)));
                c=lerp(half3(1,.24,.015),c,fire);
                return half4(c,saturate(fire+.64*glow)*power);
            }

            half4 lava(float2 p)
            {
                float age=max(0,_Surface.z);
                float hit=step(0,_Surface.z);
                float d=abs(p.x-_Surface.x);
                float ripple=d-278*age;
                float2 uv=p/float2(470,190);
                float eddy=tex2D(_Noise,uv+float2(.053,-.081)*_Clock).r;
                float roll=tex2D(_Noise,uv*1.7+float2(-.082,-.14)*_Clock+.21*eddy).r;
                float fine=tex2D(_Noise,uv*3.1+float2(.05,-.20)*_Clock+.12*roll).r;
                // Two crests curl away from the entry point. Short surface
                // chop fades under the feet to keep contact visually exact.
                float wave=(eddy-.5)*11+(roll-.5)*6+(fine-.5)*3;
                float spray=hit*smoothstep(4,24,d);
                float crest=spray*smoothstep(0,.06,age)*(1-smoothstep(.06,.64,age))*exp2(-ripple*ripple/650);
                float burst=spray*sin(saturate(age/.36)*3.14159)*exp2(-d*d/5300);
                float h=wave*smoothstep(0,28,d)+crest*(14+16*roll)
                    +burst*(9+52*smoothstep(.30,.87,roll+.18*fine));
                float depth=h-p.y;
                float heat=.52*eddy+.32*roll+.16*fine;
                float cooling=smoothstep(4,146,depth+32*(.5-heat));
                float melt=heat-.28*cooling;
                half3 c=lerp(half3(.20,.022,.042),half3(.94,.109,.012),smoothstep(.12,.46,melt));
                c=lerp(c,half3(1,.68,.048),smoothstep(.42,.75,melt));
                float rim=exp2(-max(0,depth)/(8+18*roll));
                c=lerp(c,half3(1,.94,.42),rim*.88);
                c+=half3(.22,.26,.14)*(1-smoothstep(1,4,depth));
                c+=half3(.26,.2,.14)*(crest+burst)*exp2(-max(0,depth)/45);
                float glow=exp2(-max(0,-depth)/32)*(.42+.22*eddy+burst);
                float surface=smoothstep(-1.2,1.0,depth);
                half3 light=lerp(half3(1,.145,.012),half3(1,.67,.12),burst);
                return half4(lerp(light,c,surface),saturate(surface+glow)*(1-smoothstep(100,132,p.y)));
            }

            half4 frag(P i):SV_Target
            {
                half4 c;
                UNITY_BRANCH if(i.local.z<0) c=lava(float2(i.local.x,i.local.y-_Surface.y));
                else c=plume(i.local.xy-_Trail.xy);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c.rgb=GammaToLinearSpace(c.rgb);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
