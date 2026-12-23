Shader "IslandFishing/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.18, 0.78, 0.76, 0.62)
        _DeepColor ("Deep Color", Color) = (0.04, 0.26, 0.48, 0.94)
        _SkyReflectColor ("Sky Reflection Color", Color) = (0.58, 0.80, 0.98, 1.0)
        _FoamColor ("Shore Foam Color", Color) = (0.94, 0.98, 1.0, 0.85)
        _DepthFade ("Color Depth Distance", Range(0.2, 20.0)) = 4.5
        _FoamDistance ("Foam Distance", Range(0.05, 3.0)) = 0.85
        _WaveSpeed ("Wave Speed", Range(0.0, 3.0)) = 0.65
        _WaveScale ("Wave Scale", Range(0.05, 4.0)) = 0.55
        _WaveHeight ("Vertex Wave Height", Range(0.0, 0.5)) = 0.06
        _NormalStrength ("Normal Strength", Range(0.0, 1.5)) = 0.35
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 3.8
        _SpecularPower ("Sun Specular Power", Range(16.0, 512.0)) = 180.0
        _SpecularIntensity ("Sun Specular Intensity", Range(0.0, 4.0)) = 1.6
        _CausticsStrength ("Caustics Strength", Range(0.0, 1.0)) = 0.28
        _CausticsScale ("Caustics Scale", Range(0.1, 3.0)) = 0.75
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
                float _DepthFade;
                float _FoamDistance;
                float _WaveSpeed;
                float _WaveScale;
                float _WaveHeight;
                float _NormalStrength;
                float _FresnelPower;
                float _SpecularPower;
                float _SpecularIntensity;
                float _CausticsStrength;
                float _CausticsScale;
            CBUFFER_END

            float2 WaveGrad(float2 p, float t)
            {
                float g1 = cos(p.x * 1.1 + p.y * 0.6 + t * 1.2);
                float g2 = cos(p.x * -0.8 + p.y * 1.3 + t * 0.95);
                float g3 = cos(p.x * 2.3 - p.y * 1.7 + t * 1.85) * 0.45;
                float g4 = sin(p.x * 1.9 + p.y * 2.4 - t * 1.55) * 0.35;
                return float2(g1 - g2 * 0.7 + g3, g1 * 0.55 + g2 + g4);
            }

            float CausticsPattern(float2 p, float t)
            {
                float2 uv1 = p + float2(t * 0.14, t * 0.09);
                float2 uv2 = p * 1.37 - float2(t * 0.11, -t * 0.13);
                float c1 = abs(sin(uv1.x * 3.1 + sin(uv1.y * 2.3 + t)) + cos(uv1.y * 2.9 + cos(uv1.x * 2.1 - t)));
                float c2 = abs(sin(uv2.x * 2.7 - cos(uv2.y * 3.2 - t * 0.8)) + cos(uv2.y * 2.5 + sin(uv2.x * 2.6 + t)));
                float net = 1.0 - saturate(min(c1, c2) * 0.55);
                return pow(net, 3.0);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;

                float wave = sin(posWS.x * _WaveScale * 0.6 + t) * cos(posWS.z * _WaveScale * 0.5 + t * 0.8);
                posWS.y += wave * _WaveHeight;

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

                // Animated dual-layer water normal
                float2 grad1 = WaveGrad(wp, t);
                float2 grad2 = WaveGrad(wp * 1.9 + float2(7.3, -4.1), t * 1.25) * 0.55;
                float2 grad = (grad1 + grad2) * _NormalStrength;
                float3 N = normalize(float3(-grad.x, 1.0, -grad.y));
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Depth from scene depth texture
                float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);
                float rawSceneDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawSceneDepth, _ZBufferParams);
                float surfaceEyeDepth = input.screenPos.w;
                float waterDepth = max(0.0, sceneEyeDepth - surfaceEyeDepth);

                float depthT = saturate(waterDepth / max(0.05, _DepthFade));
                float3 baseWater = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);

                // Subtle underwater caustics in shallow water
                float causticMask = (1.0 - saturate(waterDepth / (_DepthFade * 0.85))) * saturate(waterDepth * 3.0);
                float caustics = CausticsPattern(input.positionWS.xz * _CausticsScale, _Time.y * _WaveSpeed);
                baseWater += _ShallowColor.rgb * caustics * causticMask * _CausticsStrength;

                // Main directional light & Fresnel sky reflection
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float ndl = saturate(dot(N, L)) * 0.35 + 0.65;
                float3 litWater = baseWater * ndl * lerp(0.55, 1.0, saturate(dot(float3(0, 1, 0), mainLight.color) + 0.35));

                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                float3 color = lerp(litWater, _SkyReflectColor.rgb, saturate(fresnel * 0.72));

                // Sun specular highlights & soft sparkles
                float spec = pow(saturate(dot(N, H)), _SpecularPower);
                float sparkle = pow(saturate(dot(normalize(float3(-grad2.x * 1.4, 1.0, -grad2.y * 1.4)), H)), _SpecularPower * 1.6);
                color += mainLight.color * (spec + sparkle * 0.75) * _SpecularIntensity;

                // Shoreline foam edge
                float foamWave = sin(waterDepth * 9.0 - _Time.y * 2.2 + grad1.x * 1.5) * 0.5 + 0.5;
                float foamEdge = 1.0 - saturate(waterDepth / max(0.05, _FoamDistance));
                float foam = smoothstep(0.32, 0.78, foamEdge + foamWave * 0.22 * foamEdge);
                color = lerp(color, _FoamColor.rgb, foam * _FoamColor.a);

                // Smooth shallow shore alpha transition
                float shoreAlpha = saturate(waterDepth * 3.2);
                float alpha = lerp(_ShallowColor.a, _DeepColor.a, depthT);
                alpha = saturate(max(alpha * shoreAlpha, foam * 0.85));

                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Simple Lit"
}
