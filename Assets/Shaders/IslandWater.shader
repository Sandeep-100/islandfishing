Shader "IslandFishing/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.16, 0.80, 0.78, 0.56)
        _DeepColor ("Deep Color", Color) = (0.03, 0.22, 0.44, 0.96)
        _SkyReflectColor ("Sky Reflection Color", Color) = (0.58, 0.80, 0.98, 1.0)
        _FoamColor ("Shore Foam Color", Color) = (0.95, 0.99, 1.0, 0.86)
        _AbsorptionRate ("Depth Color Absorption", Range(0.05, 3.0)) = 0.42
        _ShoreFadeDistance ("Shore Alpha Fade", Range(0.05, 2.0)) = 0.55
        _FoamDistance ("Foam Width", Range(0.05, 3.5)) = 1.15
        _WaveSpeed ("Wave Speed", Range(0.0, 3.0)) = 0.65
        _WaveScale ("Wave Scale", Range(0.02, 4.0)) = 0.22
        _WaveHeight ("Vertex Wave Height", Range(0.0, 0.6)) = 0.14
        _NormalStrength ("Normal Strength", Range(0.0, 1.5)) = 0.42
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 4.0
        _ReflectionStrength ("Reflection Strength", Range(0.0, 1.0)) = 0.65
        _ProbeBlend ("Reflection Probe Blend", Range(0.0, 1.0)) = 0.45
        _SpecularPower ("Sun Specular Power", Range(16.0, 512.0)) = 220.0
        _SpecularIntensity ("Sun Specular Intensity", Range(0.0, 4.0)) = 1.85
        _SparkleStrength ("Sparkle Strength", Range(0.0, 2.5)) = 0.90
        _CausticsStrength ("Caustics Strength", Range(0.0, 1.5)) = 0.36
        _CausticsScale ("Caustics Scale", Range(0.05, 3.0)) = 0.65
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _WATER_QUALITY_LOW _WATER_QUALITY_MEDIUM _WATER_QUALITY_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _SkyReflectColor;
                float4 _FoamColor;
                float _AbsorptionRate;
                float _ShoreFadeDistance;
                float _FoamDistance;
                float _WaveSpeed;
                float _WaveScale;
                float _WaveHeight;
                float _NormalStrength;
                float _FresnelPower;
                float _ReflectionStrength;
                float _ProbeBlend;
                float _SpecularPower;
                float _SpecularIntensity;
                float _SparkleStrength;
                float _CausticsStrength;
                float _CausticsScale;
            CBUFFER_END

            // Layered non-repeating directional wave height
            float ComputeWaveHeight(float2 p, float t)
            {
                float h = 0.0;
                h += sin(dot(p, float2(0.86, 0.51)) * 1.05 + t * 1.10) * 0.45;
                h += sin(dot(p, float2(-0.54, 0.84)) * 1.47 + t * 0.87) * 0.32;
                #if !defined(_WATER_QUALITY_LOW)
                    h += sin(dot(p, float2(0.28, -0.96)) * 2.13 + t * 1.43) * 0.16;
                    h += cos(dot(p, float2(-0.91, -0.41)) * 2.89 - t * 1.71) * 0.09;
                #endif
                return h;
            }

            // Analytical gradient for smooth, crisp wave normals
            float2 ComputeWaveGrad(float2 p, float t)
            {
                float2 d1 = float2(0.86, 0.51);
                float2 d2 = float2(-0.54, 0.84);
                float2 grad = d1 * cos(dot(p, d1) * 1.05 + t * 1.10) * 0.48;
                grad += d2 * cos(dot(p, d2) * 1.47 + t * 0.87) * 0.42;

                #if !defined(_WATER_QUALITY_LOW)
                    float2 d3 = float2(0.28, -0.96);
                    float2 d4 = float2(-0.91, -0.41);
                    grad += d3 * cos(dot(p, d3) * 2.13 + t * 1.43) * 0.30;
                    grad -= d4 * sin(dot(p, d4) * 2.89 - t * 1.71) * 0.24;
                #endif
                return grad;
            }

            float CausticsNet(float2 p, float t)
            {
                float2 uv1 = p + float2(t * 0.13, t * 0.08);
                float2 uv2 = p * 1.41 - float2(t * 0.10, -t * 0.12);
                float c1 = abs(sin(uv1.x * 3.0 + sin(uv1.y * 2.4 + t * 0.9)) + cos(uv1.y * 2.8 + cos(uv1.x * 2.2 - t)));
                float c2 = abs(sin(uv2.x * 2.6 - cos(uv2.y * 3.1 - t * 0.8)) + cos(uv2.y * 2.4 + sin(uv2.x * 2.7 + t)));
                float net = 1.0 - saturate(min(c1, c2) * 0.54);
                return pow(net, 3.2);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;

                float swell = ComputeWaveHeight(posWS.xz * _WaveScale, t);
                posWS.y += swell * _WaveHeight;

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 wp = input.positionWS.xz * _WaveScale;

                // Dual-frequency layered wave normal
                float2 gradMacro = ComputeWaveGrad(wp, t);
                float2 gradMicro = ComputeWaveGrad(wp * 2.37 + float2(11.4, -7.2), t * 1.35) * 0.52;
                float2 totalGrad = (gradMacro + gradMicro) * _NormalStrength;

                float3 N = normalize(float3(-totalGrad.x, 1.0, -totalGrad.y));
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Scene depth -> true water column depth
                float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);
                float sceneEyeDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float surfaceEyeDepth = input.screenPos.w;
                float waterDepth = max(0.0, sceneEyeDepth - surfaceEyeDepth);

                // Beer-Lambert-inspired color absorption
                float absorption = 1.0 - exp(-waterDepth * _AbsorptionRate);
                float3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, absorption);

                // Animated underwater caustics in shallow water
                #if !defined(_WATER_QUALITY_LOW)
                    float causticMask = exp(-waterDepth * (_AbsorptionRate * 1.15)) * saturate(waterDepth * 2.5);
                    float caustics = CausticsNet(input.positionWS.xz * _CausticsScale, t);
                    waterCol += _ShallowColor.rgb * caustics * causticMask * _CausticsStrength;
                #endif

                // Main directional light & reflections
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float lightLevel = saturate(max(mainLight.color.r, max(mainLight.color.g, mainLight.color.b)) + 0.25);
                float ndl = saturate(dot(N, L)) * 0.30 + 0.70;
                waterCol *= ndl * lerp(0.55, 1.0, lightLevel);

                // Schlick Fresnel reflection blending sky gradient + URP reflection probe
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                float3 reflectColor = _SkyReflectColor.rgb;
                #if !defined(_WATER_QUALITY_LOW)
                    float3 R = reflect(-V, N);
                    float3 probeCol = GlossyEnvironmentReflection(R, 0.08, 1.0);
                    reflectColor = lerp(reflectColor, probeCol, _ProbeBlend);
                #endif
                float3 color = lerp(waterCol, reflectColor, saturate(fresnel * _ReflectionStrength));

                // Dual-lobe sun specular + shimmering micro-sparkles
                float spec = pow(saturate(dot(N, H)), _SpecularPower);
                color += mainLight.color * spec * _SpecularIntensity;

                #if defined(_WATER_QUALITY_HIGH) || defined(_WATER_QUALITY_MEDIUM)
                    float3 Nsparkle = normalize(float3(-gradMicro.x * 1.85, 1.0, -gradMicro.y * 1.85));
                    float sparkle = pow(saturate(dot(Nsparkle, H)), _SpecularPower * 2.1);
                    color += mainLight.color * sparkle * _SparkleStrength;
                #endif

                // Natural two-band lapping shoreline foam & wave wash
                float depthFoamT = saturate(waterDepth / max(0.05, _FoamDistance));
                float wash = sin(waterDepth * 7.5 - _Time.y * 2.1 + gradMacro.x * 1.8) * 0.5 + 0.5;
                float innerFoam = smoothstep(0.32, 0.02, depthFoamT);
                float outerWash = smoothstep(0.68, 0.28, depthFoamT) * smoothstep(0.42, 0.85, wash) * (1.0 - depthFoamT);
                float foam = saturate(innerFoam + outerWash * 0.75);
                color = lerp(color, _FoamColor.rgb * lerp(0.45, 1.0, lightLevel), foam * _FoamColor.a);

                // Smooth shallow-water shore transparency
                float shoreAlpha = saturate(waterDepth / max(0.05, _ShoreFadeDistance));
                float alpha = lerp(_ShallowColor.a, _DeepColor.a, absorption);
                alpha = saturate(max(alpha * shoreAlpha, foam * 0.88));

                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Simple Lit"
}
