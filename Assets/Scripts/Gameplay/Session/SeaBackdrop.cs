using UnityEngine;

namespace Match3.Gameplay.Session
{
    // Güverte, deniz ve gökyüzünü ekrana oturtur: başlık hangi boyda biterse manzara onun
    // altından başlar, geniş ekranlarda (tablet) kenarları kapatacak kadar büyür.
    // Gemi, bulut ve martı hareketleri kliplerdedir (VFX/Animations/Backdrop); su Ocean.mat'ta, geminin sallanışı ShipSway klibinde.
    public class SeaBackdrop : MonoBehaviour
    {
        [SerializeField] private RectTransform header;

        [Tooltip("Başlığın en alt noktası, header'ın pivotundan aşağı (canvas birimi).")]
        [SerializeField] private float headerDepth = 619f;

        [Tooltip("Güvertenin ekranı kapattığı yarım genişlik. Ekran bundan genişse manzara büyür.")]
        [SerializeField] private float coveredHalfWidth = 2.88f;

        [Tooltip("Her biri kanat çırpmaya farklı yerden başlar.")]
        [SerializeField] private Animator[] gulls;

        private Camera view;
        private Transform canvas;
        private float restHeight;
        private float restScale;
        private float lastBottom = float.NaN;
        private float lastAspect;

        private void Awake()
        {
            view = Camera.main;
            restHeight = transform.position.y;
            restScale = transform.localScale.x;
            if (header != null) canvas = header.GetComponentInParent<Canvas>().rootCanvas.transform;
        }

        private void Start()
        {
            foreach (Animator gull in gulls)
            {
                if (gull == null) continue;

                gull.Play(0, 0, Random.value);
                gull.speed = Random.Range(0.92f, 1.08f);
            }
        }

        private void LateUpdate()
        {
            if (view == null || canvas == null) return;

            // Canvas'ın ortası kameranın ortasıdır; kamera sarsılsa da bu ölçü değişmez.
            float bottom = (canvas.InverseTransformPoint(header.position).y - headerDepth) * canvas.lossyScale.y;
            if (Mathf.Abs(bottom - lastBottom) < 0.002f && Mathf.Approximately(view.aspect, lastAspect)) return;

            lastBottom = bottom;
            lastAspect = view.aspect;

            float scale = Mathf.Max(restScale, view.orthographicSize * view.aspect / coveredHalfWidth);
            Vector3 position = transform.position;
            transform.position = new Vector3(position.x, Mathf.Min(restHeight, bottom), position.z);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
