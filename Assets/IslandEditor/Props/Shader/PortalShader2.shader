Shader "Custom/PortalShader2"
{
    Properties
    {
        _Speed ("Speed", Range(0, 10)) = 5
        _GlowIntensity ("Glow Intensity", Range(0, 5)) = 3
        _Distortion ("Distortion", Range(0, 3)) = 1.5
        _PulseSpeed ("Pulse Speed", Range(0, 10)) = 5
        _ColorShift ("Color Shift", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 600

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Speed;
            float _GlowIntensity;
            float _Distortion;
            float _PulseSpeed;
            float _ColorShift;

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.pos = TransformObjectToHClip(IN.vertex.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            // Procedural Noise
            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = hash(i);
                float b = hash(i + float2(1.0, 0.0));
                float c = hash(i + float2(0.0, 1.0));
                float d = hash(i + float2(1.0, 1.0));

                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(a, b, u.x) + (c - a) * u.y * (1.0 - u.x) + (d - b) * u.x * u.y;
            }

            // Swirl Effect
            float2 Swirl(float2 uv, float time)
            {
                float2 center = float2(0.5, 0.5);
                float2 delta = uv - center;
                float radius = length(delta);
                float angle = atan2(delta.y, delta.x) + _Distortion * sin(time * _Speed * 0.5);
                return center + float2(cos(angle), sin(angle)) * radius;
            }

            // Plasma Energy Core
            float Plasma(float2 uv, float time)
            {
                float2 p = uv * 8.0 - 4.0;
                float v = sin(p.x * 1.5 + time * 2.0) + sin(p.y * 1.5 + time * 1.8);
                v += sin((p.x + p.y) * 3.0 + time * 2.5);
                v += sin(length(p) * 4.0 - time * 1.5);
                return v * 0.5 + 0.5;
            }

            // Pulse Effect
            float Pulse(float time)
            {
                return 0.5 + 0.5 * sin(time * _PulseSpeed);
            }

            // Fractal Lightning
            float Lightning(float2 uv, float time)
            {
                float glow = noise(uv * 10.0 + time) * 0.8;
                float edge = smoothstep(0.45, 0.5, distance(uv, float2(0.5, 0.5)));
                return edge * glow;
            }

            // Extreme Purple Color Shift
            float3 PurpleShifter(float2 uv, float time)
            {
                return float3(0.8 + 0.2 * sin(time * _ColorShift + uv.x * 6.0),
                              0.2 + 0.1 * cos(time * _ColorShift + uv.y * 8.0),
                              1.0 + 0.2 * sin(time * _ColorShift + uv.x * uv.y * 12.0));
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float time = _Time.y;

                // Swirl effect to warp spacetime
                float2 uv = Swirl(IN.uv, time);

                // Generate all effects
                float plasma = Plasma(uv, time);
                float pulse = Pulse(time);
                float lightning = Lightning(uv, time);
                float3 purpleColor = PurpleShifter(uv, time);

                // Combine all effects
                float glow = (plasma * _GlowIntensity) + (pulse * 0.5) + lightning;
                half4 finalColor;
                finalColor.rgb = purpleColor * glow;
                finalColor.a = smoothstep(0.55, 0.2, length(uv - 0.5)); // Soft fade at edges

                return finalColor;
            }
            ENDHLSL
        }
    }
    FallBack "Transparent"
}
