Shader "Custom/PortalShader"
{
    Properties
    {
        _Speed ("Speed", Range(0, 10)) = 5
        _GlowIntensity ("Glow Intensity", Range(0, 5)) = 2.5
        _Distortion ("Distortion", Range(0, 3)) = 1.5
        _PulseSpeed ("Pulse Speed", Range(0, 10)) = 3.0
        _ColorShift ("Color Shift", Range(0, 1)) = 0.2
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

            // Procedural Noise Function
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

            // Plasma Glow
            float Plasma(float2 uv, float time)
            {
                float2 p = uv * 8.0 - 4.0;
                float v = sin(p.x * 1.2 + time) + sin(p.y * 1.2 + time * 1.1);
                v += sin((p.x + p.y) * 2.0 + time * 1.2);
                v += sin(length(p) * 3.0 - time);
                return v * 0.5 + 0.5;
            }

            // Glitchy Pulse
            float Pulse(float time)
            {
                return 0.5 + 0.5 * sin(time * _PulseSpeed);
            }

            // Edge Lightning Effect
            float EdgeLightning(float2 uv, float time)
            {
                float glow = noise(uv * 10.0 + time) * 0.5;
                float edge = smoothstep(0.48, 0.5, distance(uv, float2(0.5, 0.5)));
                return edge * glow;
            }

            // Color Shift
            float3 ColorShift(float2 uv, float time)
            {
                return float3(sin(time * _ColorShift + uv.x * 4.0),
                              cos(time * _ColorShift + uv.y * 4.0),
                              sin(time * _ColorShift + uv.x * uv.y * 8.0));
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float time = _Time.y;

                // Apply swirl
                float2 uv = Swirl(IN.uv, time);

                // Generate effects
                float plasma = Plasma(uv, time);
                float pulse = Pulse(time);
                float edge = EdgeLightning(uv, time);
                float3 color = ColorShift(uv, time);

                // Combine all effects
                float glow = (plasma * _GlowIntensity) + (pulse * 0.3) + edge;
                half4 finalColor;
                finalColor.rgb = color * glow;
                finalColor.a = smoothstep(0.55, 0.2, length(uv - 0.5)); // Soft fade on edges

                return finalColor;
            }
            ENDHLSL
        }
    }
    FallBack "Transparent"
}
