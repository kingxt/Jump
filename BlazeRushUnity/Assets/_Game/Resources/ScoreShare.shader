Shader "BlazeRush/ScoreShare"
{
    Properties
    {
        _Art ("Key art", 2D) = "black" {}
        _Icon ("App icon", 2D) = "white" {}
        _Atlas ("Type atlas", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
        struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
        Pixel vert(Input v)
        {
            Pixel o;
            o.pos=UnityObjectToClipPos(v.pos);
            o.uv=v.uv;
            o.color=v.color;
            return o;
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _Art, _Icon;
            half4 frag(Pixel p):SV_Target
            {
                float2 xy=p.uv*float2(1080,1440);
                half3 art=tex2D(_Art,float2(p.uv.x,1-p.uv.y)).rgb;
                half3 navy=half3(.024,.039,.107);
                art=lerp(art,navy,.89*(1-smoothstep(50,365,xy.y)));
                art=lerp(art,navy,.95*smoothstep(810,1300,xy.y));
                // The app icon stays legible when the entire card is thumbnail sized.
                float2 icon=xy-float2(196,149);
                float2 q=abs(icon)-62;
                float edge=length(max(q,0))+min(max(q.x,q.y),0)-31;
                half3 face=tex2D(_Icon,saturate(icon/186*float2(1,-1)+.5)).rgb;
                half3 gold=lerp(half3(1,.55,.12),half3(1,.97,.76),saturate(.55-icon.y/171));
                art=lerp(art,navy,1-smoothstep(4,10,edge));
                art=lerp(art,gold,1-smoothstep(2,4,edge));
                art=lerp(art,face,1-smoothstep(-2,0,edge));
                return half4(art,1);
            }
            ENDCG
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _Atlas;
            half4 frag(Pixel p):SV_Target
            {
                return half4(p.color.rgb, p.color.a*tex2D(_Atlas,p.uv).a);
            }
            ENDCG
        }
    }
}
