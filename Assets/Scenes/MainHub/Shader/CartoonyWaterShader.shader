Shader "Custom/CartoonyWaterShader_HDRP" {
    Properties {
        _WaveAmplitude ("Wave Amplitude", Float) = 0.2
        _WaveFrequency ("Wave Frequency", Float) = 1.0
        _WaveSpeed ("Wave Speed", Float) = 1.0
        _GradientTex ("Gradient Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)
    }
    SubShader {
        Tags { "RenderPipeline"="HDRenderPipeline" "RenderType"="Opaque" }
        Pass {
            Name "ForwardUnlit"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag

            // Include basic Unity functions.
            #include "UnityCG.cginc"

            // Declare texture and sampler.
            Texture2D<>(_GradientTex);
            SAMPLER(sampler_GradientTex);

            float4 _Color;
            float _WaveAmplitude;
            float _WaveFrequency;
            float _WaveSpeed;

            struct Attributes {
                float3 positionOS : POSITION;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float wave : TEXCOORD0;
            };

            Varyings Vert (Attributes IN) {
                Varyings OUT;
                float time = _Time.y;
                // Calculate wave displacement.
                float waveX = sin((IN.positionOS.x + time * _WaveSpeed) * _WaveFrequency);
                float waveZ = cos((IN.positionOS.z + time * _WaveSpeed) * _WaveFrequency);
                float wave = (waveX + waveZ) * _WaveAmplitude;
                float3 displacedPos = IN.positionOS;
                displacedPos.y += wave;

                // Transform the displaced vertex from object space to clip space.
                float4 worldPos = mul(unity_ObjectToWorld, float4(displacedPos, 1.0));
                OUT.positionCS = mul(UNITY_MATRIX_VP, worldPos);
                OUT.wave = wave;
                return OUT;
            }

            float4 Frag(Varyings IN) : SV_Target {
                // Remap the wave value to the 0-1 range.
                float t = saturate((IN.wave + 2.0 * _WaveAmplitude) / (4.0 * _WaveAmplitude));
                float4 gradientColor = tex2D(sampler_GradientTex, float2(t, 0.0));
                float4 finalColor = gradientColor * _Color;
                return finalColor;
            }
            ENDHLSL
        }
    }
    FallBack "HDRenderPipeline/Unlit"
}
