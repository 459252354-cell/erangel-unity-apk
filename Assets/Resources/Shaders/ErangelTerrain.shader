Shader "Erangel/Terrain"
{
    Properties
    {
        _GrassTex ("Grass Albedo", 2D) = "white" {}
        _GrassNorm ("Grass Normal", 2D) = "bump" {}
        _DirtTex ("Dirt/Sand Albedo", 2D) = "white" {}
        _RockTex ("Cliff Rock Albedo", 2D) = "white" {}
        _RockNorm ("Cliff Rock Normal", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 250

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows finalcolor:ApplyAtmos
        #pragma target 3.0

        sampler2D _GrassTex;
        sampler2D _GrassNorm;
        sampler2D _DirtTex;
        sampler2D _RockTex;
        sampler2D _RockNorm;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 uvGrassNear = IN.worldPos.xz * 0.16;
            float2 uvGrassFar  = IN.worldPos.xz * 0.032;
            float2 uvDirt      = IN.worldPos.xz * 0.11;
            float2 uvRock      = IN.worldPos.xz * 0.075;

            // Multi-scale organic meadow/dry-grass/dirt distribution (eliminates grid tiling)
            float macro1 = sin(IN.worldPos.x * 0.017) * cos(IN.worldPos.z * 0.019) * 0.5 + 0.5;
            float macro2 = sin(IN.worldPos.x * 0.053 + IN.worldPos.z * 0.047) * 0.5 + 0.5;
            float micro  = cos(IN.worldPos.x * 0.19 - IN.worldPos.z * 0.17) * 0.5 + 0.5;
            float dryGrassMask = smoothstep(0.38, 0.72, macro1 * 0.65 + macro2 * 0.35);
            float dirtMask     = smoothstep(0.62, 0.86, macro2 * 0.65 + micro * 0.35);

            // Realistic Erangel sunlit meadow & olive-ochre grass (Linear-calibrated)
            float3 gNear = tex2D(_GrassTex, uvGrassNear).rgb;
            float3 gFar  = tex2D(_GrassTex, uvGrassFar).rgb;
            float3 lushGrass = lerp(gNear, gFar, 0.35) * float3(0.72, 0.86, 0.52);
            float3 dryGrass  = lerp(gNear, gFar, 0.45) * float3(0.92, 0.82, 0.46);
            float3 grass = lerp(lushGrass, dryGrass, dryGrassMask * 0.55);

            float3 dirt = tex2D(_DirtTex, uvDirt).rgb * float3(0.78, 0.66, 0.48);
            float3 sand = tex2D(_DirtTex, uvDirt * 1.25).rgb * float3(0.96, 0.88, 0.66);
            float3 rock = tex2D(_RockTex, uvRock).rgb * float3(0.62, 0.60, 0.56);

            // Shoreline sand & wet dark coast near WATER_LEVEL = 1.6
            float beachMask = 1.0 - smoothstep(1.9, 4.2, IN.worldPos.y);
            float wetMask   = 1.0 - smoothstep(1.5, 2.35, IN.worldPos.y);

            // Slope-based cliff rock exposure
            o.Normal = fixed3(0, 0, 1);
            float3 wn = WorldNormalVector(IN, o.Normal);
            float slopeRock = 1.0 - smoothstep(0.75, 0.90, wn.y);

            float3 col = lerp(grass, dirt, dirtMask * 0.48);
            col = lerp(col, sand, beachMask);
            col = lerp(col, rock, slopeRock);
            col *= (1.0 - wetMask * 0.30);

            float3 gn = tex2D(_GrassNorm, uvGrassNear).xyz * 2.0 - 1.0;
            float3 rn = tex2D(_RockNorm, uvRock).xyz * 2.0 - 1.0;
            gn.xy *= 0.85;
            rn.xy *= 1.15;
            o.Normal = normalize(lerp(gn, rn, slopeRock));

            o.Albedo = saturate(col);
            o.Metallic = 0.0;
            o.Smoothness = lerp(0.10, 0.42, wetMask);
            o.Alpha = 1.0;
        }

        void ApplyAtmos (Input IN, SurfaceOutputStandard o, inout fixed4 color)
        {
            float dist = distance(_WorldSpaceCameraPos, IN.worldPos);
            float haze = saturate((dist - 240.0) / 1150.0) * 0.40;
            color.rgb = lerp(color.rgb, float3(0.46, 0.58, 0.72), haze);

            float3 x = max(0.0, color.rgb * 0.94);
            float3 mapped = (x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14);
            color.rgb = saturate(mapped);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
