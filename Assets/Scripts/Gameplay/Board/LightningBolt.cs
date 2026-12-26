using UnityEngine;

namespace Match3.Gameplay.Board
{
    // Işık topundan taşa atılan tek şimşek: topdan taşa uzar, sonra kuyruğu kopup taşa
    // akar. İki uç da hareket edebilir. Kıvrımları shader çizer; bitince kendini kapatır.
    public sealed class LightningBolt : MonoBehaviour
    {
        private static readonly int HeadId = Shader.PropertyToID("_Head");
        private static readonly int TailId = Shader.PropertyToID("_Tail");
        private static readonly int LengthId = Shader.PropertyToID("_Length");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        [SerializeField] private Renderer strip;

        [Tooltip("Şeridin eni (birim); kıvrımlar ve ışıma bunun içinde kalır.")]
        [SerializeField, Min(0.01f)] private float width = 0.7f;

        [Tooltip("Şimşeğin taşa varma süresi.")]
        [SerializeField, Min(0.01f)] private float reachTime = 0.1f;

        [Tooltip("Vardıktan sonra bağlı kalma ve kopup sönme süreleri.")]
        [SerializeField, Min(0f)] private float holdTime = 0.1f;
        [SerializeField, Min(0.01f)] private float releaseTime = 0.12f;

        private MaterialPropertyBlock block;
        private Transform from;
        private Transform to;
        private Vector3 end;
        private float elapsed;
        private float seed;

        public float ReachTime => reachTime;

        public void Strike(Transform from, Transform to)
        {
            this.from = from;
            this.to = to;
            elapsed = 0f;
            seed = Random.value * 100f;

            gameObject.SetActive(true);
            Draw();
        }

        // Taşlar yerlerini Update ve coroutine'lerde alır; şimşek onlardan sonra çizilir.
        private void LateUpdate()
        {
            elapsed += Time.deltaTime;

            if (elapsed >= reachTime + holdTime + releaseTime)
            {
                gameObject.SetActive(false);
                return;
            }

            Draw();
        }

        private void Draw()
        {
            // Havuza dönen taş ya da top yerinden oynar; şimşek son görülen yerde söner.
            Vector3 start = from.gameObject.activeInHierarchy ? from.position : transform.position;
            if (to.gameObject.activeInHierarchy) end = to.position;

            Vector2 path = end - start;
            float length = Mathf.Max(0.01f, path.magnitude);

            transform.SetPositionAndRotation(
                new Vector3(start.x, start.y, -0.1f),
                Quaternion.Euler(0f, 0f, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg));

            // Tahta küçülmüşken (Cannon) şimşek de küçülür; boyu yine hedefe varmalı.
            float localLength = length / transform.lossyScale.x;
            strip.transform.localPosition = new Vector3(localLength * 0.5f, 0f, 0f);
            strip.transform.localScale = new Vector3(localLength, width, 1f);

            block ??= new MaterialPropertyBlock();
            block.SetFloat(HeadId, Mathf.Clamp01(elapsed / reachTime));
            block.SetFloat(TailId, Mathf.Clamp01((elapsed - reachTime - holdTime) / releaseTime));
            block.SetFloat(LengthId, length);
            block.SetFloat(SeedId, seed);
            strip.SetPropertyBlock(block);
        }
    }
}
