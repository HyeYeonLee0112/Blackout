Shader "Blackout/GuardianPlasma"
{
    Properties
    {
        _Trail ("Trail", Float) = 0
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
                float _Trail;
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

            // 서로 다른 각도로 회전하는 타원에 작은 굴곡을 더한다.
            float Filament(float2 p, float angle, float stretch)
            {
                float s, c;
                sincos(angle, s, c);
                float2 q = mul(float2x2(c, -s, s, c), p);
                float ripple = sin(q.x * 23 + angle) * sin(q.y * 18) * 0.026;
                float d = abs(length(q * float2(1, stretch)) - 0.5 + ripple);
                return exp2(-55 * d);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv;
                float t = _Time.y * 4;
                half3 amber = half3(1, 0.16, 0.006);
                if (_Trail > 0.5)
                {
                    float head = saturate(0.5 - p.x * 0.5);
                    float y = p.y + sin(p.x * 12 + t * 6) * 0.07;
                    float glow = exp2(-8 * y * y) + exp2(-100 * y * y);
                    return half4(amber * head * glow, 1);
                }

                float r2 = dot(p, p);
                float arcs = Filament(p, t, 1.15) + Filament(p, -t, 1.8)
                           + Filament(p, t * 0.6 + 2, 2.5);
                float corona = exp2(-6 * r2) * saturate(2 - 2 * r2);
                half3 core = half3(3, 1.8, 0.95) * exp2(-27 * r2);
                return half4(core + amber * (1.65 * corona + 3 * arcs), 1);
            }
            ENDHLSL
        }
    }
}
