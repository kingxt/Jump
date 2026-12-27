Shader "BlazeRush/Coin"
{
    Properties { _MainTex ("Coin", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Clock;
            struct V { float4 pos:POSITION; float4 color:COLOR; };
            struct P { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; };
            P vert(V v)
            {
                P o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=float3(v.color.rg,(v.pos.y-34*v.color.g)*.0025);
                return o;
            }
            half4 frag(P i):SV_Target
            {
                half4 c=tex2D(_MainTex,i.uv.xy);
                float phase=frac(_Clock*.69+i.uv.z);
                half glint=saturate(1-abs(i.uv.x+.4*i.uv.y+1-4*phase)*7);
                c.rgb+=glint*glint*c.a*half3(.36,.48,.4);
                return c;
            }
            ENDCG
        }
    }
}
