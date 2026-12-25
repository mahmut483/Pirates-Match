using UnityEngine;

namespace Match3.Gameplay.Potions
{
    // Ateşlenen roketin zıt yönlere uçan iki yarısı. Taştan bağımsızdır: roket ateşlenince
    // taş hemen havuza döner, çift kendi başına uçar ve alevinin ucu da çıkınca kapanır.
    // Hangi hücrenin temizleneceğine Travelled'a bakarak SpecialChain karar verir.
    public sealed class RocketPair : MonoBehaviour
    {
        [SerializeField] private RocketHalf right;
        [SerializeField] private RocketHalf left;

        private Vector3 rightHome;
        private Vector3 leftHome;
        private float speed;
        private float range;

        // Merkezden beri alınan yol (birim).
        public float Travelled { get; private set; }

        private void Awake()
        {
            rightHome = right.transform.localPosition;
            leftHome = left.transform.localPosition;
        }

        // distance: yarıların tahtayı geçmesi için gereken yol; alevin boyu üstüne eklenir.
        public void Launch(Vector3 center, bool vertical, float speed, float distance, bool withHaze)
        {
            this.speed = speed;
            range = distance + right.FlameReach;
            Travelled = 0f;

            transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, vertical ? 90f : 0f));
            right.ShowHaze(withHaze);
            left.ShowHaze(withHaze);
            Place();

            gameObject.SetActive(true);
        }

        private void Update()
        {
            Travelled += speed * Time.deltaTime;
            Place();

            if (Travelled >= range) gameObject.SetActive(false);
        }

        private void Place()
        {
            Vector3 offset = Vector3.right * (Travelled / transform.lossyScale.x);

            right.transform.localPosition = rightHome + offset;
            left.transform.localPosition = leftHome - offset;
        }
    }
}
