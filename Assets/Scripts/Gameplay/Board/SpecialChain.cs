using System;
using System.Collections;
using UnityEngine;
using Match3.Gameplay.Potions;
using Match3.Gameplay.Session;
using Match3.Shared;

namespace Match3.Gameplay.Board
{
    // Özel taş zincirinin çekirdeği: tetikleme, 3x3 patlama, roket süpürmesi, hücre
    // temizleme. Bir özel taş diğerini buradan tetikler. İki özel taşın birleşmesi
    // SpecialCombos'ta, pervanenin uçuşu PropellerSquad'da, ışık topunun şimşekleri
    // LightBallStrike'tadır; hepsi hücreleri yine buradan temizler. Tahtayı doldurmak
    // PotionBoard'un işidir.
    public sealed class SpecialChain : MonoBehaviour
    {
        // Bomba patladıktan sonra tahta en az bu kadar boş kalır; patlama görülmeden
        // üstteki taşlar düşmeye başlamasın.
        [SerializeField, Min(0f)] private float blastHoldDuration = 0.3f;

        // Bombanın çevresindeki taşlar ışık topu onlara değince kırılır.
        [SerializeField, Min(0f)] private float blastRingDelay = 0.04f;

        [Header("Roket")]
        [Tooltip("Uçan iki yarı.")]
        [SerializeField] private RocketPair rocketPairPrefab;

        // Roket parçalarının satır boyunca ilerleme hızı (birim/sn).
        // 0 olamaz: parçalar ilerlemezse süpürme döngüsü hiç bitmez.
        [SerializeField, Min(0.1f)] private float rocketSpeed = 9.6f;

        // Roket parçaları tahtayı geçtikten sonra bu kadar daha uçar; alevin kendi boyu
        // bunun üstüne eklenir.
        [SerializeField, Min(0f)] private float rocketExitDuration = 0.3f;

        [Tooltip("Hattaki son taş kırıldıktan sonra düşüş başlamadan önceki bekleme.")]
        [SerializeField, Min(0f)] private float rocketSettleDelay = 0.13f;

        [Header("Pervane")]
        [Tooltip("Pervane havalanırken dört komşusuna bu kadar sonra çarpar.")]
        [SerializeField, Min(0f)] private float propellerHitDelay = 0.1f;

        [Tooltip("Çarptığı taşlar kırıldıktan sonra düşüş başlamadan önceki bekleme.")]
        [SerializeField, Min(0f)] private float propellerSettleDelay = 0.12f;

        // Her özel taş bu kadar puan verir (zincir dahil).
        [SerializeField] private int bombPoints = 10;

        // Sıcak hava dalgası arkadaki görüntüyü yeniden örnekler; aynı anda en fazla bu
        // kadar çift çizer, çok roketli anlarda telefon yorulmasın.
        private const int MaxHazePairs = 2;

        private BoardGrid grid;
        private BoardGeometry geometry;
        private BoardEffects effects;
        private BoardRefill refill;
        private PropellerSquad propellers;
        private LightBallStrike lightBall;
        private Action<Potion> releasePotion;
        private ComponentPool<RocketPair> rockets;

        // releasePotion: temizlenen taşı hedeflere sayıp havuza döndüren geri çağrı.
        public void Initialize(
            BoardGrid grid, BoardGeometry geometry, BoardEffects effects, BoardRefill refill,
            PropellerSquad propellers, LightBallStrike lightBall, Action<Potion> releasePotion)
        {
            this.grid = grid;
            this.geometry = geometry;
            this.effects = effects;
            this.refill = refill;
            this.propellers = propellers;
            this.lightBall = lightBall;
            this.releasePotion = releasePotion;

            // Roket + bomba altı çifti aynı karede ateşler. Kıvılcımlar roketin geçtiği yerde,
            // hattın üstünde kalır.
            rockets = new ComponentPool<RocketPair>(rocketPairPrefab, effects.BoardRoot, 10,
                pair => effects.SetParticleSimulationOnBoard(pair.gameObject));
        }

        // Bir patlama zincirinin (ya da eşleşme temizliğinin) işlem-yerel durumu.
        // Zincir bitince tahta YALNIZCA BİR KEZ doldurulur. Referans tipi, çünkü zincirin
        // coroutine'leri aynı nesneyi paylaşır; cascade sırasında dokunmaya izin
        // verdiğimiz için birden fazla zincir aynı anda çalışabilir, statik olamaz.
        //
        // Bir taş iki kez tetiklenemez: tetiklendiği anda hücresinden çıkar ya da kilitlenir.
        public class ChainContext
        {
            // Hâlâ süren patlama/süpürme/kırılma sayısı; sıfırlanınca refill başlar.
            public int running;

            // Zincirdeki son bombanın patlama anı.
            public float lastBlastTime = float.NegativeInfinity;
        }

        public IEnumerator ExplodeChain(Potion first)
        {
            ChainContext chain = new();

            Trigger(first, chain);

            yield return Wait(chain);
        }

        public IEnumerator Wait(ChainContext chain)
        {
            yield return new WaitUntil(() =>
                chain.running == 0 && Time.time - chain.lastBlastTime >= blastHoldDuration);
        }

        // Özel taşı çalıştırır. Halkalar birbirini beklemez: her biri TEMAS ANINDA başlar,
        // yoksa yoldaki bomba, süpürme tahtayı baştan sona geçene kadar patlamazdı.
        public void Trigger(Potion special, ChainContext chain)
        {
            Vector2Int cell = special.Cell;

            switch (special.PotionType)
            {
                case PotionType.Bomb:
                    Consume(special);
                    BlastAround(cell, chain);
                    break;

                case PotionType.Rocket:
                    bool vertical = special.IsVerticalRocket;
                    Consume(special);
                    FireRocket(cell, vertical, chain);
                    break;

                case PotionType.Propeller:
                    Consume(special);
                    LaunchPropellers(cell, PropellerCargo.None, 1, chain);
                    break;

                // Top, şimşekleri bitene kadar yerinde kalır.
                case PotionType.LightBall:
                    lightBall.Strike(special, chain);
                    break;
            }
        }

        // Özel taş görevini bir efekte devretti: hücresi boşalır, taş havuza döner.
        public void Consume(Potion special)
        {
            refill.KeepOpen(special.XIndex);
            grid.Clear(special.Cell);
            releasePotion(special);
        }

        public void AddSpecialPoints() => GameManager.Instance.AddPoints(bombPoints);

        // Bomba: merkez dahil 3x3 alanı temizler.
        public void BlastAround(Vector2Int center, ChainContext chain)
        {
            effects.SpawnBoardVfx(effects.ExplodingParticles, geometry.CellToWorld(center), Quaternion.identity);
            effects.PlayBomb();
            effects.Shake(1f);
            chain.lastBlastTime = Time.time;
            AddSpecialPoints();

            ClearCell(center, chain);

            chain.running++;
            StartCoroutine(ClearRing(center, chain));
        }

        private IEnumerator ClearRing(Vector2Int center, ChainContext chain)
        {
            yield return new WaitForSeconds(blastRingDelay);

            // Merkeze bu arada başka taş inmiş olabilir; o patlamaya dahil değil.
            ClearSquareRing(center, 1, chain, geometry.CellToWorld(center));

            chain.running--;
        }

        // Merkezden ring hücre uzaktaki kare çerçeve; içi temizlenmez.
        public void ClearSquareRing(Vector2Int center, int ring, ChainContext chain, Vector2 blastCenter)
        {
            for (int x = -ring; x <= ring; x++)
            {
                for (int y = -ring; y <= ring; y++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != ring) continue;

                    ClearCell(center + new Vector2Int(x, y), chain, blastCenter);
                }
            }
        }

        // Tek roket: ateşleme efekti, sesi, puanı ve süpürmesi.
        public void FireRocket(Vector2Int origin, bool vertical, ChainContext chain)
        {
            effects.PlayRocket();
            AddSpecialPoints();
            effects.SpawnBoardVfx(effects.RocketFireParticles, geometry.CellToFront(origin),
                vertical ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.identity);

            SweepLine(origin, vertical, chain);
        }

        // İki parça merkezden dışa sabit hızla uçar, üzerinden geçtikleri hücreyi temizler.
        // Yatayda satır, dikeyde sütun boyunca gider; görsel aynı, yalnızca eksen değişir.
        public void SweepLine(Vector2Int origin, bool vertical, ChainContext chain)
        {
            chain.running++;
            StartCoroutine(SweepRoutine(origin, vertical, chain));
        }

        private IEnumerator SweepRoutine(Vector2Int origin, bool vertical, ChainContext chain)
        {
            Vector2Int step = vertical ? Vector2Int.up : Vector2Int.right;
            int length = vertical ? BoardDefinition.VisibleHeight : BoardDefinition.VisibleWidth;
            int start = vertical ? origin.y : origin.x;
            int farthest = Mathf.Max(start, length - 1 - start);

            RocketPair pair = rockets.Get();

            pair.Launch(geometry.CellToWorld(origin), vertical, rocketSpeed,
                farthest * geometry.CellSize + rocketExitDuration * rocketSpeed,
                withHaze: rockets.ActiveCount < MaxHazePairs);

            ClearCell(origin, chain);

            for (int reached = 0; reached < farthest;)
            {
                yield return null;

                int passed = Mathf.Min(farthest, Mathf.FloorToInt(pair.Travelled / geometry.CellSize));

                while (reached < passed)
                {
                    reached++;
                    ClearCell(origin + step * reached, chain);
                    ClearCell(origin - step * reached, chain);
                }
            }

            yield return new WaitForSeconds(rocketSettleDelay);

            chain.running--;
        }

        // Pervaneler havalanır, dört komşuya çarpar ve hedeflerine uçar. Uçuş zinciri
        // tutmaz: onlar havadayken tahta dolar.
        public void LaunchPropellers(Vector2Int origin, PropellerCargo cargo, int count, ChainContext chain)
        {
            effects.PlayPropellerLaunch();
            AddSpecialPoints();
            effects.SpawnBoardVfx(effects.PropellerLaunchParticles, geometry.CellToFront(origin), Quaternion.identity);

            propellers.Launch(origin, cargo, count);

            chain.running++;
            StartCoroutine(ClearCross(origin, chain));
        }

        private IEnumerator ClearCross(Vector2Int origin, ChainContext chain)
        {
            // Çarpana kadar üstteki taş pervanenin boşalttığı hücreye inmesin; inerse artı onu ıskalar.
            refill.HoldColumns(origin.x, 1);

            yield return new WaitForSeconds(propellerHitDelay);

            Vector2 center = geometry.CellToWorld(origin);

            ClearCell(origin + Vector2Int.up, chain, center);
            ClearCell(origin + Vector2Int.down, chain, center);
            ClearCell(origin + Vector2Int.left, chain, center);
            ClearCell(origin + Vector2Int.right, chain, center);

            yield return new WaitForSeconds(propellerSettleDelay);

            refill.ReleaseColumns(origin.x, 1);

            chain.running--;
        }

        // Tek hücre temizler; özel taş bulursa zincire ekler.
        // blastCenter verilirse parçalar o noktadan dışa savrulur.
        public void ClearCell(Vector2Int cell, ChainContext chain, Vector2? blastCenter = null)
        {
            if (!BoardDefinition.IsPlayable(cell)) return;

            Potion potion = grid.PotionAt(cell);

            // Kilitli taş özel taşa dönüşmek ya da ışık topuyla patlamak üzere; patlama onu almaz.
            if (potion == null || potion.IsMerging) return;

            if (potion.PotionType.IsSpecial())
            {
                Trigger(potion, chain);
                return;
            }

            refill.KeepOpen(cell.x);
            grid.Clear(cell);

            effects.SpawnDestroyParticle(potion);
            if (blastCenter.HasValue) effects.SpawnBlastShards(potion, blastCenter.Value);
            releasePotion(potion);
        }
    }
}
