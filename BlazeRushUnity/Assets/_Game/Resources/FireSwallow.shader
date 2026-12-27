Shader "BlazeRush/FireSwallow"
{
    Properties
    {
        _FaceMap ("Face paint", 2D) = "white" {}
        _Charge ("Compass charge", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Charge;
            sampler2D _FaceMap;
            struct Attributes { float4 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR; float3 face:TEXCOORD0; };
            struct Pixel { float4 pos:SV_POSITION; half3 normal:TEXCOORD0; half4 color:COLOR; float3 face:TEXCOORD1; };
            Pixel vert(Attributes v)
            {
                Pixel o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.normal=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
                o.color=v.color;
                o.face=v.face;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.color.rgb=GammaToLinearSpace(o.color.rgb);
                #endif
                return o;
            }
            half4 frag(Pixel i):SV_Target
            {
                half3 n=normalize(i.normal);
                half3 base=i.color.rgb;
                half3 key=half3(-.51h,.60h,.62h);
                half light=saturate(dot(n,key)*.74h+.36h);
                half3 lit=base*(half3(.52h,.42h,.51h)+light*half3(.67h,.70h,.62h));
                half rim=1-saturate(n.z);
                half3 edge=lerp(half3(1,.60h,.33h),half3(.43h,.69h,1),saturate(.5h+n.x));
                lit+=edge*rim*rim*.58h;
                half shine=pow(saturate(dot(n,normalize(key+half3(0,0,1)))),28);
                lit+=shine*(.052h+base*.095h);
                lit+=base*i.color.a*(.68h+_Charge*.75h);
                // Keep the painted facial values stable as the head turns.
                // Fine lines and corneal highlights filter together at game size.
                half3 paint=tex2Dbias(_FaceMap,float4(i.face.xy,0,-.3)).rgb;
                half wrap=saturate(dot(n,half3(-.29h,.29h,.91h)));
                paint*=.83h+.20h*wrap;
                lit=lerp(lit,paint,saturate(i.face.z));
                return half4(lit,1);
            }
            ENDCG
        }
    }
}
