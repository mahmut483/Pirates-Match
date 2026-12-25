// Patlama topu: beyaz ışık hızla büyür, krem-altın topa döner, turuncu ışınlara ve pembe sise dağılır.
// Kırıkların arkasında çizilir; kendi rengi tahtanın mavisiyle karışmasın diye arkasını örter.
// Tek bir parçacıktır; ömrünün yüzdesi ve rastgele sayısı köşe akışından gelir (UV, AgePercent, StableRandom.x).
Shader "Match3/BlastBall"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Gurultu", 2D) = "gray" {}
        _White ("Ilk an", Color) = (1, 1, 1, 1)
        _Hot ("Sicak renk", Color) = (1, 0.97, 0.47, 1)
        _Edge ("Kenar rengi", Color) = (1, 0.62, 0.36, 1)
        _Rim ("Cember rengi", Color) = (1, 0.80, 0.16, 1)
        _Mist ("Sis rengi", Color) = (1, 0.72, 0.80, 1)
        _MistStrength ("Sis", Range(0, 1)) = 0.45
        _Life ("Omur (sn)", Float) = 0.8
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

            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);

            CBUFFER_START(UnityPerMaterial)
                half4 _White, _Hot, _Edge, _Rim, _Mist;
                half _MistStrength;
                float _Life;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Noise(float2 uv) { return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv); }

            float3 Hash(float n) { return frac(sin(float3(n, n + 17.3, n + 41.7)) * 43758.5453); }

            // Merkezden fırlayan ince ışın demeti: her dilimde bir ışın; boyu, yeri ve
            // kalınlığı farklı, ucu sivri. k ışının üstündeki yerdir (0 dip, 1 uç).
            float Rays(float turn, float radius, float slices, float seed, float tail, float reach, out float k)
            {
                float slice = turn * slices;
                float3 rnd = Hash(fmod(floor(slice), slices) + seed * 91.0);
                float arc = abs(frac(slice) - 0.5 + (rnd.x - 0.5) * 0.6) * 6.2831853 * radius / slices;
                float tip = reach * lerp(0.60, 1.0, rnd.y);

                k = saturate((radius - tail) / max(tip - tail, 0.01));
                float width = lerp(0.042, 0.010, k) * step(0.25, rnd.z);
                return smoothstep(width, 0, arc) * smoothstep(0.0, 0.2, k) * smoothstep(1.0, 0.7, k);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv.xy * 2 - 1;
                float time = input.uv.z * _Life;
                float seed = input.uv.w;

                float radius = length(p);
                float turn = atan2(p.y, p.x) / 6.2831853 + 0.5;
                half4 cloud = Noise(p * 0.40 + seed + float2(0, time * 0.10));
                half fine = Noise(p * 0.75 - seed).g;
                half streak = Noise(float2(turn * 2 + seed, 0.5)).b;
                half feather = Noise(float2(turn * 5 + seed * 3, 0.5)).b;

                // Top hiç durmaz: patlar gibi açılır, yavaşlayarak büyümeye devam eder.
                float grow = 1 - exp(-time * 17);
                float reach = lerp(0.13, 0.66, grow) + time * 0.10;

                // Tam örten hâli yalnızca bir an sürer; açılması biterken şerit şerit
                // saydamlaşmaya başlar ve uzun uzun dağılır.
                float melt = smoothstep(0.10, 0.48, time);
                float holds = streak * 0.45 + cloud.a * 0.35 + feather * 0.20;
                float keep = smoothstep(melt * 1.55 - 0.55, melt * 1.55 + 0.02, holds) * (1 - melt * 0.35);
                float ragged = reach * (1 - melt * 0.30 * (1 - feather));
                float body = smoothstep(ragged, ragged * lerp(0.97, 0.55, melt), radius) * keep;

                half3 cream = lerp(_White.rgb, _Hot.rgb, smoothstep(0.06, 0.17, time) * lerp(0.75, 0.25, saturate(radius / reach)));
                cream = lerp(cream, _Mist.rgb, melt * 0.55 * saturate(radius / reach * 1.4));

                // Topun dışındaki ince altın kabuk: cam gibi saydam, kenarı parlak.
                float shell = reach * 1.09;
                float shellOn = smoothstep(0.07, 0.14, time) * (1 - smoothstep(0.17, 0.36, time));
                float glass = smoothstep(shell, shell - 0.012, radius) * smoothstep(shell * 0.70, shell, radius) * 0.45 * shellOn;
                float rim = exp(-pow((radius - shell) / 0.010, 2)) * 0.55 * shellOn;

                // Açılırken kenardan taşan tüylü parlama
                float outside = max(radius - reach, 0);
                float glow = exp(-outside * lerp(26, 7, feather)) * (1 - smoothstep(reach, reach - 0.02, radius)) * smoothstep(1.0, 0.8, radius);
                glow *= 1 - smoothstep(0.10, 0.30, time);

                // Işınlar kenardan dışa savrulur: sarı dip, turuncu gövde, pembe uç.
                float fly = 1 - pow(1 - saturate((time - 0.09) / 0.42), 3);
                float ka, kb;
                float rays = Rays(turn, radius, 34, seed, fly * 0.58, 0.52 + fly * 0.48, ka);
                float back = Rays(turn, radius, 21, seed + 0.37, fly * 0.34, 0.40 + fly * 0.48, kb);
                float beams = max(rays, back * 0.7) * smoothstep(0.12, 0.22, time) * (1 - smoothstep(0.30, 0.66, time));
                float along = max(ka * step(0.01, rays), kb * step(0.01, back));
                half3 beam = lerp(_Hot.rgb, _Edge.rgb, smoothstep(0.0, 0.55, along));
                beam = lerp(beam, _Mist.rgb, smoothstep(0.36, 0.62, time) * 0.7);

                // Ortada en son sönen kor: sarıdan pembeye
                float cool = smoothstep(0.32, 0.58, time);
                float ember = exp(-radius * radius * lerp(11, 20, cool)) * (0.55 + 0.45 * fine);
                ember *= smoothstep(0.12, 0.24, time) * (1 - smoothstep(0.32, 0.68, time));

                // Pembe-beyaz sis
                float mist = smoothstep(0.30, 0.85, cloud.a * 0.7 + fine * 0.3) * smoothstep(0.80, 0.15, radius) * _MistStrength;
                mist *= smoothstep(0.16, 0.32, time) * (1 - smoothstep(0.45, 0.98, time));

                // Top arkasını büyük ölçüde örter ki tahtanın mavisi rengini soldurmasın; ince ışıklar üstüne eklenir.
                half3 light = _Mist.rgb * mist;
                half cover = mist * 0.75;
                light += lerp(_Rim.rgb, _White.rgb, 0.45) * glass * 1.2;
                cover = max(cover, glass * 0.6);
                light = light * (1 - beams) + beam * beams;
                cover = cover * (1 - beams) + beams * 0.55;
                light = light * (1 - body) + cream * body;
                cover = cover * (1 - body) + body * 0.80;
                light += _Rim.rgb * rim + lerp(_Edge.rgb, _White.rgb, 0.45) * glow * 0.8 + lerp(lerp(_Hot.rgb, _Rim.rgb, 0.45), _Mist.rgb, cool) * ember * 1.1;
                cover = max(cover, ember * 0.85);

                return half4(light * input.color.rgb, saturate(cover)) * input.color.a;
            }
            ENDHLSL
        }
    }
}
