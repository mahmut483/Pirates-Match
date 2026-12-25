using UnityEngine;

namespace Match3.Gameplay.Board
{
    // Patlamada tahtanın kısa ve yumuşak bir sallanıp durması. Kamera kayar; başlık ve
    // alt çubuk kameraya bağlı canvas'ta olduğu için yerinde kalır.
    [DisallowMultipleComponent]
    public sealed class CameraKick : MonoBehaviour
    {
        private const float Amplitude = 0.05f;
        private const float Frequency = 7.4f;   // saniyedeki salınım
        private const float Damping = 8f;
        private const float Duration = 0.5f;

        private Vector3 offset;
        private float strength;
        private float elapsed = Duration;

        // Süren sallantı daha güçlüyse yarıda kesilmez.
        public void Play(float newStrength)
        {
            if (strength * Mathf.Exp(-Damping * elapsed) > newStrength) return;

            strength = newStrength;
            elapsed = 0f;
        }

        private void LateUpdate()
        {
            if (elapsed >= Duration && offset == Vector3.zero) return;

            transform.localPosition -= offset;
            offset = Vector3.zero;

            if (elapsed < Duration)
            {
                elapsed += Time.deltaTime;

                float swing = strength * Amplitude * Mathf.Exp(-Damping * elapsed);
                float phase = elapsed * Frequency * 2f * Mathf.PI;

                offset = new Vector3(Mathf.Sin(phase) * swing, Mathf.Sin(phase * 0.8f + 0.9f) * swing * 0.6f, 0f);
            }

            transform.localPosition += offset;
        }

        private void OnDisable()
        {
            transform.localPosition -= offset;
            offset = Vector3.zero;
            elapsed = Duration;
        }
    }
}
