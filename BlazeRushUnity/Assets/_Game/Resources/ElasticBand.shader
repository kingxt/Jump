Shader "BlazeRush/ElasticBand"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V { float4 pos:POSITION; half4 color:COLOR; };
            struct P { float4 pos:SV_POSITION; half4 color:COLOR; };
            P vert(V v)
            {
                P o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.color=v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.color.rgb=GammaToLinearSpace(o.color.rgb);
                #endif
                return o;
            }
            half4 frag(P i):SV_Target { return i.color; }
            ENDCG
        }
    }
}
