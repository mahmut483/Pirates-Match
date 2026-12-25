// Tahta zemini, altın çerçeve ve gölge. Uzunluklar hücre cinsindendir (1 = bir hücre).
Shader "Match3/BoardFrame"
{
    Properties
    {
        [Header(Kareler)]
        _TileA ("Kare A", Color) = (0.596, 0.667, 0.867, 1)
        _TileB ("Kare B", Color) = (0.596, 0.667, 0.867, 1)
        _Gap ("Kare arasi", Color) = (0.659, 0.722, 0.890, 1)
        _GapWidth ("Aralik", Range(0, 0.1)) = 0.028
        _TileRadius ("Kare yuvarlakligi", Range(0, 0.4)) = 0.12
        _InnerShadow ("Ic golge", Color) = (0.12, 0.14, 0.36, 0.38)

        [Header(Cerceve)]
        _FrameWidth ("Kalinlik", Range(0.02, 0.4)) = 0.13
        _OutlineWidth ("Kontur", Range(0, 0.08)) = 0.02
        _GoldLight ("Altin acik", Color) = (1, 0.86, 0.32, 1)
        _GoldMid ("Altin", Color) = (1, 0.70, 0.11, 1)
        _GoldDark ("Altin koyu", Color) = (0.88, 0.47, 0.02, 1)
        _Shine ("Parlama", Color) = (1, 0.96, 0.70, 1)
        _Outline ("Kontur rengi", Color) = (0.35, 0.14, 0.02, 1)

        [Header(Golge)]
        _Shadow ("Golge", Color) = (0.02, 0.01, 0.06, 0.55)
        _ShadowSize ("Yumusaklik", Range(0.01, 0.7)) = 0.32
        _ShadowDrop ("Asagi kayma", Range(0, 0.4)) = 0.12
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_DistanceTex);
            SAMPLER(sampler_DistanceTex);
            float4 _Grid;

            CBUFFER_START(UnityPerMaterial)
                half4 _TileA, _TileB, _Gap, _InnerShadow, _GoldLight, _GoldMid, _GoldDark, _Shine, _Outline, _Shadow;
                float _GapWidth, _TileRadius, _FrameWidth, _OutlineWidth, _ShadowSize, _ShadowDrop;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 cell : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.cell = input.uv * _Grid.xy;
                return output;
            }

            float Distance(float2 cell)
            {
                return SAMPLE_TEXTURE2D_LOD(_DistanceTex, sampler_DistanceTex, cell * _Grid.zw, 0).r;
            }

            // edge'in altında 1, üstünde 0; geçiş bir ekran pikseli.
            float Below(float value, float edge, float pixel)
            {
                return saturate((edge - value) / pixel + 0.5);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 cell = input.cell;
                float pixel = max(fwidth(cell.x), 1e-4);
                float d = Distance(cell);

                // Kareler
                float2 local = frac(cell) - 0.5;
                float2 corner = abs(local) - (0.5 - _GapWidth - _TileRadius);
                float tileDistance = length(max(corner, 0)) + min(max(corner.x, corner.y), 0) - _TileRadius;
                float checker = fmod(floor(cell.x) + floor(cell.y), 2);
                half3 color = lerp(_Gap.rgb, lerp(_TileA.rgb, _TileB.rgb, checker), Below(tileDistance, 0, pixel));

                // Çerçevenin zemine düşen gölgesi; üstte daha belirgin.
                float inner = Distance(cell + float2(0, 0.07));
                color = lerp(color, _InnerShadow.rgb, _InnerShadow.a * smoothstep(-0.16, 0.04, inner));

                // Çerçeve: ışık yukarıdan gelir, yüzeyin yönüne göre açılır ve koyulur.
                const float step = 0.05;
                float2 slope = float2(Distance(cell + float2(step, 0)) - Distance(cell - float2(step, 0)),
                                      Distance(cell + float2(0, step)) - Distance(cell - float2(0, step)));
                float facing = slope.y / max(length(slope), 1e-4);
                float across = saturate(d / _FrameWidth);
                float light = facing * (across * 2 - 1);

                half3 gold = lerp(_GoldMid.rgb, _GoldLight.rgb, saturate(light + 0.25));
                gold = lerp(gold, _GoldDark.rgb, saturate(-light) * 0.85);
                float ridge = 1 - saturate(abs(across - 0.42) / 0.16);
                gold = lerp(gold, _Shine.rgb, ridge * ridge * (0.55 + 0.35 * facing));

                float onFrame = 1 - Below(d, 0, pixel);
                float innerLine = Below(d, _OutlineWidth, pixel);
                float outerLine = 1 - Below(d, _FrameWidth - _OutlineWidth, pixel);
                half3 frame = lerp(gold, _Outline.rgb, max(innerLine, outerLine));
                color = lerp(color, frame, onFrame);

                float solid = Below(d, _FrameWidth, pixel);

                // Tahtanın arkasındaki yumuşak gölge
                float drop = Distance(cell + float2(0, _ShadowDrop)) - _FrameWidth;
                float shadow = 1 - smoothstep(-_ShadowSize * 0.35, _ShadowSize, drop);
                float shadowAlpha = _Shadow.a * shadow * shadow * (1 - solid);

                return half4(color * solid + _Shadow.rgb * shadowAlpha, solid + shadowAlpha);
            }
            ENDHLSL
        }
    }
}
