using UnityEngine;

namespace Match3.Shared
{
    // Android ve iOS'ta Unity'nin varsayılanı 30 karedir ve oyun takılıyormuş gibi görünür.
    public static class FrameRate
    {
        private const int Target = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply() => Application.targetFrameRate = Target;
    }
}
