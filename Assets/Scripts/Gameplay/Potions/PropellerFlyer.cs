using UnityEngine;

namespace Match3.Gameplay.Potions
{
    // Pervanenin taşıdığı özel taş; boşsa yalnızca hedefindeki taşı kırar.
    public readonly struct PropellerCargo
    {
        public readonly PotionType? Type;
        public readonly bool Vertical;

        private PropellerCargo(PotionType type, bool vertical)
        {
            Type = type;
            Vertical = vertical;
        }

        public static PropellerCargo None => default;

        public static PropellerCargo Of(Potion special) => new(special.PotionType, special.IsVerticalRocket);
    }

    // Havadaki pervane. Yolunu PropellerSquad çizer; burası görüntüsü ve altındaki yüküdür.
    public sealed class PropellerFlyer : MonoBehaviour
    {
        [SerializeField] private PropellerModel model;
        [SerializeField] private BombModel bombCargo;
        [SerializeField] private RocketModel rocketCargo;

        public void TakeOff(Vector3 position, PropellerCargo cargo, float duration)
        {
            transform.position = position;
            gameObject.SetActive(true);

            bombCargo.gameObject.SetActive(cargo.Type == PotionType.Bomb);
            rocketCargo.gameObject.SetActive(cargo.Type == PotionType.Rocket);
            rocketCargo.SetVertical(cargo.Vertical);

            model.TakeOff(duration);
        }

        public void Dive(float duration) => model.Dive(duration);

        public void Land() => gameObject.SetActive(false);
    }
}
