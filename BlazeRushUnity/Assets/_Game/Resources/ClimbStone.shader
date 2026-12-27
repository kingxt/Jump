Shader "BlazeRush/Stone"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 pos : POSITION; float4 color : COLOR; };
            struct Output { float4 pos : SV_POSITION; float4 color : COLOR; };
            Output vert(Vertex v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.color.rgb = GammaToLinearSpace(o.color.rgb);
                #endif
                return o;
            }
            half4 frag(Output i) : SV_Target { return i.color; }
            ENDCG
        }
    }
}
