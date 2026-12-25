// Parçacıklar: dokunun kırmızı kanalı sıcak çekirdek, alfası şekil. Çekirdek beyaza, kenar parçacık rengine boyanır.
Shader "Match3/VfxSprite"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Doku", 2D) = "white" {}
        _Core ("Cekirdek beyazligi", Range(0, 1)) = 0.9
        _Additive ("Isik gibi eklenme", Range(0, 1)) = 0.6
        _Strength ("Guc", Range(0, 3)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half _Core, _Additive, _Strength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half alpha = saturate(shape.a * input.color.a * _Strength);
                half3 color = lerp(input.color.rgb, half3(1, 1, 1), shape.r * _Core);
                return half4(color * alpha, alpha * (1 - _Additive));
            }
            ENDHLSL
        }
    }
}
