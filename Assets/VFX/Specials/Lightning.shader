// Işık topunun şimşeği. Şerit topdan (UV.x = 0) taşa (UV.x = 1) uzanır; kıvrımlar gürültüden
// gelir, saniyede birkaç kez yeniden kırılır. _Head uzayan uç, _Tail kopan kuyruktur.
Shader "Match3/Lightning"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Gurultu", 2D) = "gray" {}
        _Core ("Cekirdek", Color) = (1, 1, 1, 1)
        _Edge ("Kenar", Color) = (0.36, 0.86, 1, 1)
        _Glow ("Isima", Color) = (0.42, 0.36, 1, 1)
        _Bend ("Kivrim (seridin yarisina orani)", Range(0, 1)) = 0.55
        _Head ("Uc", Range(0, 1)) = 1
        _Tail ("Kuyruk", Range(0, 1)) = 0
        _Length ("Boy (birim)", Float) = 2
        _Seed ("Tohum", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        // Başlık ve alt çubuktaki maskelerin arkasında kalır. Mesh'lerde Mask Interaction
        // alanı bu çizicide işlemiyor, aynı sınama elle yapılır.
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);

            CBUFFER_START(UnityPerMaterial)
                half4 _Core, _Edge, _Glow;
                float _Bend, _Head, _Tail, _Length, _Seed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            // Telin şerit içindeki yeri (-1..1); iki ucu sabit, ortası savrulur.
            float Wire(float along, float strand)
            {
                float place = along * _Length;
                float beat = floor(_Time.y * 16 + _Seed) * 0.37 + strand * 0.29 + _Seed;
                float wide = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(place * 0.16, beat), 0).g - 0.5;
                float fine = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(place * 0.33, beat * 1.7), 0).a - 0.5;
                float hold = saturate(along * _Length * 2.2) * saturate((1 - along) * _Length * 2.2);

                return (wide * 1.35 + fine * 0.55) * _Bend * hold;
            }

            // x: ince çekirdek, y: çevresindeki ışıma
            half2 Strand(float2 at, float strand, float thickness)
            {
                const float step = 0.01;
                float wire = Wire(at.x, strand);
                float slope = (Wire(at.x + step, strand) - wire) / (step * _Length * 2);
                float distance = abs(at.y - wire) / sqrt(1 + slope * slope);

                return half2(smoothstep(thickness, thickness * 0.35, distance), exp(-distance * distance * 26));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 at = float2(input.uv.x, input.uv.y * 2 - 1);

                half2 main = Strand(at, 0, 0.115);
                half2 side = Strand(at, 1, 0.055);

                float soft = 0.10 / max(_Length, 0.1);
                half visible = smoothstep(_Head + soft, _Head, at.x) * smoothstep(_Tail - soft * 2, _Tail + soft, at.x + 0.001);
                visible *= smoothstep(1.0, 0.75, abs(at.y));

                half core = max(main.x, side.x * 0.7);
                half3 color = lerp(_Edge.rgb, _Core.rgb, smoothstep(0.25, 0.8, core)) * core;
                half halo = saturate(main.y * 0.75 + side.y * 0.25) * (1 - core);

                color += lerp(_Glow.rgb, _Edge.rgb, main.y * 0.6) * halo;

                return half4(color, core + halo * 0.35) * visible;
            }
            ENDHLSL
        }
    }
}
