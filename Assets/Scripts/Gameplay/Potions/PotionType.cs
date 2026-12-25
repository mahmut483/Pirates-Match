namespace Match3.Gameplay.Potions
{
    // Sayısal değerleri prefab ve level asset'lerinde kayıtlıdır; yeni tür sona eklenir.
    public enum PotionType
    {
        Red,
        Blue,
        Yellow,
        Green,
        Bomb,
        Rocket,
        Propeller,
        LightBall
    }

    public static class PotionTypes
    {
        // Özel taşlar renk eşleşmesine katılmaz; dokunarak, takasla ya da patlamayla çalışır.
        public static bool IsSpecial(this PotionType type) => type >= PotionType.Bomb;
    }
}
