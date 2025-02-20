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
            #include "UnityCG.cginc"
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog

            sampler2D _GradientTex;
            float4 _Color;
            float _WaveAmplitude;
            float _WaveFrequency;
            float _WaveSpeed;

            struct appdata {
                float4 vertex : POSITION;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                nointerpolation float wave : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            v2f vert (appdata v) {
                v2f o;
                float waveX = sin((v.vertex.x + _Time.y * _WaveSpeed) * _WaveFrequency);
                float waveZ = cos((v.vertex.z + _Time.y * _WaveSpeed) * _WaveFrequency);
                float wave = (waveX + waveZ) * _WaveAmplitude;

                float4 displaced = v.vertex;
                displaced.y += wave;

                o.wave = wave;
                o.pos = UnityObjectToClipPos(displaced);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target {
                float t = saturate((i.wave + 2.0 * _WaveAmplitude) / (4.0 * _WaveAmplitude));
                fixed4 gradientColor = tex2D(_GradientTex, float2(t, 0.0));
                fixed4 finalColor = gradientColor * _Color;
                UNITY_APPLY_FOG(i.fogCoord, finalColor);
                return finalColor;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}