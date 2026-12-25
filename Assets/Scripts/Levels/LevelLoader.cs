using UnityEngine;

namespace Match3.Levels
{
    // Sahneler arası "hangi level oynanacak" bilgisini taşır.
    // Menü veya NextLevel butonu bunu set eder, GameManager.Start okur.
    // Statik olduğu için sahne değişiminde kaybolmaz.
    public static class LevelLoader
    {
        public static LevelData selectedLevel;
        public static LevelCatalog catalog;

        // Editörde Play kodu baştan yüklemeden açılıyor (Enter Play Mode Options); önceki
        // oyundan kalan statik değerler bu yüzden elle sıfırlanır.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            selectedLevel = null;
            catalog = null;
        }
    }
}
