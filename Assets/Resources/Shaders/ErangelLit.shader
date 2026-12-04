Shader "Erangel/Lit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _BumpMap ("Normal Map (RGB)", 2D) = "bump" {}
        _HasBump ("Has Runtime RGB Normal", Float) = 0
        _BumpScale ("Normal Strength", Range(0, 2)) = 0.85
        _Glossiness ("Smoothness", Range(0,1)) = 0.25
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _EmissionColor ("Emission", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 250

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows finalcolor:ApplyFilmic
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        fixed4 _Color;
        half _HasBump;
        half _BumpScale;
        half _Glossiness;
        half _Metallic;
        fixed4 _EmissionColor;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;

            // Subtle world-space weathering variation to break flat repetition without artifacts
            float grime = sin(IN.worldPos.x * 0.13) * cos(IN.worldPos.z * 0.13) * 0.045
                        + sin(IN.worldPos.x * 0.57 + IN.worldPos.z * 0.43) * 0.02;

            o.Normal = fixed3(0, 0, 1);
            if (_HasBump > 0.5)
            {
                float3 n = tex2D(_BumpMap, IN.uv_BumpMap).xyz * 2.0 - 1.0;
                n.xy *= _BumpScale;
                o.Normal = normalize(n);
            }

            float3 wn = WorldNormalVector(IN, o.Normal);
            // Natural hemisphere ambient occlusion (subtle crevice darkening, zero glowing cartoon rim)
            float hemiAO = saturate(wn.y * 0.18 + 0.88);
            o.Albedo = saturate(c.rgb * (1.0 + grime) * hemiAO);
            o.Metallic = _Metallic;
            o.Smoothness = saturate(_Glossiness - grime * 0.4);
            o.Occlusion = hemiAO;
            o.Emission = _EmissionColor.rgb;
            o.Alpha = c.a;
        }

        void ApplyFilmic (Input IN, SurfaceOutputStandard o, inout fixed4 color)
        {
            // Clean aerial perspective haze matching sunny Erangel horizon
            float dist = distance(_WorldSpaceCameraPos, IN.worldPos);
            float haze = saturate((dist - 220.0) / 1100.0) * 0.36;
            color.rgb = lerp(color.rgb, float3(0.46, 0.58, 0.72), haze);

            // True Linear-space ACES Filmic Tone Mapping
            float3 x = max(0.0, color.rgb * 0.92);
            float3 mapped = (x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14);
            color.rgb = saturate(mapped);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
