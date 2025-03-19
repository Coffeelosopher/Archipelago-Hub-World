Shader "Custom/CartoonyWaterShader_HDRP" {
    Properties {
        _WaveAmplitude ("Wave Amplitude", Float) = 0.2
        _WaveFrequency ("Wave Frequency", Float) = 1.0
        _WaveSpeed ("Wave Speed", Float) = 1.0
        [NoScaleOffset] _GradientTex ("Gradient Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)
    }
    SubShader {
        Tags { 
            "RenderPipeline"="HDRenderPipeline" 
            "RenderType"="Opaque" 
            "Queue"="Geometry"
        }
        
        Pass {
            Name "ForwardUnlit"
            Tags { "LightMode" = "ForwardOnly" }
            
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag

            // HDRP Core Includes
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPass.cs.hlsl"

            TEXTURE2D(_GradientTex);
            SAMPLER(sampler_GradientTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _WaveAmplitude;
                float _WaveFrequency;
                float _WaveSpeed;
            CBUFFER_END

            struct Attributes {
                float3 positionOS : POSITION;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float wave : TEXCOORD0;
            };

            Varyings Vert(Attributes IN) {
                Varyings OUT;
                float time = _Time.y;
                
                // Calculate wave displacement
                float waveX = sin((IN.positionOS.x + time * _WaveSpeed) * _WaveFrequency);
                float waveZ = cos((IN.positionOS.z + time * _WaveSpeed) * _WaveFrequency);
                float wave = (waveX + waveZ) * _WaveAmplitude;
                
                // Apply displacement
                float3 displacedPos = IN.positionOS;
                displacedPos.y += wave;
                
                // Quantize the vertex position for a low-poly polygonal effect.
                // The polygonFactor determines how coarse the grid is. 
                // Higher values result in smaller polygons.
                float polygonFactor = 10.0;
                displacedPos = floor(displacedPos * polygonFactor + 0.5) / polygonFactor;

                // Transform to world and clip space (HDRP specific functions)
                float3 worldPos = TransformObjectToWorld(displacedPos);
                OUT.positionCS = TransformWorldToHClip(worldPos);
                OUT.wave = wave;
                
                return OUT;
            }

            float4 Frag(Varyings IN) : SV_Target {
                // Remap wave value to 0-1 range
                float t = saturate((IN.wave + 2.0 * _WaveAmplitude) / (4.0 * _WaveAmplitude));
                
                // Sample texture using HDRP's sampling macro
                float4 gradientColor = SAMPLE_TEXTURE2D(_GradientTex, sampler_GradientTex, float2(t, 0.0));
                float4 finalColor = gradientColor * _Color;
                
                return finalColor;
            }
            ENDHLSL
        }
    }
    FallBack "HDRP/Unlit"
}
