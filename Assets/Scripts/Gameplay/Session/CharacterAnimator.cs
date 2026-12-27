using UnityEngine;

namespace Match3.Gameplay.Session
{
    // HUD'daki korsanı oynatır (Unity 2D Animation). Hareketlerin tamamı .anim dosyalarında:
    // Idle sürekli döner, Win bir kez oynar ve kendiliğinden Idle'a geçer.
    public class CharacterAnimator : MonoBehaviour
    {
        private static readonly int WinState = Animator.StringToHash("Win");
        private static readonly int LoseState = Animator.StringToHash("Lose");

        [SerializeField] private Animator animator;

        [Tooltip("Idle'ın o anki pozundan yeni animasyona geçiş süresi (sn)")]
        [SerializeField, Min(0f)] private float blend = 0.12f;

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
        }

        public void PlayWin()
        {
            Play(WinState);
        }

        public void PlayLose()
        {
            Play(LoseState);
        }

        // Controller'da state yoksa (Lose henüz çizilmedi) Idle bozulmadan sürer.
        private void Play(int state)
        {
            if (animator == null || !animator.HasState(0, state)) return;

            animator.CrossFadeInFixedTime(state, blend, 0, 0f);
        }
    }
}
