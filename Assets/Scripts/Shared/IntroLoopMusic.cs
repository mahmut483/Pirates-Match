using UnityEngine;

namespace Match3.Shared
{
    // Girişi bir kez çalar, bittiği anda aynı nesnedeki AudioSource'un klibi dönmeye başlar.
    // Geçiş ses saatine göre planlanır; kare hızı düşse de arada boşluk kalmaz.
    [RequireComponent(typeof(AudioSource))]
    public sealed class IntroLoopMusic : MonoBehaviour
    {
        // Kliplerin yüklenmesi için tanınan pay.
        private const double StartDelay = 0.2;

        [SerializeField] private AudioClip intro;

        private AudioSource loop;
        private AudioSource introSource;

        private void Start()
        {
            loop = GetComponent<AudioSource>();
            loop.loop = true;

            introSource = gameObject.AddComponent<AudioSource>();
            introSource.playOnAwake = false;
            introSource.clip = intro;
            introSource.outputAudioMixerGroup = loop.outputAudioMixerGroup;
            introSource.priority = loop.priority;
            introSource.volume = loop.volume;

            double startAt = AudioSettings.dspTime + StartDelay;
            introSource.PlayScheduled(startAt);
            loop.PlayScheduled(startAt + (double)intro.samples / intro.frequency);
        }

        // Ses kısma yalnızca döngünün kaynağına uygulanır; giriş de onu izler.
        private void LateUpdate()
        {
            introSource.volume = loop.volume;

            if (introSource.isPlaying) return;

            Destroy(introSource);
            enabled = false;
        }
    }
}
