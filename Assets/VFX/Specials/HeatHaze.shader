// Roketin alevinin çevresindeki sıcak hava: arkadaki görüntü yukarı doğru dalgalanır.
// Boyunu ve yerini alevle birlikte RocketHalf sürer. UV.x roketten uzaklık (0 = roket, 1 = iz sonu).
Shader "Match3/HeatHaze"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Gurultu", 2D) = "gray" {}
        _Heat ("Titreme (birim)", Range(0, 0.15)) = 0.05
        _Travel ("Gidilen yol", Float) = 1
        _Reach ("Iz boyu", Float) = 3
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Stencil
        {
            Ref 1
            Comp Greater
        }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "HeatDistortion.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Heat, _Travel, _Reach;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float behind = input.uv.x * min(_Travel, _Reach);
                float age = behind / _Reach;
                float side = abs(input.uv.y * 2 - 1);

                // Hattın üstünde en güçlü, kenara doğru söner; roket geçtikten sonra yavaşça durulur.
                float hot = smoothstep(1.0, 0.35, side) * smoothstep(0.0, 0.10, age) * (1 - smoothstep(0.55, 1.0, age));
                float2 shift = Shimmer(input.positionWS.xy, 0.17) * (_Heat * hot);

                return half4(SceneShifted(input.positionWS, -shift), saturate(hot * 6));
            }
            ENDHLSL
        }
    }
}
