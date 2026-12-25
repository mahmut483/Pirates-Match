using UnityEngine;

namespace Match3.Gameplay.Potions
{
    // Işık topu. Şimşek attığı sürece döner ve parlar; ne kadar süreceğini vuruş belirler,
    // bu yüzden Charge klibi Animator'de dönen bir klibe bağlanır.
    public sealed class LightBallModel : SpecialModel
    {
        private static readonly int ChargeState = Animator.StringToHash("Charge");

        public void Charge() => Play(ChargeState, duration: 0f, holdLastFrame: true);
    }
}
