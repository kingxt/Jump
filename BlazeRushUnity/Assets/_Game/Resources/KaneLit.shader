Shader "BlazeRush/KaneLit"
{
    Properties
    {
        _Color ("Albedo", Color) = (1,1,1,1)
        _Metallic ("Metallic", Range(0,1)) = 0
        _Smoothness ("Smoothness", Range(0,1)) = 0.45
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            half4 _Color, _EmissionColor;
            half _Metallic, _Smoothness;

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.normal = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Camera-space lighting keeps the orthographic runner readable at every height.
                half3 n = normalize(i.normal);
                const half3 key = half3(-0.48h, 0.64h, 0.60h);
                half diffuse = saturate(dot(n, key) * 0.68h + 0.32h);
                half3 lit = _Color.rgb * (half3(0.53h, 0.56h, 0.67h) +
                    diffuse * half3(0.78h, 0.71h, 0.62h));
                half3 h = normalize(key + half3(0,0,1));
                half spec = pow(saturate(dot(n,h)), lerp(8.0h, 64.0h, _Smoothness));
                lit += spec * lerp(half3(0.17h,0.17h,0.17h), _Color.rgb, _Metallic) * _Smoothness;
                half edge = 1.0h - saturate(n.z);
                lit += half3(0.24h, 0.59h, 0.82h) * edge * edge * saturate(0.5h + n.x);
                return half4(lit + _EmissionColor.rgb, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
