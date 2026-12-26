using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Match3.Gameplay.Potions;
using Match3.Gameplay.Session;
using Match3.Shared;

namespace Match3.Gameplay.Board
{
    // Havadaki pervaneler: hedef seçimi, uçuş yolu, varış. Uçuş tahtayı bekletmez; taşlar
    // o sırada düşer ve eşleşir. Hedefi başka biri kırarsa pervane havada yenisine döner.
    public sealed class PropellerSquad : MonoBehaviour
    {
        [SerializeField] private PropellerFlyer flyerPrefab;

        [Tooltip("Havalanıp asılı kalma süresi. PropellerTakeOff klibi buna sığdırılır.")]
        [SerializeField, Min(0f)] private float hoverDuration = 0.55f;

        [Tooltip("Asılı kalırken hedefin tersine kayma mesafesi (birim).")]
        [SerializeField, Min(0f)] private float hoverDrift = 0.45f;

        [Tooltip("Hedefe uçuşun en kısa süresi. PropellerDive klibi uçuşa sığdırılır.")]
        [SerializeField, Min(0.05f)] private float minFlightDuration = 0.38f;

        [Tooltip("Hedef uzaklaştıkça uçuşa eklenen süre (sn/birim).")]
        [SerializeField, Min(0f)] private float flightTimePerUnit = 0.05f;

        [Tooltip("Uçuş yolunun yana açılması; yolun uzunluğuna oranı.")]
        [SerializeField, Range(0f, 1f)] private float flightArc = 0.28f;

        [Tooltip("Uçuşta alınan yolun zamana göre oranı.")]
        [SerializeField] private AnimationCurve flightProgress = new(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2.2f, 2.2f));

        [Tooltip("Hedef kırıldıktan sonra düşüş başlamadan önceki bekleme.")]
        [SerializeField, Min(0f)] private float hitSettleDelay = 0.24f;

        // Hedef puanı: toplanması gereken taş diğerlerinden bu kadar değerlidir.
        private const int WantedScore = 4;

        private BoardGrid grid;
        private BoardGeometry geometry;
        private BoardEffects effects;
        private SpecialChain chains;
        private BoardRefill refill;
        private ComponentPool<PropellerFlyer> flyers;

        // İki pervane aynı taşa uçmasın.
        private readonly HashSet<Potion> reserved = new();
        private readonly List<Potion> candidates = new();
        private int inFlight;

        public bool IsFlying => inFlight > 0;

        public void Initialize(BoardGrid grid, BoardGeometry geometry, BoardEffects effects, BoardRefill refill, SpecialChain chains)
        {
            this.grid = grid;
            this.geometry = geometry;
            this.effects = effects;
            this.chains = chains;
            this.refill = refill;

            // İki pervane birleşince üçü aynı karede havalanır.
            flyers = new ComponentPool<PropellerFlyer>(flyerPrefab, effects.BoardRoot, 3,
                flyer => effects.SetParticleSimulationOnBoard(flyer.gameObject));
        }

        // Birden fazlası havalanırken eşit açılarla etrafa dağılır.
        public void Launch(Vector2Int origin, PropellerCargo cargo, int count)
        {
            float spread = Random.Range(0f, 360f);

            for (int i = 0; i < count; i++)
            {
                Vector2? heading = count > 1
                    ? (Vector2)(Quaternion.Euler(0f, 0f, spread + 360f * i / count) * Vector3.up)
                    : null;

                inFlight++;
                StartCoroutine(Fly(origin, cargo, heading));
            }
        }

        private IEnumerator Fly(Vector2Int origin, PropellerCargo cargo, Vector2? heading)
        {
            PropellerFlyer flyer = flyers.Get();
            Vector3 start = geometry.CellToFront(origin);
            Potion target = Reserve(origin, cargo);

            flyer.TakeOff(start, cargo, hoverDuration);

            // Çok pervane kalkınca da hiçbiri tahtanın dışına savrulmaz.
            Vector3 hover = geometry.ClampToBoard(start + (Vector3)((heading ?? AwayFrom(start, target)) * hoverDrift));

            for (float elapsed = 0f; elapsed < hoverDuration;)
            {
                yield return null;
                elapsed += Time.deltaTime;

                flyer.transform.position = Vector3.Lerp(start, hover, Mathf.SmoothStep(0f, 1f, elapsed / hoverDuration));
            }

            // Hedef yolda kırılırsa pervane bulunduğu yerden yenisine yönelir. Tahta o an boşsa
            // yeni taşların inmesini bekler; inen de yoksa olduğu yerde patlar.
            while (true)
            {
                if (!IsTargetable(target)) target = Retarget(target, origin, cargo);

                if (target == null)
                {
                    if (!refill.IsWaiting && !grid.AnyVisiblePotionMoving()) break;

                    yield return null;
                    continue;
                }

                yield return FlyTo(flyer, target);

                // Temas ekranda bir kare görünsün; kırılma ondan sonra başlar.
                yield return null;

                if (IsTargetable(target)) break;
            }

            yield return Hit(flyer, target, cargo);

            reserved.Remove(target);
            refill.StartRefill();
            inFlight--;
        }

        // Hedef düşüyorsa onu izler; hedef kaybolursa yarıda biter.
        private IEnumerator FlyTo(PropellerFlyer flyer, Potion target)
        {
            Vector3 from = flyer.transform.position;
            Vector2 path = target.transform.position - from;
            float duration = minFlightDuration + path.magnitude * flightTimePerUnit;
            Vector3 side = Vector2.Perpendicular(path) * (flightArc * Mathf.Sign(path.x));

            flyer.Dive(duration);

            for (float elapsed = 0f; elapsed < duration && IsTargetable(target);)
            {
                yield return null;
                elapsed += Time.deltaTime;

                float t = flightProgress.Evaluate(Mathf.Clamp01(elapsed / duration));
                Vector3 to = target.transform.position;
                to.z = from.z;

                Vector3 bend = geometry.ClampToBoard(Vector3.Lerp(from, to, 0.35f) + side);
                flyer.transform.position = Vector3.Lerp(Vector3.Lerp(from, bend, t), Vector3.Lerp(bend, to, t), t);
            }
        }

        // Yük varsa hedefte o patlar, yoksa yalnızca hedef kırılır. Kırılma görülmeden üstteki
        // taş inmesin diye hedefin sütunu o sırada bekletilir.
        private IEnumerator Hit(PropellerFlyer flyer, Potion target, PropellerCargo cargo)
        {
            Vector3 position = flyer.transform.position;
            SpecialChain.ChainContext chain = new();
            int column = target != null ? target.XIndex : -1;

            if (column >= 0) refill.HoldColumn(column);

            flyer.Land();
            effects.SpawnBoardVfx(effects.PropellerHitParticles, position, Quaternion.identity);

            // Yük patlıyorsa onun kendi sesi var.
            if (target == null || cargo.Type is not (PotionType.Bomb or PotionType.Rocket)) effects.PlayPropellerHit();

            if (target != null)
            {
                Vector2Int cell = target.Cell;

                switch (cargo.Type)
                {
                    case PotionType.Bomb:
                        chains.BlastAround(cell, chain);
                        break;

                    case PotionType.Rocket:
                        chains.FireRocket(cell, cargo.Vertical, chain);
                        break;

                    default:
                        effects.Shake(0.35f);
                        chains.ClearCell(cell, chain, position);
                        break;
                }
            }

            yield return new WaitForSeconds(hitSettleDelay);
            yield return chains.Wait(chain);

            if (column >= 0) refill.ReleaseColumn(column);
        }

        private Potion Retarget(Potion lost, Vector2Int origin, PropellerCargo cargo)
        {
            reserved.Remove(lost);

            return Reserve(origin, cargo);
        }

        // En çok işe yarayan taş; eşitlerin arasından rastgele. Havalanırken çarpılan dört
        // komşu seçilmez. Uygun taş yoksa null.
        private Potion Reserve(Vector2Int origin, PropellerCargo cargo)
        {
            int best = 0;
            candidates.Clear();

            for (int x = 0; x < BoardDefinition.VisibleWidth; x++)
            {
                for (int y = 0; y < BoardDefinition.VisibleHeight; y++)
                {
                    Vector2Int cell = new(x, y);
                    Potion potion = grid.PotionAt(cell);

                    if (!IsTargetable(potion) || potion.PotionType.IsSpecial() || reserved.Contains(potion)) continue;
                    if (Mathf.Abs(x - origin.x) + Mathf.Abs(y - origin.y) <= 1) continue;

                    int score = Score(cell, cargo);

                    if (score < best) continue;
                    if (score > best) candidates.Clear();

                    best = score;
                    candidates.Add(potion);
                }
            }

            if (candidates.Count == 0) return null;

            Potion target = candidates[Random.Range(0, candidates.Count)];
            reserved.Add(target);

            return target;
        }

        // Hedefte patlayacak yükün alanındaki taşların toplam değeri.
        private int Score(Vector2Int cell, PropellerCargo cargo)
        {
            int score = 0;

            switch (cargo.Type)
            {
                case PotionType.Bomb:
                    for (int x = -1; x <= 1; x++)
                    {
                        for (int y = -1; y <= 1; y++) score += Value(cell + new Vector2Int(x, y));
                    }

                    return score;

                case PotionType.Rocket when cargo.Vertical:
                    for (int y = 0; y < BoardDefinition.VisibleHeight; y++) score += Value(new Vector2Int(cell.x, y));

                    return score;

                case PotionType.Rocket:
                    for (int x = 0; x < BoardDefinition.VisibleWidth; x++) score += Value(new Vector2Int(x, cell.y));

                    return score;

                default:
                    return Value(cell);
            }
        }

        private int Value(Vector2Int cell)
        {
            Potion potion = BoardDefinition.IsPlayable(cell) ? grid.PotionAt(cell) : null;

            if (potion == null) return 0;

            return GameManager.Instance.IsWanted(potion.PotionType) ? WantedScore : 1;
        }

        // Hâlâ tahtada, kilitsiz ve görünür mü? Kırılan taş hücresinden çıkar; havuzdan yeniden
        // doğduysa başka bir taştır ama yine kırılabilir bir hedeftir.
        private bool IsTargetable(Potion potion)
        {
            return grid.Contains(potion) && !potion.IsMerging
                && BoardDefinition.IsPlayable(potion.Cell) && geometry.HasEntered(potion.transform.position);
        }

        private static Vector2 AwayFrom(Vector3 start, Potion target)
        {
            return target != null ? ((Vector2)(start - target.transform.position)).normalized : Vector2.up;
        }
    }
}
