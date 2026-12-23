Shader "IslandFishing/FoliageWind"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.36, 0.62, 0.28, 1.0)
        _WindStrength ("Wind Strength", Range(0.0, 0.35)) = 0.08
        _WindSpeed ("Wind Speed", Range(0.0, 4.0)) = 1.45
        _WindScale ("Wind World Scale", Range(0.05, 1.0)) = 0.28
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _WindStrength;
                float _WindSpeed;
                float _WindScale;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);

                // Weight sway by local height so roots stay anchored to terrain
                float heightMask = saturate(input.positionOS.y);
                float phase = (posWS.x * _WindScale + posWS.z * _WindScale * 0.7) + _Time.y * _WindSpeed;
                float sway = (sin(phase) * 0.7 + sin(phase * 1.9 + 1.3) * 0.3) * _WindStrength * heightMask;

                posWS.x += sway;
                posWS.z += sway * 0.45;

                output.positionWS = posWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(posWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 N = normalize(input.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                // Soft wrapped diffuse lighting suitable for stylized foliage
                float ndl = saturate(abs(dot(N, mainLight.direction)) * 0.6 + 0.4);
                float3 ambient = SampleSH(float3(0, 1, 0)) * 0.85;
                float3 color = _BaseColor.rgb * (mainLight.color * ndl * mainLight.shadowAttenuation + ambient);

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Simple Lit"
}
