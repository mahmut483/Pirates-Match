using UnityEngine;

namespace Match3.Gameplay.Potions
{
    // Fitili yanan bomba. Kıvılcımı fitilin ucunda klipler taşır.
    public sealed class BombModel : SpecialModel
    {
        private static readonly int IgniteState = Animator.StringToHash("Ignite");
        private static readonly int SwellState = Animator.StringToHash("Swell");
        private static readonly int LoadState = Animator.StringToHash("Load");

        [Tooltip("Fitilin kalanı.")]
        [SerializeField, Range(0f, 1f)] private float fuse = 1f;

        protected override float Fuse => fuse;

        // Fitil verilen sürede yanar. swell: bomba şişer, titrer ve patlamadan önce
        // yanıp söner (süper bomba); yoksa yalnızca fitil ve ışıma oynar.
        public void Ignite(float duration, bool swell) =>
            Play(swell ? SwellState : IgniteState, duration, holdLastFrame: true);

        // Roket + bomba: roket önünde dönerken bomba kabarır ve akkor olur.
        public void Load(float duration) => Play(LoadState, duration, holdLastFrame: true);
    }
}
