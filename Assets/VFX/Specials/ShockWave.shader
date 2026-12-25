// Patlamanın hava dalgası: dışa koşan bir halka arkasındaki görüntüyü mercek gibi büker,
// içeride kalan sıcak hava bir süre titreyip söner. Tek parçacıktır (UV, AgePercent, StableRandom.x).
Shader "Match3/ShockWave"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Gurultu", 2D) = "gray" {}
        _Life ("Omur (sn)", Float) = 1
        _Bend ("Halkanin bukmesi (birim)", Range(0, 0.4)) = 0.13
        _Width ("Halka kalinligi", Range(0.02, 0.3)) = 0.10
        _Heat ("Sicak hava titremesi (birim)", Range(0, 0.15)) = 0.045
        _Light ("Halkanin isigi", Range(0, 0.5)) = 0.14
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
                float _Life, _Bend, _Width, _Heat, _Light;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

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
                float2 p = input.uv.xy * 2 - 1;
                float time = input.uv.z * _Life;
                float seed = input.uv.w;
                float radius = length(p);
                float2 outward = p / max(radius, 1e-3);
                float2 heat = Shimmer(input.positionWS.xy, seed);

                // Dalga hızla fırlar, uzaklaştıkça yavaşlar, genişler ve zayıflar.
                float front = 0.84 * (1 - exp(-time * 5.2));
                float width = _Width * lerp(0.7, 1.5, saturate(time / 0.5));
                float power = smoothstep(0.0, 0.06, time) * (1 - smoothstep(0.18, 0.62, time));
                float ringAt = (radius + heat.x * 0.012 - front) / width;
                float ring = exp(-ringAt * ringAt * 2.2);

                // Mercek: tepenin önü dışa, arkası içe kayar.
                float bend = ringAt * ring * 2.0;
                float2 shift = outward * (bend * _Bend * power);

                // Dalganın geçtiği yerde sıcak hava titrer; ortadan kenara azalır.
                float wake = smoothstep(front + width * 0.5, front - width * 1.5, radius) * smoothstep(0.80, 0.25, radius);
                float hot = wake * smoothstep(0.10, 0.25, time) * (1 - smoothstep(0.45, 1.0, time));
                shift += heat * (_Heat * (hot + ring * power * 0.5));

                half3 scene = SceneShifted(input.positionWS, -shift);

                // Bükülen havanın ışığı: öndeki yüz hafif parlar, arkası hafif koyulaşır.
                scene *= 1 + bend * power * _Light + ring * power * _Light * 0.5;

                return half4(scene, saturate(max(ring * power * 6, hot * 6)) * smoothstep(1.0, 0.93, radius));
            }
            ENDHLSL
        }
    }
}
