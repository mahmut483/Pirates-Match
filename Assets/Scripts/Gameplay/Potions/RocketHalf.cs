using UnityEngine;

namespace Match3.Gameplay.Potions
{
    // Ateşlenen roketin uçan yarısı. Parçayı RocketPair taşır; burası burgu gibi
    // dönmesini ve çıkış noktasına kadar uzanan alevini sürer. Burnu yerel +X'e bakar.
    public sealed class RocketHalf : MonoBehaviour
    {
        private static readonly int TravelId = Shader.PropertyToID("_Travel");
        private static readonly int ReachId = Shader.PropertyToID("_Reach");
        private static readonly int HalfId = Shader.PropertyToID("_Half");

        [SerializeField] private Transform mesh;
        [SerializeField] private float spinSpeed = 1100f;

        [Header("Alev")]
        [SerializeField] private Renderer flame;

        [Tooltip("Alevin uzayabileceği en büyük boy (birim). Bir hücre 0.575.")]
        [SerializeField, Min(0.1f)] private float flameReach = 2.9f;

        [SerializeField, Min(0.01f)] private float flameWidth = 0.40f;

        [Tooltip("Alevin başladığı yer (birim); eksi değer roketin arkasıdır.")]
        [SerializeField] private float flameInset = 0.03f;

        [Header("Sıcak hava")]
        [Tooltip("Alevin çevresinde arkadaki görüntüyü dalgalandıran yüzey. Boşsa kapalıdır.")]
        [SerializeField] private Renderer haze;

        [SerializeField, Min(0.01f)] private float hazeWidth = 1f;

        // İki yarının alevi çıkış noktasında bu kadar üst üste biner; yoksa ortada dikiş görünür.
        private const float FlameOverlap = 0.08f;

        private MaterialPropertyBlock block;
        private Quaternion meshHome;
        private float spin;
        private bool showsHaze = true;

        public float FlameReach => flameReach;

        public void ShowHaze(bool show) => showsHaze = show;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            meshHome = mesh.localRotation;
        }

        private void OnEnable()
        {
            spin = 0f;
            Pose();
        }

        private void LateUpdate()
        {
            spin += spinSpeed * Time.deltaTime;
            Pose();
        }

        private void Pose()
        {
            mesh.localRotation = Quaternion.Euler(spin, 0f, 0f) * meshHome;

            // Parça çiftin merkezinden çıkar; gittiği yol merkeze olan uzaklığıdır.
            float travel = Vector2.Distance(transform.position, transform.parent.position) + FlameOverlap;
            float length = Mathf.Min(travel, flameReach) + flameInset;
            float unit = Mathf.Max(1e-4f, transform.lossyScale.x);

            PlaceTrail(flame, length, flameWidth, unit);
            if (haze != null) PlaceTrail(haze, showsHaze ? length : 0f, hazeWidth, unit);

            block.SetFloat(TravelId, travel);
            block.SetFloat(ReachId, flameReach);
            block.SetFloat(HalfId, flameWidth * 0.5f);
            flame.SetPropertyBlock(block);
            if (haze != null) haze.SetPropertyBlock(block);
        }

        private void PlaceTrail(Renderer trail, float length, float width, float unit)
        {
            trail.enabled = length > 0.01f;
            trail.transform.localScale = new Vector3(-length / unit, width / unit, 1f);
            trail.transform.localPosition = new Vector3((flameInset - length * 0.5f) / unit, 0f, 0f);
        }
    }
}
