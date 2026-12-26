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

        // Artının şeritleri. Orta şerit önce: ısı dalgasını o çizer.
        private static readonly int[] CrossLanes = { 0 };
        private static readonly int[] VolleyLanes = { 0, 1, -1 };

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

        // Taşlardan yalnızca biri ışık topu: hangisi sürüklenirse sürüklensin top yerinde kalır,
        // özel taş onun içine girer. İki topta sürüklenen diğerine gider.
        public static bool JoinsLightBall(Potion moved, Potion other) =>
            Meet(moved, other) && (moved.PotionType == PotionType.LightBall) != (other.PotionType == PotionType.LightBall);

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
            (PotionType.Propeller, PotionType.Propeller) => LaunchPropellers(host, guest, PropellerCargo.None, PropellerTrio),
            (PotionType.Propeller, _) => LaunchPropellers(host, guest, PropellerCargo.Of(guest), 1),
            (_, PotionType.Propeller) => LaunchPropellers(host, guest, PropellerCargo.Of(host), 1),
            (PotionType.Bomb, PotionType.Bomb) => SuperBomb(host, guest),
            (PotionType.Rocket, PotionType.Rocket) => FireCross(host, guest, hasBomb: false),
            _ => FireCross(host, guest, hasBomb: true)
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
            effects.PlaySuperBomb();
            effects.Shake(1.6f);
            chains.AddSpecialPoints();

            SpecialChain.ChainContext chain = new();
            // Dalga ilerlerken başka bir eşleşmenin refill'i, geçilmiş hücrelere taş indirmesin.
            refill.HoldColumns(center.x, SuperBombReach);

            for (int ring = 0; ring <= SuperBombReach; ring++)
            {
                // Bekleme halkalar ARASINDA; son halkadan sonra fazladan duraklama olmasın.
                if (ring > 0) yield return new WaitForSeconds(superBombRingDelay);

                chains.ClearSquareRing(center, ring, chain, centerWorld);
            }

            yield return new WaitForSeconds(explosionSettleDelay);
            yield return chains.Wait(chain);

            refill.ReleaseColumns(center.x, SuperBombReach);
        }

        // İki roket artı biçiminde ateşlenir. Yanında bomba varsa artının her kolu üç şerittir.
        private IEnumerator FireCross(Potion host, Potion guest, bool hasBomb)
        {
            float delay = hasBomb ? volleyDelay : doubleRocketDelay;

            BeginMerge(host, guest);

            if (hasBomb) host.LoadVolley(delay);
            else host.MergeRockets(delay);

            effects.PlayRocketCharge(delay);

            ParticleSystem glow = effects.SpawnBoardVfx(
                effects.DoubleRocketParticles, geometry.CellToFront(host.Cell), Quaternion.identity);

            yield return new WaitForSeconds(delay);

            effects.StopBoardVfx(glow);

            // Tek efekt, tek ses, tek puan: bütün kollar aynı merkezden çıkıyor.
            Vector2Int center = EndMerge(host, guest);

            effects.PlayCrossFire();
            effects.Shake(hasBomb ? 1.4f : 0.8f);
            effects.SpawnBoardVfx(hasBomb ? effects.VolleyParticles : effects.CrossFireParticles,
                geometry.CellToFront(center), Quaternion.identity);
            chains.AddSpecialPoints();

            SpecialChain.ChainContext chain = new();
            if (hasBomb) chain.lastBlastTime = Time.time;

            foreach (int lane in hasBomb ? VolleyLanes : CrossLanes)
            {
                Vector2Int row = center + Vector2Int.up * lane;
                Vector2Int column = center + Vector2Int.right * lane;

                if (BoardDefinition.IsPlayable(row)) chains.SweepLine(row, vertical: false, chain);
                if (BoardDefinition.IsPlayable(column)) chains.SweepLine(column, vertical: true, chain);
            }

            yield return chains.Wait(chain);
        }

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
            effects.PlayBoardClearCharge(boardClearCharge);
            effects.SpawnSuperBombParticle(host);

            yield return new WaitForSeconds(boardClearCharge);

            Vector2Int center = EndMerge(host, guest);
            Vector2 centerWorld = geometry.CellToWorld(center);

            effects.PlayBoardClear();
            effects.Shake(1.8f);
            effects.SpawnBoardVfx(effects.BoardClearParticles, geometry.CellToFront(center), Quaternion.identity);
            chains.AddSpecialPoints();

            SpecialChain.ChainContext chain = new();
            float farthest = new Vector2(BoardDefinition.VisibleWidth, BoardDefinition.VisibleHeight).magnitude;
            float cleared = -1f;
            refill.HoldColumns(center.x, BoardDefinition.VisibleWidth);

            // Dalga merkezden dışa doğru yuvarlak ilerler.
            for (float front = 0f; cleared < farthest; front += boardClearSpeed / geometry.CellSize * Time.deltaTime)
            {
                ClearBand(center, cleared, front, chain, centerWorld);
                cleared = front;

                yield return null;
            }

            yield return new WaitForSeconds(explosionSettleDelay);
            yield return chains.Wait(chain);

            refill.ReleaseColumns(center.x, BoardDefinition.VisibleWidth);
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
