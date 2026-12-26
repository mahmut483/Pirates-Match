// Güneş diski ve çevresine yayılan ışık. Eklemeli çizilir, kenarda sıfıra iner.
Shader "Match3/SunGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Doku", 2D) = "white" {}
        _Color ("Güneş rengi", Color) = (1, 0.89, 0.48, 1)
        _HaloColor ("Hale rengi", Color) = (1, 0.58, 0.24, 1)
        _DiscSize ("Disk boyu", Range(0.005, 0.1)) = 0.042
        _Halo ("Hale", Range(0, 1)) = 0.8
        _Rays ("Işın", Range(0, 1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _HaloColor;
            float _DiscSize, _Halo, _Rays;
            CBUFFER_END

            struct Attributes { float3 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.uv = input.uv * 2.0 - 1.0;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float radius = length(input.uv);
                float angle = atan2(input.uv.y, input.uv.x);
                float edge = saturate(1.0 - radius);
                edge *= edge;

                float beams = sin(angle * 7.0 + _Time.y * 0.13) * sin(angle * 11.0 - _Time.y * 0.09) * 0.5 + 0.5;
                float halo = _Halo * (0.75 * exp(-radius * 11.0) + 0.45 * exp(-radius * 3.4));
                halo = saturate(halo * (1.0 + _Rays * (beams - 0.5) * 2.0 * saturate(radius * 6.0))) * edge;

                // Ufka yakın güneş: sınırı belli bir disk, çevresinde göğü ısıtan altın hale.
                float disc = 1.0 - smoothstep(_DiscSize * 0.86, _DiscSize * 1.10, radius);
                float alpha = saturate(max(halo, disc)) * input.color.a;
                // Sabah güneşi: diskin altı ufkun turuncusuna döner, üstü altın kalır.
                float height = saturate(input.uv.y / _DiscSize * 0.5 + 0.5);
                float3 body = lerp(lerp(_HaloColor.rgb, _Color.rgb, 0.35), _Color.rgb, smoothstep(0.0, 0.8, height));
                float3 color = lerp(_HaloColor.rgb, body, saturate(disc + 0.6 * exp(-radius / _DiscSize * 0.55)));

                return half4(color * input.color.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
