// Roketin arkasındaki kesintisiz alev. UV.x roketten uzaklık (0 = roket, 1 = iz sonu);
// gürültü tahtaya sabittir, alev roketle kaymaz, geçtiği yerde yanıp söner.
Shader "Match3/RocketFlame"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Gurultu", 2D) = "gray" {}
        _Hot ("Sicak", Color) = (1, 0.93, 0.36, 1)
        _Fire ("Alev", Color) = (1, 0.60, 0.12, 1)
        _Ash ("Sonen", Color) = (0.96, 0.40, 0.08, 1)
        _Travel ("Gidilen yol", Float) = 1
        _Reach ("Iz boyu", Float) = 3
        _Half ("Yari kalinlik", Float) = 0.23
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
                half4 _Hot, _Fire, _Ash;
                float _Travel, _Reach, _Half;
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

            half4 Frag(Varyings input) : SV_Target
            {
                // Quad, izin o anki boyuna uzatılır; gerçek uzaklık yine iz boyuna göredir.
                float behind = input.uv.x * min(_Travel, _Reach);
                float age = behind / _Reach;
                float side = input.uv.y * 2 - 1;
                float place = _Travel - behind;

                float2 at = float2(place, side * _Half);

                // Kabarcıklı bulut: iri puflar gövdeyi, ince puflar kenarı işler. Yavaşça geriye kayar.
                half puff = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, at * float2(0.55, 0.85) + float2(_Time.y * 0.35, 0.21)).r;
                half fine = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, at * float2(0.80, 1.05) + float2(_Time.y * 0.70, 0.67)).g;
                half cloud = puff * 0.72 + fine * 0.28;

                // Kesintisiz bir hat: kenarı yalnız ince ince pürüzlüdür, dil dil kopmaz.
                float cool = smoothstep(0.30, 0.72, age);
                float fade = smoothstep(0.52, 1.0, age);
                float width = lerp(0.52, 0.64, saturate(behind * 5.0)) * lerp(1, 0.88, fade);
                float inner = 1 - abs(side) / width + (cloud - 0.5) * 0.52;

                // İçi bulutsu sarı-beyaz, kenarında ince turuncu saçak; geçtikten sonra
                // bütün hat birden soğuyup somon rengine döner.
                float heat = inner * 1.45 - 0.10 + (cloud - 0.5) * 0.55 + 0.42 * (1 - smoothstep(0.0, 0.30, age)) - cool * 0.75;
                half3 color = lerp(_Ash.rgb, _Fire.rgb, smoothstep(-0.10, 0.22, heat));
                color = lerp(color, _Hot.rgb, smoothstep(0.14, 0.48, heat));
                color = lerp(color, half3(1, 1, 0.80), smoothstep(0.85, 1.45, heat));

                float flame = smoothstep(-0.02, lerp(0.16, 0.55, fade), inner);
                flame *= lerp(1, smoothstep(fade * 1.1 - 0.45, fade * 1.1 + 0.25, cloud), step(0.001, fade)) * (1 - fade * fade);
                flame *= smoothstep(-0.02, 0.05, place + 0.02);

                // Hattın çevresindeki yumuşak turuncu ışık
                float halo = exp(-pow(abs(side) / width, 2) * 1.6) * smoothstep(1.0, 0.75, abs(side)) * (1 - fade) * 0.30;

                half cover = flame * lerp(1, 0.75, cool);
                return half4(color * flame * lerp(1, 0.80, cool) + _Fire.rgb * halo * (1 - flame), cover + halo * 0.5 * (1 - cover));
            }
            ENDHLSL
        }
    }
}
