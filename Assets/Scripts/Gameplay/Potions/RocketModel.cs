using UnityEngine;

namespace Match3.Gameplay.Potions
{
    // Yatay ya da dikey duran roket. İki roket birleşince ikizini de kendisi çizer.
    public sealed class RocketModel : SpecialModel
    {
        private static readonly int MergeState = Animator.StringToHash("Merge");
        private static readonly int LoadState = Animator.StringToHash("Load");

        [Tooltip("Gölgelerin kökü. Yerini klipler, yönünü roket verir.")]
        [SerializeField] private Transform shadow;

        // Klipler yatay rokete göre hazırlanır; dikey roket aynı klipleri yan oynar.
        // Gölge de roketle döner ama hep aşağı düşsün diye gövdenin dışında durur.
        public void SetVertical(bool vertical)
        {
            Quaternion turn = vertical ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;

            Pivot.localRotation = turn;
            shadow.localRotation = turn;
        }

        // İki roket birbirinin çevresinde bir tur atıp tek noktada buluşur.
        public void Merge(float duration)
        {
            SetVertical(false);
            Play(MergeState, duration, holdLastFrame: true);
        }

        // Roket + bomba: bombanın önünde pervane gibi döner, sonra ikisi birden ateşlenir.
        public void Load(float duration)
        {
            SetVertical(false);
            Play(LoadState, duration, holdLastFrame: true);
        }
    }
}
