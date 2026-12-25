// Güneş diski ve çevresine yayılan ışık. Eklemeli çizilir, kenarda sıfıra iner.
Shader "Match3/SunGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Doku", 2D) = "white" {}
        _Color ("Renk", Color) = (1, 0.90, 0.70, 1)
        _Disc ("Güneş diski", Range(0, 4)) = 2
        _DiscSize ("Disk boyu", Range(0.005, 0.1)) = 0.026
        _Halo ("Hale", Range(0, 2)) = 0.8
        _Rays ("Işın", Range(0, 1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off Blend One One

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Disc, _DiscSize, _Halo, _Rays;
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
                float light = _Disc * exp(-pow(radius / _DiscSize, 2.0));
                light += _Halo * (0.9 * exp(-radius * 16.0) + 0.42 * exp(-radius * 4.2)) * (1.0 + _Rays * (beams - 0.5) * 2.0 * saturate(radius * 6.0));

                return half4(_Color.rgb * light * edge * input.color.rgb * input.color.a, 0.0);
            }
            ENDHLSL
        }
    }
}
