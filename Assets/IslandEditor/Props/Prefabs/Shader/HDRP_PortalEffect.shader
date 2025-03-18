Shader "Custom/HDRP_PortalEffect_ParticleApocalypse"
{
    Properties
    {
        [HDR]_CoreColor ("Core Color", Color) = (0.9, 0.1, 1, 1)
        [HDR]_ParticleColor1 ("Spark Color", Color) = (1, 0.3, 0.5, 1)
        [HDR]_ParticleColor2 ("Energy Color", Color) = (0.2, 0.8, 1, 1)
        _SwirlSpeed ("Swirl Speed", Range(0, 10)) = 3
        _ParticleDensity ("Particle Density", Range(100, 1000)) = 600
        _ParticleSpeed ("Particle Speed", Range(0, 10)) = 4
        _GlowIntensity ("Glow Intensity", Range(1, 50)) = 15
        _TwinkleSpeed ("Twinkle Speed", Range(0, 20)) = 8
        _ParticleSize ("Base Size", Range(0.01, 0.3)) = 0.08
        _VortexStrength ("Vortex Strength", Range(0, 2)) = 0.7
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
            Name "ParticleStorm"
            Tags { "LightMode" = "ForwardOnly" }
            
            Blend One OneMinusSrcAlpha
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
                float4 _ParticleColor1;
                float4 _ParticleColor2;
                float _SwirlSpeed;
                float _ParticleDensity;
                float _ParticleSpeed;
                float _GlowIntensity;
                float _TwinkleSpeed;
                float _ParticleSize;
                float _VortexStrength;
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

            // Improved noise functions
            float hash(float n) { return frac(sin(n)*43758.5453); }
            float noise(float3 x) { return hash(dot(x, float3(12.9898,78.233,45.164))); }

            // PARTICLE SYSTEM 1: High-speed sparks
            float3 sparkParticles(float2 uv, float density, float time)
            {
                float2 grid = floor(uv * density);
                float2 f = frac(uv * density);
                
                float2 offset = float2(
                    sin(time * 3.0 + grid.x * 10.0),
                    cos(time * 2.5 + grid.y * 7.0)
                ) * 0.2;
                
                float dist = length((f - 0.5) + offset);
                float spark = smoothstep(0.5, 0.0, dist) * 
                            saturate(sin(time * 10.0 + grid.x * 50.0));
                
                return _ParticleColor1.rgb * spark * 2.0;
            }

            // PARTICLE SYSTEM 2: Swirling energy trails
            float3 energyTrails(float2 uv, float time)
            {
                float2 polarUV = float2(
                    atan2(uv.y - 0.5, uv.x - 0.5) / (2.0 * PI),
                    length(uv - 0.5)
                );
                
                float trail = sin(polarUV.x * 20.0 + time * 5.0 - polarUV.y * 50.0);
                trail *= smoothstep(0.4, 0.0, polarUV.y);
                
                return _ParticleColor2.rgb * trail * 2.0;
            }

            // PARTICLE SYSTEM 3: Vortex particles
            float3 vortexParticles(float2 uv, float time)
            {
                float2 vortexUV = uv * 2.0 - 1.0;
                float angle = atan2(vortexUV.y, vortexUV.x);
                float radius = length(vortexUV);
                
                float2 distorted = float2(
                    angle * 0.5 + time * _SwirlSpeed,
                    radius - time * 0.5
                );
                
                float particle = sin(distorted.x * 20.0 + distorted.y * 50.0);
                particle *= smoothstep(0.3, 0.0, radius);
                
                return lerp(_ParticleColor1.rgb, _ParticleColor2.rgb, sin(time)) * particle;
            }

            // PARTICLE SYSTEM 4: Pixel dust
            float3 pixelDust(float2 uv, float density, float time)
            {
                float2 grid = floor(uv * density);
                float2 f = frac(uv * density);
                
                float life = hash(grid.x + grid.y * 100.0);
                float size = _ParticleSize * (sin(time * 5.0 + grid.x) * 0.5 + 0.8);
                
                float dist = length(f - 0.5);
                float dust = smoothstep(size * 1.5, 0.0, dist) * 
                           saturate(sin(time * 8.0 + grid.x * 30.0) * 2.0);
                
                return lerp(_ParticleColor1, _ParticleColor2, life).rgb * dust;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                
                float2 uv = input.uv;
                float time = _Time.y;
                
                // Calculate vortex distortion
                float2 centerVec = uv - 0.5;
                float vortexPower = _VortexStrength * (1.0 - length(centerVec));
                float2 vortexUV = uv + float2(
                    sin(time * 2.0 + centerVec.y * 10.0),
                    cos(time * 1.8 + centerVec.x * 8.0)
                ) * vortexPower * 0.1;

                // Combine all particle systems
                float3 particles = 0;
                particles += sparkParticles(vortexUV, _ParticleDensity, time);
                particles += energyTrails(vortexUV, time) * 1.5;
                particles += vortexParticles(vortexUV, time) * 0.7;
                particles += pixelDust(vortexUV, _ParticleDensity * 2.0, time) * 0.5;

                // Core radiation
                float coreMask = smoothstep(0.5, 0.0, length(uv - 0.5));
                float4 core = _CoreColor * coreMask * 3.0;
                
                // Final composition
                float4 finalColor = float4(particles * _GlowIntensity, coreMask);
                finalColor.rgb += core.rgb * (sin(time) * 0.5 + 0.7);
                finalColor.a = saturate(finalColor.a + length(particles) * 0.3);

                return finalColor * _GlowIntensity;
            }
            ENDHLSL
        }
    }
    
    Fallback "Hidden/HDRP/FallbackError"
}