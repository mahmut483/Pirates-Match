using System;
using UnityEngine;

namespace Match3.Shared
{
    // Tek bir ses olayı: klipleri, seviyesi ve kalabalıkta nasıl davranacağı.
    [Serializable]
    public sealed class SoundCue
    {
        [Tooltip("Aynı olayın çeşitleri; sırayla çalar. Notalı seslerde pesten tize dizilir.")]
        [SerializeField] private AudioClip[] clips = Array.Empty<AudioClip>();

        [SerializeField, Range(0f, 1f)] private float volume = 1f;

        [Tooltip("Her çalışta rastgele pitch sapması; art arda aynı ses duyulmasın.")]
        [SerializeField, Range(0f, 0.2f)] private float pitchJitter = 0.03f;

        [Tooltip("Bu süre içindeki ikinci istek yok sayılır; aynı karede üst üste binmesin.")]
        [SerializeField, Min(0f)] private float minInterval = 0.04f;

        [Tooltip("Bu olaydan aynı anda en fazla bu kadar ses; dolunca en eskisi susar.")]
        [SerializeField, Min(1)] private int maxVoices = 3;

        [Tooltip("Çalarken müziğin kısılma oranı. 0 = kısma.")]
        [SerializeField, Range(0f, 1f)] private float musicDuck;

        [NonSerialized] private int next;
        [NonSerialized] private float lastPlayed = float.NegativeInfinity;

        public float Volume => volume;
        public int MaxVoices => maxVoices;
        public float MusicDuck => musicDuck;
        public float RandomPitch => 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);

        // Sıradaki çeşit; klip yoksa ya da az önce çaldıysa null.
        public AudioClip Take()
        {
            if (!TryStart()) return null;

            next = (next + 1) % clips.Length;

            return clips[next];
        }

        // Basamağın notası. Dizi bitince son iki nota sırayla çalar.
        public AudioClip Take(int step)
        {
            if (!TryStart()) return null;

            int last = clips.Length - 1;

            return clips[step <= last ? step : Mathf.Max(0, last - (step - last) % 2)];
        }

        // Zaman ölçeklenmez: oyun duraklasa da arayüz sesleri çalar.
        private bool TryStart()
        {
            if (clips.Length == 0 || Time.unscaledTime - lastPlayed < minInterval) return false;

            lastPlayed = Time.unscaledTime;

            return true;
        }
    }
}
