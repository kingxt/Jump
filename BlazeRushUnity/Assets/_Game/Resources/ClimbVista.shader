Shader "BlazeRush/Vista"
{
    Properties
    {
        _NearZone ("Current region", 2D) = "black" {}
    }
    SubShader
    {
        // Let opaque cliffs reject hidden background pixels before shading.
        // The alpha-blended scenery in the Geometry queue still draws last.
        Tags { "Queue"="Geometry-5" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _NearZone;
            float4 _View; // camera Y, height, parallax, absolute camera Y
            float _Clock, _InRun, _Furnace;
            sampler2D _Noise;
            #include "FurnaceDepth.cginc"
            #include "AscentDepth.cginc"
            struct V { float4 pos:POSITION; };
            struct P { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            P vert(V v)
            {
                P o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.uv = float2((v.pos.x-180)/360, (v.pos.y-_View.x)/_View.y) + .5;
                return o;
            }
            half4 frag(P i):SV_Target
            {
                float2 p = i.uv;
                // Reserve a dark band behind the score. On the title page the
                // landmark sits above the title instead.
                float vertical = lerp(.93, 1.115, _InRun);
                float2 uv = float2(p.x, vertical*p.y + .007 + .04*_View.z);
                half3 col;
                UNITY_BRANCH if (_Furnace > .5)
                {
                    col=ascentDepth(p);
                    #ifndef UNITY_COLORSPACE_GAMMA
                        col=GammaToLinearSpace(col);
                    #endif
                }
                else col=tex2D(_NearZone, uv).rgb;
                // Keep the background below the contrast of the runner and pickups.
                half edge = smoothstep(.25, .55, abs(p.x-.5));
                half veil = smoothstep(.68, 1, p.y);
                half beam = saturate(1 - abs(p.x + .23*(1-p.y) - .53 - .055*sin(.73*_Clock))*9);
                half exposure = .83 - .23*edge - .25*veil;
                #ifndef UNITY_COLORSPACE_GAMMA
                    exposure *= exposure;
                #endif
                col *= exposure;
                col *= 1 + dot(_Regions,half2(.12,.19));
                col += half3(.012,.026,.038) * beam * beam * p.y;
                half header = smoothstep(.885, 1, uv.y)*(1-.52*_Furnace);
                return half4(lerp(col, half3(.008,.012,.035), header),1);
            }
            ENDCG
        }
    }
}
