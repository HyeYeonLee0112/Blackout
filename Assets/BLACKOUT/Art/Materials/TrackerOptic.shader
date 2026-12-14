Shader "Blackout/TrackerOptic"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 0.09, 0.035, 1)
        _Energy ("Energy", Range(0,1)) = 1
        _Flare ("Emitter", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            Cull Off
            ZWrite Off
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Energy;
                float _Flare;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv * 2.0 - 1.0;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 텍스처 좌표로 광량을 계산해 가까운 거리에서도 중심선이 뭉개지지 않게 한다.
                float2 p = abs(input.uv);
                float pixel = max(fwidth(input.uv.y), 0.0001);
                float d = p.y / pixel;
                float core = exp2(-d * d * 0.75);
                float halo = exp2(-d * 0.32) * saturate(1.0 - p.y);
                float intensity = _Energy * _Energy;
                float3 color = _Tint.rgb * (halo * 2.8 + core) * _Energy + core * intensity * 2.0;

                if (_Flare > 0.5)
                {
                    // 원형 발광에 얇은 가로 섬광을 겹치고 충전 중에는 섬광을 억제한다.
                    float r = length(p);
                    float glow = exp2(-r * 13.0);
                    float spot = exp2(-r * r * 850.0);
                    float streak = exp2(-p.y * 145.0) * pow(saturate(1.0 - p.x), 2.0);
                    color = _Tint.rgb * (glow * 2.4 * intensity + streak * 5.0 * intensity * intensity + spot * _Energy);
                    color += (spot * 4.0 + streak * 0.7) * intensity * intensity;
                }
                return half4(color, 0);
            }
            ENDHLSL
        }
    }
}
