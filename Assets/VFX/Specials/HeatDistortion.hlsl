// Sıcak hava: arkadaki görüntü (tahta ve taşlar) kaydırılarak yeniden çizilir.
// Görüntü, Renderer2D'nin Gems katmanına kadar olan ekran kopyasıdır (Camera Sorting Layer Texture);
// bu yüzden kullanan nesne Gems'in hemen üstündeki katmanda durmalıdır.
#ifndef MATCH3_HEAT_DISTORTION
#define MATCH3_HEAT_DISTORTION

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D_X(_CameraSortingLayerTexture); SAMPLER(sampler_CameraSortingLayerTexture);
TEXTURE2D(_Noise); SAMPLER(sampler_Noise);

// shift: dünya birimi cinsinden kayma
half3 SceneShifted(float3 positionWS, float2 shift)
{
    float4 clip = TransformWorldToHClip(positionWS + float3(shift, 0));
    float4 screen = ComputeScreenPos(clip);
    return SAMPLE_TEXTURE2D_X_LOD(_CameraSortingLayerTexture, sampler_CameraSortingLayerTexture, screen.xy / screen.w, 0).rgb;
}

// Yükselen sıcak havanın titremesi (-1..1): iki katman farklı hızda yukarı akar.
float2 Shimmer(float2 position, float seed)
{
    float2 rise = float2(0, -_Time.y);
    float2 slow = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, position * float2(0.62, 0.40) + rise * 0.55 + seed, 0).aa;
    float2 fast = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, position * float2(1.15, 0.75) + rise * 1.10 - seed, 0).aa;
    slow.y = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, position * float2(0.62, 0.40) + rise * 0.55 + seed + 0.43, 0).a;
    return ((slow * 0.6 + fast * 0.4) - 0.5) * 2;
}
#endif
