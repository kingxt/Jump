Shader "BlazeRush/Furnace"
{
    Properties
    {
        _Noise ("Rock grain", 2D) = "gray" {}
        _Regions ("Earth and ocean weights (XY)", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry-10" }
        Pass
        {
            Cull Off
            // Occlude the buried ends of rock shelves and detached debris.
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Noise;
            float _Clock, _Fade;
            float2 _Regions;
            float4 _Strike; // contact Y, inward direction, remaining intensity
            float4 _WallFace; // bottom, top, inward sign, running
            float4 _WallMark; // shared row height and edge fade
            struct V { float4 pos:POSITION; float4 uv:TEXCOORD0; };
            struct P { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; };
            P vert(V v)
            {
                P o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                return o;
            }

            half4 frag(P i):SV_Target
            {
                float side=sign(i.uv.x);
                float x=abs(i.uv.x)-1;
                // Integral texture repeats over 8000 units keep every ledge
                // pinned through an origin shift. Rock cuts follow world space.
                float h=i.uv.y+(side<0 ? 100 : 0);
                float2 uv=float2(i.uv.z,h);
                half grain=tex2D(_Noise,uv/125).r;
                half mass=tex2D(_Noise,uv/float2(250,500)).r;
                float2 slip=float2(uv.x+.28*h,h-.14*uv.x)+float2(13,9)*(grain-.5);
                half4 slab=tex2D(_Noise,slip/float2(280,500));
                half4 chips=tex2D(_Noise,(slip+9*mass)/float2(160,200));
                half light=.48*slab.b+.22*chips.b+.19*grain+.11*mass;
                half relief=.68+.32*smoothstep(.0,.16,slab.g);
                half depth=1-.42*smoothstep(18,87,x);
                float bevel=x-5*grain-6*slab.b;
                half lip=(.35+.65*mass)*(1-smoothstep(-3,5,bevel));
                half rim=smoothstep(.31,.72,grain+slab.b*.25)*(1-smoothstep(.0,1.5+3*chips.b,x));

                // All fragments see the same weights. Only adjacent biomes
                // overlap, and they share the silhouette and rock fractures.
                half fire=saturate(1-(_Regions.x+_Regions.y));
                half3 stone=0;
                UNITY_BRANCH if(fire>0)
                {
                    half3 basalt=lerp(half3(.042,.037,.081),half3(.27,.215,.268),light);
                    basalt*=relief;
                    basalt*=depth;
                    basalt+=half3(.24,.10,.055)*lip;
                    basalt+=half3(.40,.20,.075)*rim;
                    half flow=tex2D(_Noise,uv/float2(125,250)+float2(0,_Clock*.19)).r;
                    half heat=smoothstep(.54,.81,mass)*smoothstep(3,14,x)*(.69+.31*flow);
                    half seam=abs(.61*grain+.39*chips.r-.50);
                    basalt+=half3(.59,.11,.018)*heat*(1-smoothstep(.01,.22,seam));
                    basalt+=half3(.54,.30,.042)*heat*(1-smoothstep(.009,.05,seam));
                    stone+=basalt*fire;
                }
                UNITY_BRANCH if(_Regions.x>0)
                {
                    // Sandstone beds tilt into the cliff and buckle along
                    // the fissures. Moss collects on damp, exposed ledges.
                    float bed=frac((h+.29*uv.x+21*mass+4*grain+6*slab.b)/40);
                    half shelf=smoothstep(.05,.16,bed)*(1-smoothstep(.16,.91,bed));
                    half band=1-smoothstep(.015,.065,abs(bed-.16));
                    half3 earth=lerp(half3(.112,.054,.072),half3(.52,.301,.134),.64*light+.36*shelf);
                    earth+=half3(.29,.184,.073)*band*(.22+.78*chips.b);
                    half moss=smoothstep(.58,.78,.51*mass+.34*grain+.15*chips.r)
                        *(1-smoothstep(8,40,x));
                    earth=lerp(earth,half3(.109,.194,.095)+half3(.23,.27,.07)*grain,moss);
                    stone+=_Regions.x*(earth*relief*depth+half3(.275,.169,.063)*lip+half3(.39,.27,.11)*rim);
                }
                UNITY_BRANCH if(_Regions.y>0)
                {
                    // Water caustics drift over stationary, eroded rock.
                    float2 current=uv/float2(240,400)+float2(.026,-.052)*_Clock;
                    half swell=tex2D(_Noise,current).r;
                    half net=tex2D(_Noise,uv/float2(320,200)+float2(-.019,.025)*_Clock+.092*swell).g;
                    half ripple=(1-smoothstep(.016,.17,net))*smoothstep(.15,.78,grain+swell*.28);
                    half3 reef=lerp(half3(.018,.047,.12),half3(.047,.344,.367),light);
                    reef+=half3(.014,.15,.18)*swell*swell+half3(.085,.26,.22)*ripple;
                    stone+=_Regions.y*(reef*relief*depth+half3(.028,.168,.17)*lip+half3(.26,.43,.39)*rim);
                }

                // Inset climbing marks and impact light stay on the rock.
                float y=i.uv.y-_WallMark.x;
                float dx=abs(i.uv.w-14);
                float mark=abs(abs(y+dx*.66)-4.3);
                float hit=step(.5,side*_Strike.y)*_Strike.z*saturate(1-abs(i.uv.y-_Strike.x)/70);
                float plate=(1-smoothstep(8,18,abs(y)+dx*.6))*_WallMark.y;
                stone=lerp(stone,half3(.07,.18,.21),plate*.76);
                stone+=half3(.04,.15,.13)*plate;
                float chevron=(1-smoothstep(1.05,1.82,mark))*(1-smoothstep(6,7,dx));
                stone=lerp(stone,half3(.47,.94,.91),chevron*_WallMark.y);
                // Smooth obsidian with upward-flowing turquoise seams. Use the
                // same height interval and side as the playable wall.
                float d=i.uv.y-_WallFace.x;
                float edge=min(d,_WallFace.y-i.uv.y);
                if(side*_WallFace.z>.5 && edge>-12 && x<58)
                {
                    half mask=smoothstep(-12,6,edge)*(1-smoothstep(28,58,x));
                    float2 streamUV=float2(x*.044,(d-_Clock*192)*.007);
                    half veins=tex2D(_Noise,streamUV).r;
                    half tracer=tex2D(_Noise,streamUV*float2(1.9,1.35)).g;
                    half rim=1-smoothstep(1.2,4.2,abs(x-3.5-2*mass));
                    half seamLight=(1-smoothstep(.04,.18,tracer))*smoothstep(.28,.63,veins);
                    half ripple=pow(saturate(.5+.5*cos(d*.062-_Clock*11+mass*3)),5);
                    half ends=1-smoothstep(2,11,abs(edge-6-x*.42));
                    half3 obsidian=half3(.018,.054,.105)+half3(.08,.28,.34)*light*smoothstep(.0,.18,slab.g);
                    half energy=(.12+veins*.25+ripple*.25+_WallFace.w*.16)*(1-smoothstep(2,26,x));
                    float trail=abs(x-13-7*(mass-.5));
                    energy+=.8*(1-smoothstep(.4,2.2,trail))*smoothstep(.07,.93,ripple);
                    obsidian+=half3(.025,.56,.66)*(energy+seamLight*.95);
                    obsidian+=half3(.33,.96,.89)*(rim*(.68+.38*ripple)+ends);
                    stone=lerp(stone,obsidian,mask);
                }
                stone+=half3(.28,.60,.56)*hit*saturate(1-x/24);
                #ifndef UNITY_COLORSPACE_GAMMA
                    stone=GammaToLinearSpace(stone);
                #endif
                return half4(stone,_Fade);
            }
            ENDCG
        }
    }
}
