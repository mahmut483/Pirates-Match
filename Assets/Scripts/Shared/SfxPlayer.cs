using UnityEngine;
using UnityEngine.Audio;

namespace Match3.Shared
{
    // Sahnedeki bütün kısa sesler buradan çalar. Pitch AudioSource'un özelliği olduğu için
    // PlayOneShot kullanılmaz: her sesin kendi kaynağı vardır, sayıları sabittir.
    public sealed class SfxPlayer : MonoBehaviour
    {
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range(4, 24)] private int voiceCount = 16;

        [Tooltip("Bütün butonların dokunma sesi.")]
        [SerializeField] private SoundCue click;

        [Header("Müzik kısma")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField, Min(0.01f)] private float duckAttack = 0.04f;
        [SerializeField, Min(0f)] private float duckHold = 0.2f;
        [SerializeField, Min(0.01f)] private float duckRelease = 0.5f;

        public static SfxPlayer Instance { get; private set; }

        private struct Voice
        {
            public AudioSource source;
            public SoundCue cue;
            public float startedAt;
        }

        private Voice[] voices;
        private float musicVolume;
        private float duck;
        private float duckTarget;
        private float duckUntil;

        // Editörde Play kodu baştan yüklemeden açılıyor; statikler elle sıfırlanır.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            Instance = this;
            voices = new Voice[voiceCount];

            for (int i = 0; i < voiceCount; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = output;
                voices[i].source = source;
            }

            if (musicSource != null) musicVolume = musicSource.volume;
        }

        public void PlayClick() => Play(click);

        public void Play(SoundCue cue) => Play(cue, cue.Take(), cue.RandomPitch);

        // Zincirde yükselen sesler: step arttıkça bir sonraki nota.
        public void PlayStep(SoundCue cue, int step) => Play(cue, cue.Take(step), cue.RandomPitch);

        // Klip tam duration kadar sürer; hazırlık sesleri patlama anında bitsin diye.
        public void PlayOver(SoundCue cue, float duration)
        {
            AudioClip clip = cue.Take();

            if (clip != null) Play(cue, clip, clip.length / Mathf.Max(0.05f, duration));
        }

        private void Play(SoundCue cue, AudioClip clip, float pitch)
        {
            if (clip == null) return;

            ref Voice voice = ref voices[PickVoice(cue, out int playing)];

            voice.cue = cue;
            voice.startedAt = Time.unscaledTime;
            voice.source.clip = clip;
            voice.source.pitch = pitch;

            // Aynı ses kalabalıklaştıkça her yenisi biraz daha kısık gelir.
            voice.source.volume = cue.Volume / Mathf.Sqrt(1 + playing);
            voice.source.Play();

            if (cue.MusicDuck <= 0f) return;

            duckTarget = Time.unscaledTime < duckUntil ? Mathf.Max(duckTarget, cue.MusicDuck) : cue.MusicDuck;

            // Müzik ses sönerken geri yükselir, daha önce değil.
            float hold = Mathf.Max(duckHold, clip.length / pitch - duckRelease);
            duckUntil = Mathf.Max(duckUntil, Time.unscaledTime + hold);
        }

        // Olay kendi sınırındaysa onun en eskisi; değilse boş ses, o da yoksa en eski ses.
        private int PickVoice(SoundCue cue, out int playing)
        {
            int free = -1, oldest = 0, oldestOfCue = -1;
            playing = 0;

            for (int i = 0; i < voices.Length; i++)
            {
                if (!voices[i].source.isPlaying)
                {
                    free = i;
                    continue;
                }

                if (voices[i].startedAt < voices[oldest].startedAt) oldest = i;

                if (voices[i].cue != cue) continue;

                playing++;

                if (oldestOfCue < 0 || voices[i].startedAt < voices[oldestOfCue].startedAt) oldestOfCue = i;
            }

            if (playing >= cue.MaxVoices)
            {
                playing--;
                return oldestOfCue;
            }

            return free >= 0 ? free : oldest;
        }

        // Mikserdeki MusicVolume ayarlardaki düğmeye aittir; kısma kaynağın sesinde yapılır.
        private void Update()
        {
            if (musicSource == null) return;

            float target = Time.unscaledTime < duckUntil ? duckTarget : 0f;

            if (duck == target) return;

            float duration = target > duck ? duckAttack : duckRelease;
            duck = Mathf.MoveTowards(duck, target, Time.unscaledDeltaTime / duration);
            musicSource.volume = musicVolume * (1f - duck);
        }
    }
}
