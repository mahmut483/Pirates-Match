using UnityEngine;

namespace Match3.Gameplay.Potions
{
    // Gemi pervanesi. Tahtada durur; havalanırken büyür, eğilir ve kanatları diske bulanır.
    public sealed class PropellerModel : SpecialModel
    {
        private static readonly int TakeOffState = Animator.StringToHash("TakeOff");
        private static readonly int DiveState = Animator.StringToHash("Dive");

        public void TakeOff(float duration) => Play(TakeOffState, duration, holdLastFrame: true);

        public void Dive(float duration) => Play(DiveState, duration, holdLastFrame: true);
    }
}
