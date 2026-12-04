Shader "Erangel/Water"
{
    Properties
    {
        _DeepColor ("Deep Water", Color) = (0.04, 0.16, 0.26, 0.90)
        _ShallowColor ("Shallow Water", Color) = (0.10, 0.34, 0.42, 0.80)
        _SkyColor ("Sky Reflection", Color) = (0.48, 0.66, 0.82, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _DeepColor;
            fixed4 _ShallowColor;
            fixed4 _SkyColor;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; UNITY_FOG_COORDS(1) };

            float3 ACESFilm(float3 x)
            {
                return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.wpos.xz * 0.16;
                float w1 = sin(p.x * 1.4 + t * 1.3) * cos(p.y * 1.1 - t * 0.9);
                float w2 = sin((p.x - p.y) * 2.6 + t * 1.9) * 0.5;
                float wave = (w1 + w2) * 0.5 + 0.5;

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.wpos);
                float3 norm = normalize(float3(w1 * 0.11, 1.0, w2 * 0.11));
                float fresnel = pow(1.0 - saturate(dot(viewDir, norm)), 3.4);

                float3 sunDir = normalize(float3(-0.55, 0.48, 0.68));
                float3 halfV = normalize(sunDir + viewDir);
                float spec = pow(saturate(dot(norm, halfV)), 110.0) * 0.85;

                float3 baseCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, wave * 0.62);
                float3 col = lerp(baseCol, _SkyColor.rgb, fresnel * 0.58) + float3(0.95, 0.86, 0.68) * spec;
                col = ACESFilm(col * 1.05);
                fixed4 finalCol = fixed4(col, lerp(_DeepColor.a, 0.96, fresnel));
                UNITY_APPLY_FOG(i.fogCoord, finalCol);
                return finalCol;
            }
            ENDCG
        }
    }
}
