Shader "Erangel/Sky"
{
    Properties
    {
        _TopColor ("Zenith Color", Color) = (0.14, 0.34, 0.64, 1)
        _MidColor ("Mid Sky Color", Color) = (0.40, 0.60, 0.82, 1)
        _HorizonColor ("Horizon Color", Color) = (0.72, 0.78, 0.84, 1)
        _GroundColor ("Ground Haze Color", Color) = (0.26, 0.30, 0.25, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.92, 0.74, 1)
        _SunDir ("Sun Direction", Vector) = (-0.58, 0.44, 0.68, 0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _TopColor;
            fixed4 _MidColor;
            fixed4 _HorizonColor;
            fixed4 _GroundColor;
            fixed4 _SunColor;
            float4 _SunDir;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                            lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0; float a = 0.5;
                for (int k = 0; k < 5; k++)
                {
                    v += a * vnoise(p);
                    p = p * 2.05 + float2(17.3, 9.2);
                    a *= 0.5;
                }
                return v;
            }

            float3 ACESFilm(float3 x)
            {
                return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 sdir = normalize(_SunDir.xyz);
                float sunDot = max(0.0, dot(d, sdir));
                float h = d.y;
                float3 col;
                if (h >= 0.0)
                {
                    float t1 = saturate(h * 2.6);
                    float t2 = saturate((h - 0.18) * 1.45);
                    col = lerp(_HorizonColor.rgb, _MidColor.rgb, t1);
                    col = lerp(col, _TopColor.rgb, t2);
                    // Linear-calibrated golden atmospheric scatter near sun horizon
                    col += float3(0.16, 0.09, 0.03) * pow(sunDot, 4.0) * (1.0 - saturate(h * 2.4));

                    // Illuminated layered cumulus clouds (Linear-calibrated cool undersides + sunlit tops)
                    float2 cuv = d.xz / (h + 0.18) * 1.25 + float2(_Time.y * 0.007, _Time.y * 0.003);
                    float cl = fbm(cuv);
                    float clLit = fbm(cuv + sdir.xz * 0.08);
                    float mask = smoothstep(0.47, 0.76, cl) * smoothstep(0.015, 0.22, h);
                    float silver = saturate((cl - clLit) * 2.2 + 0.52);
                    float3 cloudDark = float3(0.24, 0.30, 0.40);
                    float3 cloudBright = float3(0.82, 0.80, 0.76) + _SunColor.rgb * (pow(sunDot, 6.0) * 0.25);
                    col = lerp(col, lerp(cloudDark, cloudBright, silver), mask * 0.76);
                }
                else
                {
                    col = lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-h * 4.0));
                }
                float sunDisc = smoothstep(0.9965, 0.9993, sunDot);
                float sunHalo = pow(sunDot, 16.0) * 0.32 + pow(sunDot, 3.0) * 0.06;
                col += _SunColor.rgb * (sunDisc * 1.4 + sunHalo);
                col = ACESFilm(col * 1.05);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
