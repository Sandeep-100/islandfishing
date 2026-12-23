Shader "IslandFishing/ProceduralSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.16, 0.44, 0.82, 1.0)
        _HorizonColor ("Horizon Color", Color) = (0.72, 0.86, 0.96, 1.0)
        _GroundColor ("Ground Color", Color) = (0.36, 0.48, 0.58, 1.0)
        _SunColor ("Sun Color", Color) = (1.0, 0.92, 0.72, 1.0)
        _SunGlowColor ("Sun Glow Color", Color) = (1.0, 0.72, 0.42, 1.0)
        _SunSize ("Sun Disc Size", Range(0.005, 0.08)) = 0.025
        _SunGlowStrength ("Sun Glow Strength", Range(0.0, 2.0)) = 0.75
        _CloudColor ("Cloud Color", Color) = (1.0, 0.98, 0.95, 1.0)
        _CloudShadowColor ("Cloud Shadow Color", Color) = (0.62, 0.72, 0.85, 1.0)
        _CloudOpacity ("Cloud Opacity", Range(0.0, 1.0)) = 0.58
        _CloudSpeed ("Cloud Speed", Range(0.0, 0.1)) = 0.008
        _Exposure ("Exposure", Range(0.1, 2.5)) = 1.0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ZenithColor;
                float4 _HorizonColor;
                float4 _GroundColor;
                float4 _SunColor;
                float4 _SunGlowColor;
                float _SunSize;
                float _SunGlowStrength;
                float4 _CloudColor;
                float4 _CloudShadowColor;
                float _CloudOpacity;
                float _CloudSpeed;
                float _Exposure;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float CloudFBM(float2 p)
            {
                float v = 0.0;
                v += Noise2D(p) * 0.55;
                v += Noise2D(p * 2.13 + float2(3.1, 1.7)) * 0.30;
                v += Noise2D(p * 4.21 - float2(2.4, 4.3)) * 0.15;
                return v;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = normalize(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dir);
                float up = d.y;

                // Sky gradient
                float horizonT = pow(1.0 - saturate(up), 2.3);
                float3 sky = lerp(_ZenithColor.rgb, _HorizonColor.rgb, horizonT);
                if (up < 0.0)
                {
                    sky = lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-up * 4.0));
                }

                // Sun disc & atmospheric Mie glow
                Light mainLight = GetMainLight();
                float3 sunDir = normalize(mainLight.direction);
                float sunDot = saturate(dot(d, sunDir));

                float sunHalo = pow(sunDot, 10.0) * 0.35 + pow(sunDot, 64.0) * 0.65;
                sky += _SunGlowColor.rgb * sunHalo * _SunGlowStrength * saturate(sunDir.y * 2.5 + 0.35);

                float sunDisc = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.35, sunDot);
                sky = lerp(sky, _SunColor.rgb * 1.6, sunDisc * saturate(up * 5.0 + 0.1));

                // Subtle moon disc opposite the sun when sun is low/below horizon
                float moonDot = saturate(dot(d, -sunDir));
                float moonDisc = smoothstep(0.9982, 0.9994, moonDot) * saturate(up * 4.0);
                float nightMask = saturate(-sunDir.y * 3.0);
                sky = lerp(sky, float3(0.84, 0.90, 1.0) * 1.1, moonDisc * nightMask);

                // Soft drifting procedural clouds above horizon
                if (up > 0.02)
                {
                    float2 cloudUV = d.xz / (up + 0.22) * 1.35 + float2(_Time.y * _CloudSpeed, _Time.y * _CloudSpeed * 0.35);
                    float n = CloudFBM(cloudUV);
                    float cloudMask = smoothstep(0.49, 0.78, n) * saturate(up * 4.5);

                    float litEdge = smoothstep(0.46, 0.85, sunDot) * 0.45 + saturate(n * 0.8);
                    float3 cCol = lerp(_CloudShadowColor.rgb, _CloudColor.rgb, saturate(litEdge));
                    sky = lerp(sky, cCol, cloudMask * _CloudOpacity);
                }

                return half4(sky * _Exposure, 1.0);
            }
            ENDHLSL
        }
    }
}
