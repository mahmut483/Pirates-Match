using System.Collections;
using System.Collections.Generic;
using CartoonFX;
using UnityEngine;
using Match3.Gameplay.Potions;

namespace Match3.Gameplay.Board
{
    // Tahtaya ait görsel ve ses efektleri: particle prefab'ları, ses kaynakları,
    // efektlerin BoardPresentation altında doğması.
    public sealed class BoardEffects : MonoBehaviour
    {
        private const string BombClipResourcePath = "SFX/superBombSound";
        private const string DoubleRocketClipResourcePath = "SFX/duableRocket";

        [SerializeField] private ParticleSystem destroyParticlesRed;
        [SerializeField] private ParticleSystem destroyParticlesBlue;
        [SerializeField] private ParticleSystem destroyParticlesGreen;
        [SerializeField] private ParticleSystem destroyParticlesYellow;
        [SerializeField] private ParticleSystem explodingPaticles;

        [Tooltip("Patlamada kırılan taşın merkezden dışa savrulan parçaları. Renk, sayfadaki satırdan seçilir.")]
        [SerializeField] private ParticleSystem blastShardParticles;
        [SerializeField, Min(0)] private int blastShardCount = 7;

        [Tooltip("Parçaların savrulma hızı (birim/sn).")]
        [SerializeField, Min(0f)] private float blastShardSpeed = 4.2f;

        [Tooltip("Süper bombanın kendi patlama efekti. Atanmazsa explodingPaticles kullanılır.")]
        [SerializeField] private ParticleSystem superExplodingParticles;

        [Tooltip("Süper eşleşmede özel taş (roket, bomba) belirirken bir kez çalışan efekt.")]
        [SerializeField] private ParticleSystem rocketSpawnParticles;

        [Tooltip("İki bomba süper bombaya dönüşürken açılan yıldız halkası.")]
        [SerializeField] private ParticleSystem superBombSpawnParticles;

        [Tooltip("Süper eşleşmede kayan taşın arkasındaki hız çizgileri; -X yönü taşın gerisidir.")]
        [SerializeField] private ParticleSystem mergeStreakParticles;

        [Tooltip("Roket ateşlenince bir kez çalışan efekt. Yatay için tasarlandı; dikeyde -90° döner.")]
        [SerializeField] private ParticleSystem rocketFireParticles;

        [Tooltip("Birleşen iki roket artı biçiminde ateşlenirken merkezdeki parlama.")]
        [SerializeField] private ParticleSystem crossFireParticles;

        [Tooltip("İki roket dönerken arkalarında büyüyen ışık; ateşlenince kapanır.")]
        [SerializeField] private ParticleSystem doubleRocketParticles;

        [Header("Pervane, ışık topu ve birleşmeler")]
        [Tooltip("Roket + bomba: üç satır ve üç sütun ateşlenirken merkezdeki parlama.")]
        [SerializeField] private ParticleSystem volleyParticles;

        [Tooltip("Pervane havalanırken dört komşuya vuran artı.")]
        [SerializeField] private ParticleSystem propellerLaunchParticles;

        [Tooltip("Pervane hedefine çarpınca.")]
        [SerializeField] private ParticleSystem propellerHitParticles;

        [Tooltip("Şimşek çarpmış, patlamayı bekleyen taşın üstündeki kıvılcımlar. Döngüde oynar.")]
        [SerializeField] private ParticleSystem gemChargeParticles;

        [Tooltip("Işık topu patlarken.")]
        [SerializeField] private ParticleSystem lightBallBurstParticles;

        [Tooltip("İki ışık topu bütün tahtayı silerken merkezden yayılan dalga.")]
        [SerializeField] private ParticleSystem boardClearParticles;

        // Mikser grubu AudioSource'un özelliği, klibin değil — her sesin kendi kaynağı var.
        [SerializeField] private AudioSource matchSource;
        [SerializeField] private AudioSource superMatchSource;
        [SerializeField] private AudioSource explodingSource;

        [SerializeField] private AudioClip matchClip, superMatchClip, explodingClip, bombClip, doubleRocketClip;

        [Tooltip("Hammer'ın taşa vurduğu anda çalan ses.")]
        [SerializeField] private AudioClip hammerClip;

        [Header("Pervane ve ışık topu sesleri (boşsa eldeki en yakın ses çalar)")]
        [SerializeField] private AudioClip propellerLaunchClip;
        [SerializeField] private AudioClip propellerHitClip;
        [SerializeField] private AudioClip lightBallChargeClip;

        [Header("Ses seviyeleri")]
        [SerializeField, Range(0f, 1f)] private float matchVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float superMatchVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float explodingVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float bombVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float doubleRocketVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float hammerVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float propellerVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float lightBallVolume = 1f;

        [Tooltip("Birleşme klibinde ateşlemenin duyulduğu an (sn). Ses, ateşleme bu ana denk gelecek yerden başlar.")]
        [SerializeField, Min(0f)] private float doubleRocketFireTime = 1f;

        [Tooltip("Süper bomba sesinin içinde patlamanın duyulduğu an (sn).")]
        [SerializeField, Min(0f)] private float superBombBoomTime = 1.83f;

        [Tooltip("Board'a bağlı kırılma/patlama efektlerinin root'u. Boş bırakılırsa BoardPresentation altında çalışma anında oluşturulur.")]
        [SerializeField] private Transform boardVfxRoot;

        private Transform boardPresentation;
        private CameraKick cameraKick;

        // Klibin ortasından çalabilmek için kendi kaynağı var; PlayOneShot hep baştan başlar.
        private AudioSource timedSource;

        public ParticleSystem ExplodingParticles => explodingPaticles;
        public ParticleSystem SuperExplodingParticles => superExplodingParticles != null ? superExplodingParticles : explodingPaticles;
        public ParticleSystem RocketFireParticles => rocketFireParticles;
        public ParticleSystem CrossFireParticles => crossFireParticles;
        public ParticleSystem DoubleRocketParticles => doubleRocketParticles;
        public ParticleSystem VolleyParticles => volleyParticles;
        public ParticleSystem PropellerLaunchParticles => propellerLaunchParticles;
        public ParticleSystem PropellerHitParticles => propellerHitParticles;
        public ParticleSystem LightBallBurstParticles => lightBallBurstParticles;
        public ParticleSystem BoardClearParticles => boardClearParticles;

        // Tahtayla birlikte hareket eden efekt ve uçan parçaların kökü.
        public Transform BoardRoot => GetBoardVfxRoot();

        // Sahne referansı eksikse Resources'taki sabit yoldan yüklenir.
        private void Awake()
        {
            if (bombClip == null) bombClip = Resources.Load<AudioClip>(BombClipResourcePath);
            if (doubleRocketClip == null) doubleRocketClip = Resources.Load<AudioClip>(DoubleRocketClipResourcePath);

            timedSource = gameObject.AddComponent<AudioSource>();
            timedSource.playOnAwake = false;
            timedSource.outputAudioMixerGroup = explodingSource.outputAudioMixerGroup;

            if (Camera.main != null) cameraKick = Camera.main.gameObject.AddComponent<CameraKick>();
        }

        public void Initialize(Transform boardPresentation)
        {
            this.boardPresentation = boardPresentation;

            Prewarm(destroyParticlesRed, 6);
            Prewarm(destroyParticlesBlue, 6);
            Prewarm(destroyParticlesGreen, 6);
            Prewarm(destroyParticlesYellow, 6);
            Prewarm(mergeStreakParticles, 6);
            Prewarm(rocketSpawnParticles, 2);
            Prewarm(rocketFireParticles, 2);
            Prewarm(explodingPaticles, 2);
            Prewarm(blastShardParticles, 40);
            Prewarm(SuperExplodingParticles, 1);
            Prewarm(doubleRocketParticles, 1);
            Prewarm(crossFireParticles, 1);
            Prewarm(superBombSpawnParticles, 1);
            Prewarm(propellerLaunchParticles, 1);
            Prewarm(propellerHitParticles, 3);
            Prewarm(gemChargeParticles, 6);
            Prewarm(lightBallBurstParticles, 1);
            Prewarm(volleyParticles, 1);
            Prewarm(boardClearParticles, 1);
        }

        public void PlayMatch() => matchSource.PlayOneShot(matchClip, matchVolume);
        public void PlaySuperMatch() => superMatchSource.PlayOneShot(superMatchClip, superMatchVolume);
        public void PlayExplosion() => explodingSource.PlayOneShot(explodingClip, explodingVolume);

        public void PlayPropellerLaunch() => PlaySpecial(propellerLaunchClip, superMatchClip, propellerVolume);
        public void PlayPropellerHit() => PlaySpecial(propellerHitClip, explodingClip, propellerVolume);
        public void PlayLightBallCharge() => PlaySpecial(lightBallChargeClip, superMatchClip, lightBallVolume);

        private void PlaySpecial(AudioClip clip, AudioClip fallback, float volume) =>
            explodingSource.PlayOneShot(clip != null ? clip : fallback, volume);

        public void PlayHammerHit()
        {
            if (hammerClip != null) explodingSource.PlayOneShot(hammerClip, hammerVolume);
        }

        // Süper bomba fitili; klip yoksa sessiz kalır.
        // delay: birleşmeden patlamaya kadar geçecek süre.
        public void PlaySuperBombFuse(float delay) =>
            PlayTimed(bombClip, bombVolume, superBombBoomTime, delay);

        // delay: birleşmeden ateşlemeye kadar geçecek süre.
        public void PlayDoubleRocketMerge(float delay) =>
            PlayTimed(doubleRocketClip, doubleRocketVolume, doubleRocketFireTime, delay);

        // Ses, içindeki patlama (boomTime) tam delay kadar sonra duyulacak yerden başlar.
        private void PlayTimed(AudioClip clip, float volume, float boomTime, float delay)
        {
            if (clip == null) return;

            timedSource.clip = clip;
            timedSource.volume = explodingSource.volume * volume;
            timedSource.time = Mathf.Clamp(boomTime - delay, 0f, clip.length);
            timedSource.Play();
        }

        // strength 1: tek bomba.
        public void Shake(float strength)
        {
            if (cameraKick != null) cameraKick.Play(strength);
        }

        // Efektler yok edilmez, kapanıp yeniden kullanılır: her kırılmada onlarca obje
        // üretip silmek cascade ortasında kare atlatıyordu.
        private readonly Dictionary<ParticleSystem, List<ParticleSystem>> vfxPool = new();

        // İzleyen efektlerin coroutine'leri; efekt yeniden kullanılınca eskisi durur.
        private readonly Dictionary<ParticleSystem, Coroutine> follows = new();

        // İlk eşleşme takılmasın diye efektler tahta kurulurken hazırlanır.
        private void Prewarm(ParticleSystem prefab, int count)
        {
            if (prefab == null) return;

            for (int i = 0; i < count; i++) CreateVfx(prefab).gameObject.SetActive(false);
        }

        // Efekt ortak root altında doğar ve local simulation kullanır: BoardPresentation
        // hareket ederken world-space'de asılı kalmaz. Prefab null ise hiçbir şey yapmaz.
        public ParticleSystem SpawnBoardVfx(ParticleSystem prefab, Vector3 worldPosition, Quaternion rotation)
        {
            if (prefab == null) return null;

            ParticleSystem effect = null;

            if (vfxPool.TryGetValue(prefab, out List<ParticleSystem> pool))
            {
                effect = pool.Find(pooled => !pooled.gameObject.activeSelf);
            }

            if (effect == null)
            {
                effect = CreateVfx(prefab);
                effect.gameObject.SetActive(false);
            }

            if (follows.Remove(effect, out Coroutine follow) && follow != null) StopCoroutine(follow);

            effect.transform.SetPositionAndRotation(worldPosition, rotation);
            effect.gameObject.SetActive(true);
            effect.Play(true);

            return effect;
        }

        // Bitmesi beklenmeden kapatılan efekt; havuza döner.
        public void StopBoardVfx(ParticleSystem effect)
        {
            if (effect != null) effect.gameObject.SetActive(false);
        }

        // Prefablar bitince kendini siler; havuzdaki kopya bunun yerine kapanır.
        private ParticleSystem CreateVfx(ParticleSystem prefab)
        {
            ParticleSystem effect = Instantiate(prefab, GetBoardVfxRoot());

            foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = system.main;
                main.stopAction = system == effect ? ParticleSystemStopAction.Disable : ParticleSystemStopAction.None;
            }

            foreach (CFXR_Effect cartoonEffect in effect.GetComponentsInChildren<CFXR_Effect>(true))
            {
                cartoonEffect.clearBehavior = CFXR_Effect.ClearBehavior.None;
            }

            SetParticleSimulationLocal(effect.gameObject);

            if (!vfxPool.TryGetValue(prefab, out List<ParticleSystem> pool)) vfxPool[prefab] = pool = new List<ParticleSystem>();

            pool.Add(effect);
            return effect;
        }

        // Taşın rengine göre kırılma efekti; özel taşların (bomb/rocket) efekti yok.
        public void SpawnDestroyParticle(Potion item)
        {
            ParticleSystem effect = item.PotionType switch
            {
                PotionType.Red => destroyParticlesRed,
                PotionType.Blue => destroyParticlesBlue,
                PotionType.Green => destroyParticlesGreen,
                PotionType.Yellow => destroyParticlesYellow,
                _ => null
            };

            SpawnBoardVfx(effect, item.transform.position, Quaternion.identity);
        }

        // Patlamanın kırdığı taş: normal kırılmaya ek olarak iri parçaları patlamanın
        // merkezinden dışa savrulur, sürtünmeyle yavaşlayıp düşer.
        public void SpawnBlastShards(Potion item, Vector2 blastCenter)
        {
            // Shards.png satırları: kırmızı, mavi, yeşil, sarı.
            int row = item.PotionType switch
            {
                PotionType.Red => 0,
                PotionType.Blue => 1,
                PotionType.Green => 2,
                PotionType.Yellow => 3,
                _ => -1
            };

            if (row < 0) return;

            Vector2 position = item.transform.position;
            ParticleSystem shards = SpawnBoardVfx(blastShardParticles, position, Quaternion.identity);

            if (shards == null) return;

            ParticleSystem.TextureSheetAnimationModule sheet = shards.textureSheetAnimation;
            sheet.rowIndex = row;

            Vector2 outward = (position - blastCenter).normalized;

            for (int i = 0; i < blastShardCount; i++)
            {
                Vector2 scatter = Random.insideUnitCircle;
                Vector2 velocity = (outward + scatter * 0.75f) * (blastShardSpeed * Random.Range(0.35f, 1.15f));

                shards.Emit(new ParticleSystem.EmitParams
                {
                    position = scatter * 0.14f,
                    velocity = velocity,
                    applyShapeToPosition = false
                }, 1);
            }
        }

        // Şimşeğin çarptığı taşı izler; StopBoardVfx ile kapatılır.
        public ParticleSystem SpawnGemCharge(Potion gem)
        {
            ParticleSystem effect = SpawnBoardVfx(gemChargeParticles, gem.transform.position, Quaternion.identity);

            FollowWhileAlive(effect, gem);

            return effect;
        }

        public void SpawnSuperBombParticle(Potion bomb)
        {
            ParticleSystem effect = SpawnBoardVfx(superBombSpawnParticles, bomb.transform.position, Quaternion.identity);

            if (effect != null) FollowWhileAlive(effect, bomb);
        }

        // Özel taşın belirme parıltısı; taş o sırada inerse efekt de iner.
        // Bomba oluşurken diğerlerinden çok büyür, yıldız halkası da onunla büyür.
        public void SpawnSpecialParticle(Potion item)
        {
            const float bombScale = 1.2f;

            ParticleSystem effect = SpawnBoardVfx(rocketSpawnParticles, item.transform.position, Quaternion.identity);

            if (effect == null) return;

            effect.transform.localScale = Vector3.one * (item.PotionType == PotionType.Bomb ? bombScale : 1f);
            FollowWhileAlive(effect, item);
        }

        // Birleşen taşı izler ama çıkan çizgiler tahtada, geride kalır.
        public void SpawnMergeStreak(Potion item, Vector2 direction)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            ParticleSystem streak = SpawnBoardVfx(mergeStreakParticles, item.transform.position, Quaternion.Euler(0f, 0f, angle));

            if (streak == null) return;

            SetParticleSimulationOnBoard(streak.gameObject);
            FollowWhileAlive(streak, item);
        }

        // Efekt taşın çocuğu yapılmaz: taş havuza dönünce onunla kapanır, havuzdan
        // çıkınca da yeniden oynardı.
        private void FollowWhileAlive(ParticleSystem effect, Potion item)
        {
            if (effect != null) follows[effect] = StartCoroutine(Follow(effect.transform, item));
        }

        private static IEnumerator Follow(Transform effect, Potion item)
        {
            while (effect.gameObject.activeSelf && item.isActiveAndEnabled)
            {
                effect.position = item.transform.position;
                yield return null;
            }
        }

        // Hareket eden kaynağın izi geride kalsın, ama Cannon tahtayı kaydırırken
        // tahtadan kopmasın: parçacıklar tahtanın kendi uzayında yaşar.
        public void SetParticleSimulationOnBoard(GameObject effectRoot)
        {
            Transform board = GetBoardVfxRoot();

            foreach (ParticleSystem system in effectRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = system.main;
                main.simulationSpace = board != null ? ParticleSystemSimulationSpace.Custom : ParticleSystemSimulationSpace.World;
                main.customSimulationSpace = board;
            }
        }

        public static void SetParticleSimulationLocal(GameObject effectRoot)
        {
            foreach (ParticleSystem system in effectRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = system.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
            }
        }

        // Root Inspector'da verilmediyse BoardPresentation altında bulunur ya da oluşturulur.
        private Transform GetBoardVfxRoot()
        {
            if (boardVfxRoot != null) return boardVfxRoot;
            if (boardPresentation == null) return null;

            Transform existingRoot = boardPresentation.Find("BoardVFX");
            if (existingRoot != null)
            {
                boardVfxRoot = existingRoot;
                return boardVfxRoot;
            }

            GameObject root = new("BoardVFX");
            boardVfxRoot = root.transform;
            boardVfxRoot.SetParent(boardPresentation, worldPositionStays: false);
            return boardVfxRoot;
        }
    }
}
