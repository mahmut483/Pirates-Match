using System.Collections;
using UnityEngine;
using Match3.Gameplay.Potions;

namespace Match3.Gameplay.Board
{
    // Takas edilen iki özel taşın birleşmesi: hangi çift ne yapar, birleşme gösterisi
    // ne kadar sürer. Hücreleri SpecialChain temizler; tahtayı doldurmak PotionBoard'un işidir.
    //
    //   bomba + bomba      7x7 süper bomba
    //   roket + roket      artı
    //   roket + bomba      üç satır + üç sütun
    //   pervane + pervane  üç pervane
    //   pervane + diğeri   hedefe taşınır, orada patlar
    //   top + diğeri       en çok bulunan renk o özel taşa dönüşür, hepsi patlar
    //   top + top          bütün tahta
    public sealed class SpecialCombos : MonoBehaviour
    {
        private const int SuperBombReach = 3;
        private const int PropellerTrio = 3;

        [Header("Süper bomba")]
        // Birleşen iki bombanın fitilinin yanma süresi; patlama bu süre dolunca başlar.
        // BombSwell klibi bu süreye sığdırılır.
        [SerializeField, Min(0f)] private float superBombFuseDuration = 1f;

        // Patlama merkezden dışa doğru halka halka ilerler; iki halka arasındaki süre.
        [SerializeField, Min(0f)] private float superBombRingDelay = 0.045f;

        // Taşlar temizlendikten sonra, üstteki taşlar düşmeden önceki boşluk.
        [SerializeField, Min(0f)] private float explosionSettleDelay = 0.25f;

        [Header("Çift roket")]
        // İki roketin birbirinin çevresinde dönme süresi; bitince artı biçiminde ateşlenirler.
        [SerializeField, Min(0f)] private float doubleRocketDelay = 0.42f;

        [Header("Roket + bomba")]
        // Roketin bombanın önünde dönme süresi. RocketLoad ve BombLoad klipleri buna sığdırılır.
        [SerializeField, Min(0f)] private float volleyDelay = 0.55f;

        [Header("Top + top")]
        // Topun tahtayı silmeden önce dolma süresi ve dalganın hızı (birim/sn).
        [SerializeField, Min(0f)] private float boardClearCharge = 0.75f;
        [SerializeField, Min(0.1f)] private float boardClearSpeed = 9f;

        private BoardGeometry geometry;
        private BoardEffects effects;
        private BoardRefill refill;
        private SpecialChain chains;
        private LightBallStrike lightBall;

        public void Initialize(
            BoardGeometry geometry, BoardEffects effects, BoardRefill refill, SpecialChain chains, LightBallStrike lightBall)
        {
            this.geometry = geometry;
            this.effects = effects;
            this.refill = refill;
            this.chains = chains;
            this.lightBall = lightBall;
        }

        // İki özel taş aynı hücrede buluşur; takasta ikisi de ev sahibinin hücresine gider.
        // Kendi hücrelerine gitselerdi hiç örtüşmezlerdi.
        public static bool Meet(Potion moved, Potion other) =>
            moved.PotionType.IsSpecial() && other.PotionType.IsSpecial();

        // Ev sahibi sürüklenen taştır; top varsa hep toptur, diğeri onun içine girer.
        public static Potion HostOf(Potion moved, Potion other) =>
            other.PotionType == PotionType.LightBall ? other : moved;

        // Takasın özel taş karşılığı; ikisi de sıradan taşsa null.
        public IEnumerator Resolve(Potion moved, Potion other)
        {
            if (Meet(moved, other))
            {
                Potion host = HostOf(moved, other);
                return Merge(host, host == moved ? other : moved);
            }

            Potion special = moved.PotionType.IsSpecial() ? moved : other;
            Potion gem = special == moved ? other : moved;

            if (!special.PotionType.IsSpecial()) return null;

            return special.PotionType == PotionType.LightBall
                ? StrikeColor(special, gem.PotionType)
                : chains.ExplodeChain(special);
        }

        private IEnumerator Merge(Potion host, Potion guest) => (host.PotionType, guest.PotionType) switch
        {
            (PotionType.LightBall, PotionType.LightBall) => ClearBoard(host, guest),
            (PotionType.LightBall, _) => ArmColor(host, guest),
            (PotionType.Propeller, PotionType.Propeller) => LaunchTrio(host, guest),
            (PotionType.Propeller, _) => CarryToTarget(host, guest, PropellerCargo.Of(guest)),
            (_, PotionType.Propeller) => CarryToTarget(host, guest, PropellerCargo.Of(host)),
            (PotionType.Bomb, PotionType.Bomb) => SuperBomb(host, guest),
            (PotionType.Rocket, PotionType.Rocket) => DoubleRocket(host, guest),
            _ => RocketVolley(host, guest)
        };

        // Gösteri boyunca başka bir patlama, dokunuş ya da eşleşme ikisini almaz. Misafir
        // hemen gizlenir: birleşmenin görüntüsünü ev sahibi tek başına çizer.
        private static void BeginMerge(Potion host, Potion guest)
        {
            host.SetMerging(true);
            guest.SetMerging(true);
            guest.gameObject.SetActive(false);
        }

        // İki taş da tahtadan kalkar. Beklerken altları boşaldıysa inmişlerdir; patlama
        // ev sahibinin o anki hücresinden başlar.
        private Vector2Int EndMerge(Potion host, Potion guest)
        {
            Vector2Int center = host.Cell;

            chains.Consume(guest);
            chains.Consume(host);

            return center;
        }

        private IEnumerator SuperBomb(Potion host, Potion guest)
        {
            BeginMerge(host, guest);
            host.IgniteSuperBomb(superBombFuseDuration);
            effects.PlaySuperBombFuse(superBombFuseDuration);
            effects.SpawnSuperBombParticle(host);

            yield return new WaitForSeconds(superBombFuseDuration);

            Vector2Int center = EndMerge(host, guest);
            Vector2 centerWorld = geometry.CellToWorld(center);

            effects.SpawnBoardVfx(effects.SuperExplodingParticles, centerWorld, Quaternion.identity);
            effects.PlayExplosion();
            effects.Shake(1.6f);
            chains.AddSpecialPoints();

            SpecialChain.ChainContext chain = new();
            HoldColumns(center.x, SuperBombReach, hold: true);

            for (int ring = 0; ring <= SuperBombReach; ring++)
            {
                // Bekleme halkalar ARASINDA; son halkadan sonra fazladan duraklama olmasın.
                if (ring > 0) yield return new WaitForSeconds(superBombRingDelay);

                ClearSquareRing(center, ring, chain, centerWorld);
            }

            yield return new WaitForSeconds(explosionSettleDelay);
            yield return chains.Wait(chain);

            HoldColumns(center.x, SuperBombReach, hold: false);
        }

        // Dalga ilerlerken başka bir eşleşmenin refill'i, geçilmiş hücrelere taş indirmesin.
        private void HoldColumns(int center, int reach, bool hold)
        {
            int last = Mathf.Min(BoardDefinition.VisibleWidth - 1, center + reach);

            for (int x = Mathf.Max(0, center - reach); x <= last; x++)
            {
                if (hold) refill.HoldColumn(x);
                else refill.ReleaseColumn(x);
            }
        }

        // Yalnızca halkanın çerçevesi; içi önceki turlarda temizlendi.
        private void ClearSquareRing(Vector2Int center, int ring, SpecialChain.ChainContext chain, Vector2 blastCenter)
        {
            for (int x = -ring; x <= ring; x++)
            {
                for (int y = -ring; y <= ring; y++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != ring) continue;

                    chains.ClearCell(center + new Vector2Int(x, y), chain, blastCenter);
                }
            }
        }

        private IEnumerator DoubleRocket(Potion host, Potion guest)
        {
            BeginMerge(host, guest);
            host.MergeRockets(doubleRocketDelay);
            effects.PlayDoubleRocketMerge(doubleRocketDelay);

            ParticleSystem glow = effects.SpawnBoardVfx(
                effects.DoubleRocketParticles, geometry.CellToFront(host.Cell), Quaternion.identity);

            yield return new WaitForSeconds(doubleRocketDelay);

            effects.StopBoardVfx(glow);

            // Tek efekt, tek ses, tek puan: artının iki kolu da aynı merkezden çıkıyor.
            Vector2Int center = EndMerge(host, guest);

            effects.PlayExplosion();
            effects.Shake(0.8f);
            effects.SpawnBoardVfx(effects.CrossFireParticles, geometry.CellToFront(center), Quaternion.identity);
            chains.AddSpecialPoints();

            SpecialChain.ChainContext chain = new();
            chains.SweepLine(center, vertical: false, chain);
            chains.SweepLine(center, vertical: true, chain);

            yield return chains.Wait(chain);
        }

        private IEnumerator RocketVolley(Potion host, Potion guest)
        {
            BeginMerge(host, guest);
            host.LoadVolley(volleyDelay);
            effects.PlayDoubleRocketMerge(volleyDelay);

            ParticleSystem glow = effects.SpawnBoardVfx(
                effects.DoubleRocketParticles, geometry.CellToFront(host.Cell), Quaternion.identity);

            yield return new WaitForSeconds(volleyDelay);

            effects.StopBoardVfx(glow);

            Vector2Int center = EndMerge(host, guest);

            effects.PlayExplosion();
            effects.Shake(1.4f);
            effects.SpawnBoardVfx(effects.VolleyParticles, geometry.CellToFront(center), Quaternion.identity);
            chains.AddSpecialPoints();

            SpecialChain.ChainContext chain = new() { lastBlastTime = Time.time };

            // Orta şerit önce: ısı dalgasını o çizer.
            foreach (int lane in new[] { 0, 1, -1 })
            {
                Vector2Int row = center + Vector2Int.up * lane;
                Vector2Int column = center + Vector2Int.right * lane;

                if (BoardDefinition.IsPlayable(row)) chains.SweepLine(row, vertical: false, chain);
                if (BoardDefinition.IsPlayable(column)) chains.SweepLine(column, vertical: true, chain);
            }

            yield return chains.Wait(chain);
        }

        private IEnumerator LaunchTrio(Potion host, Potion guest) =>
            LaunchPropellers(host, guest, PropellerCargo.None, PropellerTrio);

        private IEnumerator CarryToTarget(Potion host, Potion guest, PropellerCargo cargo) =>
            LaunchPropellers(host, guest, cargo, 1);

        private IEnumerator LaunchPropellers(Potion host, Potion guest, PropellerCargo cargo, int count)
        {
            SpecialChain.ChainContext chain = new();

            chains.LaunchPropellers(EndMerge(host, guest), cargo, count, chain);

            yield return chains.Wait(chain);
        }

        private IEnumerator StrikeColor(Potion ball, PotionType color)
        {
            SpecialChain.ChainContext chain = new();

            lightBall.Strike(ball, color, gift: null, chain);

            yield return chains.Wait(chain);
        }

        private IEnumerator ArmColor(Potion ball, Potion guest)
        {
            PotionType gift = guest.PotionType;
            SpecialChain.ChainContext chain = new();

            chains.Consume(guest);
            effects.SpawnSpecialParticle(ball);
            lightBall.Strike(ball, lightBall.MostCommonColor(), gift, chain);

            yield return chains.Wait(chain);
        }

        private IEnumerator ClearBoard(Potion host, Potion guest)
        {
            BeginMerge(host, guest);
            host.ChargeLightBall();
            effects.PlayLightBallCharge();
            effects.SpawnSuperBombParticle(host);

            yield return new WaitForSeconds(boardClearCharge);

            Vector2Int center = EndMerge(host, guest);
            Vector2 centerWorld = geometry.CellToWorld(center);

            effects.PlayExplosion();
            effects.Shake(1.8f);
            effects.SpawnBoardVfx(effects.BoardClearParticles, geometry.CellToFront(center), Quaternion.identity);
            chains.AddSpecialPoints();

            SpecialChain.ChainContext chain = new();
            float farthest = new Vector2(BoardDefinition.VisibleWidth, BoardDefinition.VisibleHeight).magnitude;
            float cleared = -1f;
            HoldColumns(center.x, BoardDefinition.VisibleWidth, hold: true);

            // Dalga merkezden dışa doğru yuvarlak ilerler.
            for (float front = 0f; cleared < farthest; front += boardClearSpeed / geometry.CellSize * Time.deltaTime)
            {
                ClearBand(center, cleared, front, chain, centerWorld);
                cleared = front;

                yield return null;
            }

            yield return new WaitForSeconds(explosionSettleDelay);
            yield return chains.Wait(chain);

            HoldColumns(center.x, BoardDefinition.VisibleWidth, hold: false);
        }

        // Merkeze uzaklığı (hücre) from ile to arasında kalan taşlar.
        private void ClearBand(Vector2Int center, float from, float to, SpecialChain.ChainContext chain, Vector2 blastCenter)
        {
            for (int x = 0; x < BoardDefinition.VisibleWidth; x++)
            {
                for (int y = 0; y < BoardDefinition.VisibleHeight; y++)
                {
                    Vector2Int cell = new(x, y);
                    float distance = (cell - center).magnitude;

                    if (distance > from && distance <= to) chains.ClearCell(cell, chain, blastCenter);
                }
            }
        }
    }
}
