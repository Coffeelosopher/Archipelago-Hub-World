Shader "Custom/CartoonyWaterShader" {
    Properties {
        _WaveAmplitude ("Wave Amplitude", Float) = 0.2
        _WaveFrequency ("Wave Frequency", Float) = 1.0
        _WaveSpeed ("Wave Speed", Float) = 1.0
        _GradientTex ("Gradient Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            sampler2D _GradientTex;
            float4 _Color;
            float _WaveAmplitude;
            float _WaveFrequency;
            float _WaveSpeed;

            struct appdata {
                float4 vertex : POSITION;
            };

            // Using 'nointerpolation' to enforce flat interpolation for a faceted look.
            struct v2f {
                float4 pos : SV_POSITION;
                nointerpolation float wave : TEXCOORD0;
            };

            v2f vert (appdata v) {
                v2f o;
                // Calculate wave offsets based on world-space X and Z.
                float waveX = sin((v.vertex.x + _Time.y * _WaveSpeed) * _WaveFrequency);
                float waveZ = cos((v.vertex.z + _Time.y * _WaveSpeed) * _WaveFrequency);
                float wave = (waveX + waveZ) * _WaveAmplitude;
                
                // Displace the vertex.
                float4 displaced = v.vertex;
                displaced.y += wave;
                
                // Pass the wave value for flat color lookup.
                o.wave = wave;
                o.pos = UnityObjectToClipPos(displaced);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target {
                // Normalize the wave value from [-2*_WaveAmplitude, 2*_WaveAmplitude] to [0,1]
                float t = saturate((i.wave + 2.0 * _WaveAmplitude) / (4.0 * _WaveAmplitude));
                fixed4 gradientColor = tex2D(_GradientTex, float2(t, 0.0));
                return gradientColor * _Color;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
