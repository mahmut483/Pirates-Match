// Açık deniz. Sprite'ın üst kenarı ufuktur; her piksel perspektifle su yüzeyine düşürülür,
// dalga dokusu (Ocean.png: RG eğim, B yükseklik, A köpük) üç ölçekte akar.
Shader "Match3/Ocean"
{
    Properties
    {
        [PerRendererData] _MainTex ("Dalga dokusu", 2D) = "gray" {}
        _Size ("Kapladığı alan (genişlik, derinlik)", Vector) = (7.6, 2.6, 0, 0)

        [Header(Dalga)]
        _EyeHeight ("Göz yüksekliği (m)", Range(2, 15)) = 5
        _WaveHeight ("Dalga boyu (yükseklik)", Range(0, 2)) = 1
        _Choppy ("Yüzey pürüzü", Range(0, 2)) = 1
        _Speed ("Dalga hızı", Range(0, 3)) = 1
        _Sailing ("Geminin ilerleyişi (m/sn)", Range(0, 6)) = 1.5
        _Foam ("Köpük", Range(0, 2)) = 1

        [Header(Cizgi film)]
        _Cartoon ("Çizgi film havası (0 = gerçekçi)", Range(0, 1)) = 0.9
        _ToonDark ("Koyu ton", Color) = (0.02, 0.35, 0.60, 1)
        _ToonMid ("Ana ton", Color) = (0.04, 0.52, 0.74, 1)
        _ToonLight ("Açık ton", Color) = (0.14, 0.71, 0.82, 1)
        _ToonCrest ("Dalga sırtı", Color) = (0.46, 0.86, 0.92, 1)

        [Header(Renk)]
        _Deep ("Derin su", Color) = (0.02, 0.20, 0.36, 1)
        _Shallow ("Işık geçen su", Color) = (0.05, 0.55, 0.62, 1)
        _SkyHigh ("Yansıyan gök", Color) = (0.42, 0.68, 0.86, 1)
        _HazeColor ("Ufuk pusu", Color) = (0.78, 0.88, 0.94, 1)
        _HazeDistance ("Pusun başladığı uzaklık (m)", Range(50, 2000)) = 520

        [Header(Gunes)]
        _SunColor ("Güneş rengi", Color) = (1, 0.93, 0.78, 1)
        _Sun ("Güneşin yeri (x, ufuktan yükseklik)", Vector) = (1.2, 0.42, 0, 0)
        _SunGlitter ("Sudaki parıltı", Range(0, 6)) = 2.8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Size, _Sun;
            float4 _Deep, _Shallow, _SkyHigh, _HazeColor, _SunColor;
            float4 _ToonDark, _ToonMid, _ToonLight, _ToonCrest;
            float _Cartoon, _EyeHeight, _WaveHeight, _Choppy, _Speed, _Sailing, _Foam, _HazeDistance, _SunGlitter;
            CBUFFER_END

            #define FOCAL 3.9
            #define TILE_BIG 64.0
            #define TILE_MID 23.0
            #define TILE_SMALL 7.3
            #define STEPS 7

            struct Attributes { float3 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            // Metre -> doku. Dokuda satırlar aşağı akar, dünyada y uzağa gider.
            float2 ToTile(float2 ground, float tile, float2 drift) { return frac(drift / tile) * float2(1, -1) + ground * float2(1, -1) / tile; }

            // Keskin ama tırtıksız renk sınırı.
            float Edge(float at, float value, float soft) { return smoothstep(at - soft, at + soft, value); }

            half4 Frag(Varyings input) : SV_Target
            {
                float x = (input.uv.x - 0.5) * _Size.x;
                float depth = (1.0 - input.uv.y) * _Size.y;
                float below = max(depth, 0.004);
                float time = _Time.y;

                float2 forward = float2(0, time * _Sailing);
                float2 driftBig = forward - float2(0.35, -1.0) * time * 3.1 * _Speed;
                float2 driftMid = forward - float2(-0.45, -0.8) * time * 2.0 * _Speed;
                float2 driftSmall = forward - float2(0.6, -0.5) * time * 1.2 * _Speed;

                // Düz su üzerindeki nokta; türevler buradan alınır ki tepe kenarında çizgi çıkmasın.
                float2 ray = float2(x, FOCAL);
                float2 flatGround = ray * (_EyeHeight / below);
                float2 gradX = ddx(flatGround), gradY = ddy(flatGround);
                float distance = flatGround.y;

                // Ön dalgalar arkadakini kapatsın: ışın dalga yüksekliğinin içinde adım adım ilerler.
                float crest = 1.35 * _WaveHeight;
                float lod = clamp(log2(distance * 0.035), 0.0, 6.0);
                float entry = (_EyeHeight - crest) / below;
                float stride = 2.0 * crest / below / STEPS;
                float reach = entry, height = 0, gapBefore = crest;
                float hit = 0, found = 0;
                for (int i = 0; i <= STEPS; i++)
                {
                    float at = entry + stride * i;
                    float2 spot = ToTile(ray * at, TILE_BIG, driftBig);
                    float surface = (SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, spot, lod).b - 0.5) * 2.8 * _WaveHeight;
                    float gap = (_EyeHeight - depth * at) - surface;
                    float now = step(gap, 0.0) * (1.0 - found);
                    float back = gap / min(gap - gapBefore, -1e-4);
                    hit += now * (at - stride * saturate(back));
                    height += now * surface;
                    found += now;
                    gapBefore = lerp(gap, gapBefore, found);
                    reach = at;
                }
                hit = lerp(reach, hit, found);
                float2 ground = ray * lerp(hit, _EyeHeight / below, saturate(distance / 700.0));

                // Çizgi filmde ince kırışık yoktur: doku bulanık okunur, iri şekiller kalır.
                float blur = lerp(1.0, 3.5, _Cartoon);
                gradX *= blur;
                gradY *= blur;

                half4 big = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, ToTile(ground, TILE_BIG, driftBig), gradX * float2(1, -1) / TILE_BIG, gradY * float2(1, -1) / TILE_BIG);
                half4 mid = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, ToTile(ground, TILE_MID, driftMid), gradX * float2(1, -1) / TILE_MID, gradY * float2(1, -1) / TILE_MID);
                half4 fine = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, ToTile(ground, TILE_SMALL, driftSmall), gradX * float2(1, -1) / TILE_SMALL, gradY * float2(1, -1) / TILE_SMALL);

                float2 slope = (big.rg - 0.5) * 3.2 * _WaveHeight
                             + ((mid.rg - 0.5) * 1.5 + (fine.rg - 0.5) * 1.1 * (1.0 - _Cartoon)) * _Choppy;
                float3 normal = normalize(float3(-slope.x, 1.0, -slope.y));
                float3 look = normalize(float3(x, -depth, FOCAL));

                // Yansıma: su yatık bakışta göğü, dik bakışta kendi rengini gösterir.
                float facing = saturate(dot(normal, -look));
                float fresnel = 0.02 + 0.98 * pow(1.0 - facing, 5.0);
                float3 mirrored = reflect(look, normal);
                float climb = saturate(abs(mirrored.y) * 1.7);
                float3 sky = lerp(_HazeColor.rgb, _SkyHigh.rgb, sqrt(climb));

                float3 sun = normalize(float3(_Sun.x, _Sun.y, FOCAL));
                float lift = saturate(big.b * 1.5 - 0.42);
                float through = pow(saturate(dot(look, sun)), 6.0) * 0.6 + 0.4;
                float nearness = saturate(depth * 0.85);
                float3 water = lerp(_Deep.rgb, _Shallow.rgb, saturate(lift * through * 1.1 + nearness * 0.35 + slope.y * 0.35));
                float3 color = lerp(water, sky, saturate(fresnel * 0.9));

                // Güneşin sudaki yolu: uzakta pürüz dokuda kaybolur, yerine parlama yayılır.
                float3 halfway = normalize(sun - look);
                float aligned = saturate(dot(normal, halfway));
                float far = saturate(distance / 350.0);
                float glint = pow(aligned, lerp(420.0, 90.0, far)) * lerp(3.2, 1.1, far);
                float column = exp(-pow((x - _Sun.x) / (0.22 + depth * 0.9), 2.0));
                float sparkle = smoothstep(0.55, 0.78, fine.b * 0.55 + mid.b * 0.5) * column * (1.0 - far * 0.4);
                color += _SunColor.rgb * _SunGlitter * (glint * (0.25 + column) + sparkle * 0.55 * saturate(depth * 14.0));

                float foam = smoothstep(0.18, 0.75, big.a * (0.55 + fine.b)) + 0.5 * smoothstep(0.35, 0.95, mid.a * (0.4 + fine.b));
                foam = saturate(foam * _Foam) * saturate(1.0 - distance / 420.0);
                color = lerp(color, float3(0.90, 0.95, 0.97), foam * 0.85);

                // Çizgi film: su dört düz tona ayrılır, köpük ve ışıltı net kenarlı lekeler olur.
                float tone = 0.40 + slope.y * 0.42 + (big.b - 0.5) * 0.9 + (mid.b - 0.5) * 0.7 + far * 0.12;
                float soft = clamp(fwidth(tone), 0.012, 0.12);
                float3 toon = lerp(_ToonDark.rgb, _ToonMid.rgb, Edge(0.27, tone, soft));
                toon = lerp(toon, _ToonLight.rgb, Edge(0.50, tone, soft));
                toon = lerp(toon, _ToonCrest.rgb, Edge(0.76, tone, soft));

                float ripple = mid.b * 0.6 + fine.b * 0.4;
                float curl = (1.0 - Edge(0.022, abs(ripple - 0.56), 0.008)) * Edge(0.54, big.b, 0.05);
                float cap = Edge(0.90, tone + (fine.b - 0.5) * 0.35, soft);
                float close = saturate(1.0 - distance / 260.0);
                toon = lerp(toon, float3(0.95, 0.99, 1.0), saturate(max(curl * 0.85, cap) * _Foam) * close);

                float lane = exp(-pow((x - _Sun.x) / (0.18 + depth * 0.5), 2.0));
                float path = Edge(0.58 + saturate(depth) * 0.10, mid.b * 0.45 + fine.b * 0.55 + lane * 0.08, 0.015) * Edge(0.35, lane, 0.25);
                toon = lerp(toon, lerp(_SunColor.rgb, 1.0, 0.45), saturate(path * _SunGlitter * 0.36) * saturate(depth * 14.0));
                color = lerp(color, toon, _Cartoon);

                // Uzaklar pusa karışır, güneşin altında pus ısınır.
                float haze = 1.0 - exp(-distance / _HazeDistance);
                float warm = exp(-pow((x - _Sun.x) / 0.9, 2.0));
                color = lerp(color, _HazeColor.rgb + _SunColor.rgb * warm * 0.18, haze * haze * 0.9 + haze * 0.1);

                return half4(color, smoothstep(0.0, 0.018, depth)) * input.color;
            }
            ENDHLSL
        }
    }
}
