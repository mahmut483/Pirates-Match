// Bomba ve roketin 3D modelleri: ışık, sahnede lamba olmadan matcap'ten gelir.
// Sprite'larla aynı sıralama katmanlarında çizilir ve kenarları kendisi yumuşatır (MSAA gerekmez).
Shader "Match3/ToyMesh"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Renkler (alfa = metal)", 2D) = "white" {}
        [NoScaleOffset] _Matcap ("Matcap (ton, parlama, kenar, metal)", 2D) = "gray" {}
        _RimColor ("Kenar isigi", Color) = (0.55, 0.62, 1, 1)
        _RimPower ("Kenar isigi gucu", Range(0, 1)) = 0.35
        _Highlight ("Parlama gucu", Range(0, 1)) = 0.9

        [Header(Animasyon)]
        _Flash ("Isima", Range(0, 5)) = 0
        _Fuse ("Kalan fitil", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "PreviewType" = "Sphere" }
        Cull Back

        // Başlık ve alt çubuktaki maskelerin arkasında kalır. Mesh'lerde Mask Interaction
        // alanı bu çizicide işlemiyor, aynı sınama elle yapılır.
        Stencil
        {
            Ref 1
            Comp Greater
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_Matcap); SAMPLER(sampler_Matcap);

        CBUFFER_START(UnityPerMaterial)
            half4 _RimColor;
            half _RimPower, _Highlight, _Flash, _Fuse;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float2 fuse : TEXCOORD1;
            half4 occlusion : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 normalVS : TEXCOORD1;
            half2 data : TEXCOORD2;     // x: köşe gölgesi, y: fitil boyunca konum
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);

            // Derinlik uzağa sıkıştırılır: model kendi içinde doğru örtüşür ama önündeki
            // katmanlarda çizilen sprite ve efektleri kesmez.
            #if UNITY_REVERSED_Z
                output.positionCS.z *= 0.1;
            #else
                output.positionCS.z = lerp(output.positionCS.w, output.positionCS.z, 0.1);
            #endif

            output.normalVS = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(input.normalOS));
            output.uv = input.uv;
            output.data = half2(input.occlusion.r, input.fuse.x);
            return output;
        }

        // Siluette 0, bir piksel içeride 1.
        half Coverage(float3 normal)
        {
            float facing = normal.z * abs(normal.z);
            return saturate(facing / max(fwidth(facing), 1e-4) + 0.25);
        }

        half3 Shade(Varyings input, float3 normal)
        {
            half4 surface = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
            half4 matcap = SAMPLE_TEXTURE2D(_Matcap, sampler_Matcap, normal.xy * 0.48 + 0.5);

            half occlusion = lerp(0.35, 1, input.data.x);
            half tone = matcap.r * occlusion;

            // Plastik: gölgede rengi koyulaşır ve doyar, ışıkta açılır.
            half3 base = surface.rgb;
            half3 plastic = lerp(base * base * 0.55 + base * 0.10, base, saturate(tone * 2));
            plastic = lerp(plastic, base * 1.25 + 0.05, saturate(tone * 2 - 1));
            plastic += _RimColor.rgb * (matcap.b * _RimPower * occlusion * (1 - surface.r));

            // Altın: koyu kehribardan açık sarıya
            half shine = matcap.a * occlusion;
            half3 metal = lerp(half3(0.18, 0.035, 0.0), base, saturate(shine * 2.1));
            metal = lerp(metal, half3(1.0, 0.86, 0.28), saturate(shine * 2.1 - 1.05));

            half3 color = lerp(plastic, metal, surface.a);
            color = lerp(color, half3(1, 1, 1), matcap.g * _Highlight * occlusion);

            // Isıma ışık gibi eklenir ve ortadan başlar: altın parlak sarıya, lacivert kreme
            // döner, desenler kaybolmaz. 1'in üstünde gövde bütünüyle akkor olur.
            half heat = _Flash * smoothstep(-0.10, 0.85, normal.z + saturate(_Flash - 1));
            return color + half3(0.80, 0.70, 0.07 + 0.45 * saturate(color.b * 2)) * heat;
        }

        // Yanmış fitil çizilmez; ucu kor gibi kızarır.
        void BurnFuse(half position, inout half3 color)
        {
            clip(_Fuse + 0.001 - position);
            half ember = saturate(1 - (_Fuse - position) / 0.12) * step(0.02, position) * step(_Fuse, 0.999);
            color = lerp(color, half3(1.0, 0.45, 0.08), ember);
        }
        ENDHLSL

        // Gövde: yalnızca tam kaplanan pikseller, derinlik yazar.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalVS);
                clip(Coverage(normal) - 0.999);
                half3 color = Shade(input, normal);
                BurnFuse(input.data.y, color);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // Kenar: gövdenin ve arkadaki tahtanın üstüne yumuşak karışır.
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalVS);
                half coverage = Coverage(normal);
                clip(0.999 - coverage);
                half3 color = Shade(input, normal);
                BurnFuse(input.data.y, color);
                return half4(color, coverage);
            }
            ENDHLSL
        }
    }
}
