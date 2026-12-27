using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Match3.Gameplay.Potions;
using Match3.Shared;

namespace Match3.Gameplay.Board
{
    // Tahtaya ait görsel ve ses efektleri: particle prefab'ları, sesler,
    // efektlerin BoardPresentation altında doğması.
    public sealed class BoardEffects : MonoBehaviour
    {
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

        [Header("Sesler: tahta")]
        [SerializeField] private SoundCue match;

        [Tooltip("Özel taş çıkaran eşleşme; taşın belirişini de kapsar.")]
        [SerializeField] private SoundCue superMatch;
        [SerializeField] private SoundCue swap;
        [SerializeField] private SoundCue swapBack;

        [Header("Sesler: özel taşlar")]
        [SerializeField] private SoundCue bomb;
        [SerializeField] private SoundCue rocket;
        [SerializeField] private SoundCue propellerLaunch;
        [SerializeField] private SoundCue propellerHit;
        [SerializeField] private SoundCue lightBallCharge;
        [Tooltip("Her şimşek bir nota yukarı.")]
        [SerializeField] private SoundCue lightningZap;
        [SerializeField] private SoundCue lightBallBurst;

        [Header("Sesler: birleşmeler ve vuruşlar")]
        [SerializeField] private SoundCue superBombFuse;
        [SerializeField] private SoundCue superBomb;
        [SerializeField] private SoundCue rocketCharge;
        [SerializeField] private SoundCue crossFire;
        [SerializeField] private SoundCue boardClear;
        [SerializeField] private SoundCue hammer;
        [SerializeField] private SoundCue cannon;

        [SerializeField] private SfxPlayer sfx;

        [Tooltip("Board'a bağlı kırılma/patlama efektlerinin root'u. Boş bırakılırsa BoardPresentation altında çalışma anında oluşturulur.")]
        [SerializeField] private Transform boardVfxRoot;

        private Transform boardPresentation;
        private CameraKick cameraKick;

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

        private void Awake()
        {
            if (Camera.main != null) cameraKick = Camera.main.gameObject.AddComponent<CameraKick>();
        }

        public void Initialize(Transform boardPresentation)
        {
            this.boardPresentation = boardPresentation;

            // Sayılar en kalabalık anlara göre: süper bomba ve ışık topu birleşmeleri.
            Prewarm(destroyParticlesRed, 16);
            Prewarm(destroyParticlesBlue, 16);
            Prewarm(destroyParticlesGreen, 16);
            Prewarm(destroyParticlesYellow, 16);
            Prewarm(mergeStreakParticles, 6, streak => SetParticleSimulationOnBoard(streak.gameObject));
            Prewarm(rocketSpawnParticles, 14);
            Prewarm(rocketFireParticles, 12);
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

        public void PlayMatch() => sfx.Play(match);
        public void PlaySuperMatch() => sfx.Play(superMatch);
        public void PlaySwap() => sfx.Play(swap);
        public void PlaySwapBack() => sfx.Play(swapBack);

        public void PlayBomb() => sfx.Play(bomb);
        public void PlayRocket() => sfx.Play(rocket);
        public void PlayPropellerLaunch() => sfx.Play(propellerLaunch);
        public void PlayPropellerHit() => sfx.Play(propellerHit);
        public void PlayLightBallCharge() => sfx.Play(lightBallCharge);
        public void PlayLightningZap(int step) => sfx.PlayStep(lightningZap, step);
        public void PlayLightBallBurst() => sfx.Play(lightBallBurst);

        public void PlaySuperBomb() => sfx.Play(superBomb);
        public void PlayCrossFire() => sfx.Play(crossFire);
        public void PlayBoardClear() => sfx.Play(boardClear);
        public void PlayHammerHit() => sfx.Play(hammer);
        public void PlayCannon() => sfx.Play(cannon);

        // Birleşme hazırlıkları: ses, patlamanın geldiği anda (delay) biter.
        public void PlaySuperBombFuse(float delay) => sfx.PlayOver(superBombFuse, delay);
        public void PlayRocketCharge(float delay) => sfx.PlayOver(rocketCharge, delay);
        public void PlayBoardClearCharge(float delay) => sfx.PlayOver(lightBallCharge, delay);

        // strength 1: tek bomba.
        public void Shake(float strength)
        {
            if (cameraKick != null) cameraKick.Play(strength);
        }

        // Efektler yok edilmez, kapanıp yeniden kullanılır: her kırılmada onlarca obje
        // üretip silmek cascade ortasında kare atlatıyordu.
        private readonly Dictionary<ParticleSystem, ComponentPool<ParticleSystem>> pools = new();

        // İzleyen efektlerin coroutine'leri; efekt yeniden kullanılınca eskisi durur.
        private readonly Dictionary<ParticleSystem, Coroutine> follows = new();

        // İlk eşleşme takılmasın diye efektler tahta kurulurken hazırlanır.
        private void Prewarm(ParticleSystem prefab, int count, Action<ParticleSystem> created = null)
        {
            if (prefab == null || pools.ContainsKey(prefab)) return;

            pools[prefab] = new ComponentPool<ParticleSystem>(prefab, GetBoardVfxRoot(), count, effect =>
            {
                // Bitince silinmez, kapanıp havuza döner.
                ParticleSystem.MainModule main = effect.main;
                main.stopAction = ParticleSystemStopAction.Disable;

                created?.Invoke(effect);
            });
        }

        // Efekt ortak root altında doğar; prefablar local simulation kullandığı için tahta
        // kayarken onunla gider. Prefab null ise hiçbir şey yapmaz.
        public ParticleSystem SpawnBoardVfx(ParticleSystem prefab, Vector3 worldPosition, Quaternion rotation)
        {
            if (prefab == null) return null;

            ParticleSystem effect = pools[prefab].Get();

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

            // Darbe tam taşın üstündeyse (pervane) dışa doğru yön yoktur; parçalar halka gibi açılır.
            Vector2 outward = (position - blastCenter).normalized;
            bool centered = outward == Vector2.zero;
            float turn = UnityEngine.Random.Range(0f, 360f);

            for (int i = 0; i < blastShardCount; i++)
            {
                if (centered) outward = Quaternion.Euler(0f, 0f, turn + 360f * i / blastShardCount) * Vector2.up;

                Vector2 scatter = UnityEngine.Random.insideUnitCircle;
                Vector2 velocity = (outward + scatter * 0.75f) * (blastShardSpeed * UnityEngine.Random.Range(0.35f, 1.15f));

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
