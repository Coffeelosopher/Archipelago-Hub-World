Shader "Custom/HDRP_NetherPortal"
{
    Properties
    {
        [HDR]_CoreColor ("Core Color", Color) = (0.8, 0.2, 1, 1)
        [HDR]_ParticleColor ("Particle Color", Color) = (1, 0.5, 0.8, 1)
        _SwirlSpeed ("Swirl Speed", Range(0, 5)) = 2
        _SwirlStrength ("Swirl Strength", Range(0, 2)) = 0.5
        _ParticleDensity ("Particle Density", Range(50, 500)) = 300
        _ParticleSpeed ("Particle Speed Multiplier", Range(0, 5)) = 2.5
        _GlowIntensity ("Glow Intensity", Range(1, 20)) = 8
        _ParticleSize ("Particle Size", Range(0.01, 0.2)) = 0.05
        _TwinkleSpeed ("Twinkle Speed", Range(0, 10)) = 4
    }
    
    SubShader
    {
        Tags 
        { 
            "RenderPipeline"="HDRenderPipeline" 
            "RenderType"="Transparent" 
            "Queue"="Transparent" 
        }

        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            
            Blend One One // Additive blending
            ZWrite Off
            Cull Off
            
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _ParticleColor;
                float _SwirlSpeed;
                float _SwirlStrength;
                float _ParticleDensity;
                float _ParticleSpeed;
                float _GlowIntensity;
                float _ParticleSize;
                float _TwinkleSpeed;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.worldPos = GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS));
                return output;
            }

            // Improved noise functions for particle variation
            float hash(float n) { return frac(sin(n) * 43758.5453); }
            float noise(float2 x) { return hash(dot(x, float2(12.9898, 78.233))); }

            // Particle generator with multiple layers
            float3 generateParticles(float2 uv, float density, float speed, float time)
            {
                float3 particles = 0;
                
                // Create 3 layers of particles with different behaviors
                for(int i = 0; i < 3; i++)
                {
                    float layerOffset = i * 0.3;
                    
                    // Grid-based particles with spiral motion
                    float2 grid = floor(uv * density + float2(time * 0.2 * speed, 0));
                    float2 particleUV = frac(uv * density + layerOffset);
                    
                    // Spiral movement
                    float angle = time * speed + hash(grid.x + grid.y * 100.0);
                    float2 spiralOffset = float2(sin(angle), cos(angle)) * 0.2;
                    
                    // Particle position and size
                    float2 particlePos = (particleUV - 0.5) * 2.0 + spiralOffset;
                    float dist = length(particlePos);
                    
                    // Size variation with twinkle
                    float size = _ParticleSize * (sin(time * _TwinkleSpeed + grid.x) * 0.5 + 0.8);
                    float particle = smoothstep(size * 1.2, 0.0, dist);
                    
                    // Color variation
                    float hueVariation = hash(grid.x + grid.y + i * 100.0);
                    float3 particleColor = lerp(_ParticleColor.rgb, _CoreColor.rgb, hueVariation);
                    
                    particles += particle * particleColor * (1.0 + sin(time * 3.0 + grid.x * 10.0));
                }
                
                return particles;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                
                float2 uv = input.uv;
                float time = _Time.y;
                
                // Swirling effect
                float2 center = uv - 0.5;
                float swirl = _SwirlStrength * length(center) + time * _SwirlSpeed;
                float2 swirledUV = float2(
                    cos(swirl) * center.x - sin(swirl) * center.y,
                    sin(swirl) * center.x + cos(swirl) * center.y
                ) + 0.5;
                
                // Generate multiple particle layers
                float3 particles = 0;
                particles += generateParticles(swirledUV, _ParticleDensity, _ParticleSpeed * 0.8, time);
                particles += generateParticles(swirledUV * 1.3, _ParticleDensity * 0.7, _ParticleSpeed * 1.2, time + 0.5);
                particles += generateParticles(swirledUV * 0.7, _ParticleDensity * 1.2, _ParticleSpeed * 0.6, time + 0.8);
                
                // Core glow
                float radial = 1.0 - smoothstep(0.3, 0.7, length(uv - 0.5));
                float4 coreGlow = _CoreColor * radial * 2.0;
                
                // Combine elements
                float4 finalColor = float4(particles * 0.8, radial);
                finalColor.rgb += coreGlow.rgb * _GlowIntensity;
                finalColor.a = saturate(finalColor.a + radial * 2.0);
                
                // Add temporal pulse
                float pulse = sin(time * 2.0) * 0.3 + 0.7;
                finalColor.rgb *= pulse;
                
                return finalColor * _GlowIntensity;
            }
            ENDHLSL
        }
    }
    
    Fallback "Hidden/HDRP/FallbackError"
}