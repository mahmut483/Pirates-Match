using UnityEngine;

namespace Match3.Gameplay.Potions
{
    // Özel taşın (bomba, roket, pervane, ışık topu) 3D modeli. Hareketin tamamı Animator'deki kliplerdedir
    // (Assets/VFX/Animations/Specials); burası yalnızca hangi klibin ne zaman
    // oynayacağını yönetir. Taşın kökü düşüş ve iniş için serbest kalır.
    //
    // Beklerken Animator kapalıdır: hem kıpırdamaz hem de tahtaya yük olmaz.
    //
    // ExecuteAlways: Animation penceresinde önizlerken parlama ve fitil de görünsün.
    [ExecuteAlways]
    public abstract class SpecialModel : MonoBehaviour
    {
        // Oynayan model komşularının ve uçan parçaların önünde çizilir.
        private const int FrontOrder = 100;
        private const float FrontDepth = -2f;

        private static readonly int RestState = Animator.StringToHash("Rest");
        private static readonly int AppearState = Animator.StringToHash("Appear");

        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int FuseId = Shader.PropertyToID("_Fuse");

        [Header("Parçalar")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform pivot;
        [SerializeField] private Renderer[] meshes;

        [Header("Kliplerin sürdüğü değerler")]
        [Tooltip("Gövdenin ısınması; 1 üstü akkor.")]
        [SerializeField, Range(0f, 5f)] private float flash;

        private MaterialPropertyBlock block;
        private float appliedFlash;
        private float appliedFuse = 1f;
        private bool isPlaying;
        private bool holdsLastFrame;

        protected Transform Pivot => pivot;

        // Fitilin kalanı (1 = tam). Fitili olmayan modelde hep tamdır.
        protected virtual float Fuse => 1f;

        protected virtual void OnEnable()
        {
            if (Application.IsPlaying(gameObject)) Rest();
        }

        // Eşleşmenin ortasından doğar; klip bitince bekleme duruşuna döner.
        public void Appear() => Play(AppearState, duration: 0f, holdLastFrame: false);

        // duration: klip bu süreye sığdırılır; sıfırsa kendi hızında oynar.
        // holdLastFrame: klip bitince son karesinde kalır (ardından model zaten patlar).
        protected void Play(int state, float duration, bool holdLastFrame)
        {
            // Klipler yalnızca oynattıkları özelliklere dokunur; yarıda kesilen bir
            // önceki klibin izi kalmasın diye her klip bekleme duruşundan başlar.
            Pose(RestState);
            Pose(state);

            AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);
            bool canFit = duration > 0f && clips.Length > 0;
            animator.speed = canFit ? clips[0].clip.length / duration : 1f;

            holdsLastFrame = holdLastFrame;
            SetPlaying(true);
            ApplyLook();
        }

        private void Rest()
        {
            Pose(RestState);
            animator.enabled = false;

            SetPlaying(false);
            ApplyLook();
        }

        private void Pose(int state)
        {
            animator.enabled = true;
            animator.speed = 1f;
            animator.Play(state, 0, 0f);
            animator.Update(0f);
        }

        private void LateUpdate()
        {
            if (Application.IsPlaying(gameObject))
            {
                if (!isPlaying) return;

                bool isOver = animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f;

                if (isOver && !holdsLastFrame)
                {
                    Rest();
                    return;
                }
            }

            ApplyLook();
        }

        private void SetPlaying(bool playing)
        {
            isPlaying = playing;

            Vector3 position = pivot.localPosition;
            position.z = playing ? FrontDepth : 0f;
            pivot.localPosition = position;

            foreach (Renderer mesh in meshes) mesh.sortingOrder = playing ? FrontOrder : 0;
        }

        // Klibin yazdığı parlama ve fitili materyale taşır.
        private void ApplyLook()
        {
            if (flash == appliedFlash && Fuse == appliedFuse) return;

            appliedFlash = flash;
            appliedFuse = Fuse;

            block ??= new MaterialPropertyBlock();
            block.SetFloat(FlashId, appliedFlash);
            block.SetFloat(FuseId, appliedFuse);

            // Normal görünümde blok kaldırılır; yan yana duran modeller birlikte çizilebilsin.
            bool isPlain = appliedFlash <= 0f && appliedFuse >= 1f;
            foreach (Renderer mesh in meshes) mesh.SetPropertyBlock(isPlain ? null : block);
        }
    }
}
