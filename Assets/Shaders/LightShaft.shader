Shader "IslandFishing/LightShaft"
{
    Properties
    {
        _Color ("Shaft Color", Color) = (1.0, 0.90, 0.64, 0.12)
        _Intensity ("Intensity", Range(0.0, 1.0)) = 0.32
        _Softness ("Edge Softness", Range(0.5, 4.0)) = 1.8
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+50"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "LightShaftPass"
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Intensity;
                float _Softness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(posWS);
                output.uv = input.uv;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(posWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Soft vertical & horizontal fade
                float horizFade = sin(saturate(input.uv.x) * 3.14159);
                horizFade = pow(saturate(horizFade), _Softness);

                float vertFade = smoothstep(0.0, 0.35, input.uv.y) * smoothstep(1.0, 0.20, input.uv.y);

                // Fade when viewed edge-on to avoid flat card artifact
                float viewFade = saturate(abs(dot(normalize(input.normalWS), normalize(input.viewDirWS))));
                viewFade = smoothstep(0.05, 0.55, viewFade);

                float alpha = horizFade * vertFade * viewFade * _Color.a * _Intensity;
                return half4(_Color.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
