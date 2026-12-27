using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Match3.Gameplay.Potions;
using Match3.Shared;

namespace Match3.Gameplay.Board
{
    // Işık topu: bir rengin bütün taşlarına sırayla şimşek atar, sonra hepsi birden
    // patlar. gift verilirse çarpılan taşlar o özel taşa dönüşür ve peş peşe çalışır.
    public sealed class LightBallStrike : MonoBehaviour
    {
        private const int ColorCount = (int)PotionType.Bomb;

        [SerializeField] private LightningBolt boltPrefab;

        [Tooltip("İlk şimşekten önce topun dolma süresi.")]
        [SerializeField, Min(0f)] private float chargeDuration = 0.25f;

        [Tooltip("Peş peşe iki şimşeğin arası.")]
        [SerializeField, Min(0f)] private float boltInterval = 0.07f;

        [Tooltip("Çok taş varken şimşekler sıklaşır; hepsi bu sürede atılır.")]
        [SerializeField, Min(0f)] private float maxStrikeDuration = 1.1f;

        [Tooltip("Son şimşekten patlamaya kadar geçen süre.")]
        [SerializeField, Min(0f)] private float burstDelay = 0.3f;

        [Tooltip("Dönüşen özel taşların çalışma aralığı.")]
        [SerializeField, Min(0f)] private float giftInterval = 0.09f;

        private BoardGrid grid;
        private BoardGeometry geometry;
        private BoardEffects effects;
        private SpecialChain chains;
        private ComponentPool<LightningBolt> bolts;

        public void Initialize(BoardGrid grid, BoardGeometry geometry, BoardEffects effects, SpecialChain chains)
        {
            this.grid = grid;
            this.geometry = geometry;
            this.effects = effects;
            this.chains = chains;

            bolts = new ComponentPool<LightningBolt>(boltPrefab, effects.BoardRoot, 6);
        }

        // Dokunulan ya da patlamayla tetiklenen top en çok bulunan rengi alır.
        public void Strike(Potion ball, SpecialChain.ChainContext chain) =>
            Strike(ball, MostCommonColor(), gift: null, chain);

        public void Strike(Potion ball, PotionType color, PotionType? gift, SpecialChain.ChainContext chain)
        {
            // Kilit hemen konur: aynı karede ikinci bir patlama topu bir daha tetiklemesin.
            ball.SetMerging(true);

            chain.running++;
            StartCoroutine(StrikeRoutine(ball, color, gift, chain));
        }

        // Kilitli taşlar sayılmaz: onları başka bir top ya da birleşme almıştır.
        public PotionType MostCommonColor()
        {
            int[] counts = new int[ColorCount];

            foreach (Potion potion in FreePotions())
            {
                if (!potion.PotionType.IsSpecial()) counts[(int)potion.PotionType]++;
            }

            int best = 0;

            for (int color = 1; color < ColorCount; color++)
            {
                if (counts[color] > counts[best]) best = color;
            }

            return (PotionType)best;
        }

        private IEnumerator StrikeRoutine(Potion ball, PotionType color, PotionType? gift, SpecialChain.ChainContext chain)
        {
            ball.ChargeLightBall();
            effects.PlayLightBallCharge();

            yield return new WaitForSeconds(chargeDuration);

            List<Potion> struck = new();
            List<ParticleSystem> auras = new();
            List<Potion> targets = CollectTargets(color);
            float interval = targets.Count > 0 ? Mathf.Min(boltInterval, maxStrikeDuration / targets.Count) : 0f;
            float nextBolt = Time.time;

            foreach (Potion target in targets)
            {
                // Sırası gelene kadar başka bir eşleşme ya da patlama almış olabilir.
                if (!IsFree(target) || target.PotionType != color) continue;

                target.SetMerging(true);
                effects.PlayLightningZap(struck.Count);
                struck.Add(target);
                StartCoroutine(HitGem(ball, target, gift, auras));

                nextBolt += interval;
                while (Time.time < nextBolt) yield return null;
            }

            yield return new WaitForSeconds(burstDelay);

            foreach (ParticleSystem aura in auras) effects.StopBoardVfx(aura);

            effects.PlayLightBallBurst();
            effects.Shake(1.1f);
            effects.SpawnBoardVfx(effects.LightBallBurstParticles, geometry.CellToFront(ball.Cell), Quaternion.identity);
            chains.AddSpecialPoints();
            chain.lastBlastTime = Time.time;

            Vector2 center = geometry.CellToWorld(ball.Cell);
            chains.Consume(ball);

            foreach (Potion potion in struck)
            {
                potion.SetMerging(false);

                if (!gift.HasValue)
                {
                    chains.ClearCell(potion.Cell, chain, center);
                    continue;
                }

                // Dönüşenler sırası gelene kadar kilitli kalır: dokunuş ya da takas onları
                // ayrı bir hamleye çevirmesin.
                chains.Trigger(potion, chain);

                yield return new WaitForSeconds(giftInterval);
            }

            chain.running--;
        }

        // Şimşek taşa varınca taş ya kıvılcımlanıp patlamayı bekler ya da özel taşa dönüşür.
        private IEnumerator HitGem(Potion ball, Potion gem, PotionType? gift, List<ParticleSystem> auras)
        {
            LightningBolt bolt = bolts.Get();
            bolt.Strike(ball.transform, gem.transform);

            yield return new WaitForSeconds(bolt.ReachTime);

            if (!gift.HasValue)
            {
                auras.Add(effects.SpawnGemCharge(gem));
                yield break;
            }

            gem.BecomeSpecial(gift.Value, vertical: Random.value < 0.5f);
            gem.PlayAppear();
            effects.SpawnSpecialParticle(gem);
        }

        private List<Potion> CollectTargets(PotionType color)
        {
            List<Potion> targets = new();

            foreach (Potion potion in FreePotions())
            {
                if (potion.PotionType == color) targets.Add(potion);
            }

            // Şimşekler tahtaya dağınık düşsün.
            for (int i = targets.Count - 1; i > 0; i--)
            {
                int other = Random.Range(0, i + 1);
                (targets[i], targets[other]) = (targets[other], targets[i]);
            }

            return targets;
        }

        private IEnumerable<Potion> FreePotions()
        {
            for (int x = 0; x < BoardDefinition.VisibleWidth; x++)
            {
                for (int y = 0; y < BoardDefinition.VisibleHeight; y++)
                {
                    Potion potion = grid.PotionAt(new Vector2Int(x, y));

                    if (potion != null && !potion.IsMerging) yield return potion;
                }
            }
        }

        // Kırılıp yeniden doğan taş gizli satırlarda bekliyor olabilir; orası vurulmaz.
        private bool IsFree(Potion potion) =>
            !potion.IsMerging && BoardDefinition.IsPlayable(potion.Cell) && grid.Contains(potion);
    }
}
