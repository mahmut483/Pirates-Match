using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Match3.Gameplay.Potions;
using Match3.Gameplay.Session;
using Match3.Gameplay.Strikes;
using Match3.Levels;

namespace Match3.Gameplay.Board
{
    // Tahtanın orkestratörü: kurulum, takas → eşleşme → temizleme → refill → cascade
    // akışı, özel vuruşların başlatılması ve giriş kapıları. Grid, eşleşme bulma,
    // efektler, refill, zincirler, birleşmeler ve sinematikler kendi sınıflarında.
    //
    // Takas KUYRUĞA ALINMAZ: her geçerli komut kendi çözümlemesini hemen başlatır,
    // refill veya cascade sürerken bile. Eşzamanlı çözümlemeler birbirini bozmaz,
    // çünkü tahtayı değiştiren bölümler ilk yield'den önce biter ve her zincir
    // kendi ChainContext'ini taşır.
    public class PotionBoard : MonoBehaviour
    {
        private int width => BoardDefinition.VisibleWidth;
        private int height => BoardDefinition.TotalHeight;

        private BoardGeometry geometry;
        private BoardEffects effects;
        private BoardRefill refill;
        private SpecialChain specialChain;
        private SpecialCombos specialCombos;
        private PropellerSquad propellers;
        private LightBallStrike lightBall;
        private StrikePresentation strikes;
        private BoardGrid grid;
        private MatchFinder matchFinder;

        // Tab bar'daki özel vuruşlar. Seçim ve desen hesabı orada; burası yalnızca
        // verilen hücreleri temizliyor.
        [SerializeField] private SpecialStrikes specialStrikes;

        // UI paneli açıkken tahta dokunuş almaz. GameBoardUI açar ve kapatır.
        public bool InputLocked { get; set; }

        [Tooltip("Normal eşleşme kırıldıktan sonra düşüş başlamadan önceki kısa bekleme.")]
        [SerializeField, Min(0f)] private float matchSettleDelay = 0.12f;

        [Tooltip("Cascade'de taş, iniş yaylanması bittikten bu kadar sonra eşleşir.")]
        [SerializeField, Min(0f)] private float cascadeMatchDelay = 0.06f;

        [Tooltip("Süper eşleşmede taşların korunan taşın üstüne kayma süresi.")]
        [SerializeField, Min(0f)] private float superMatchMergeDuration = 0.17f;

        // Puanlama: her eşleşme/patlama olayı anında puan verir (cascade dahil).
        [SerializeField] private int matchPoints = 10;
        [SerializeField] private int superMatchPoints = 15;

        // Tahtanın görsel tilemap'inin yükleneceği Grid objesi.
        [SerializeField] private Transform boardGrid;

        // Tahta şeklinden maske üretir; tahta dışı ve kapalı hücreler gizlenir.
        [SerializeField] private BoardMask boardMask;

        // Zemini ve çerçeveyi layout'tan çizer. Boş bırakılırsa level'ın tilemap'i kullanılır.
        [SerializeField] private BoardFrame boardFrame;

        [Header("Cannon Strike Presentation")]
        [Tooltip("Grid ve Potions'un ortak root'u. Yalnızca Cannon sinematiğinde hareket eder.")]
        [SerializeField] private Transform boardPresentation;

        // Bir vuruş (sinematik + zincir + refill) sürerken yeni vuruş ve dokunuş kabul edilmez.
        private bool isStrikeActive;

        // Kırılmakta ya da birleşmekte olan grup sayısı, tüm cascade'ler için ortak:
        // tahtada iş sürerken hiçbir hamle bitmiş sayılmaz.
        private int resolvingGroups;

        // Kabul edilmiş ama henüz düşülmemiş hamleler. Hamle, kendi akışı bitince düşer;
        // o sırada yapılan takaslar kalan hamleyi aşamaz.
        private int openMoves;

        private bool HasMoveLeft => openMoves < GameManager.Instance.MovesLeft;

        public bool IsCannonPresentationActive => strikes.IsCannonCinematic;

        public event System.Action CannonStrikeFinished
        {
            add => strikes.CannonStrikeFinished += value;
            remove => strikes.CannonStrikeFinished -= value;
        }

        // Yardımcı bileşenler aynı objede; grid Start'ta kurulduğu için bağlama orada.
        private void Awake()
        {
            effects = GetComponent<BoardEffects>();
            effects.Initialize(boardPresentation);
            geometry = new BoardGeometry(BoardDefinition.CellSize, boardPresentation);
            refill = GetComponent<BoardRefill>();
            specialChain = GetComponent<SpecialChain>();
            specialCombos = GetComponent<SpecialCombos>();
            propellers = GetComponent<PropellerSquad>();
            lightBall = GetComponent<LightBallStrike>();
            strikes = GetComponent<StrikePresentation>();
        }

        // Level layout'u doğrular; geçersizse tahta kurulmaz ve bileşen kapanır.
        private void Start()
        {
            LevelData activeLevel = GameManager.Instance != null
                ? GameManager.Instance.ActiveLevel
                : null;
            string validationError = BoardDefinition.GetLayoutValidationError(
                activeLevel != null ? activeLevel.arrayLayout : null);

            if (validationError != null)
            {
                Debug.LogError($"PotionBoard cannot initialize: {validationError}", this);
                enabled = false;
                return;
            }

            InitializeBoard();
        }

        // BoardInput bu kapıya bakar; true ise tahta yeni dokunuş kabul eder.
        public bool AcceptsInput =>
            !(strikes.IsCannonCinematic && !strikes.IsAwaitingTarget) && !isStrikeActive && !InputLocked;

        public bool IsAwaitingCannonTarget => strikes.IsAwaitingTarget;

        public Potion PotionAt(Vector2Int cell) => grid.PotionAt(cell);

        // Komşu, duran ve hâlâ kendi hücresinde iki taşı takas eder. Özel vuruş
        // seçiliyken takas yok. false: girdi sessizce yok sayıldı (kuyruğa alınmaz).
        public bool TrySwap(Potion current, Potion target)
        {
            if (!IsAdjacent(current, target)) return false;
            if (specialStrikes != null && specialStrikes.IsArmed) return false;
            if (!HasMoveLeft || !CanSwapNow(current, target)) return false;

            current.SetSelectedVisual(false);
            BeginSwap(current, target);

            return true;
        }

        // Bırakılan dokunuş. Taş hâlâ tahtada değilse (roket ateşlendiğinde hücresi
        // hemen boşalır ama collider'ı dokunuş almaya devam eder) hiçbir şey olmaz.
        // Özel vuruş seçiliyse dokunuş ona gider; yoksa özel taş patlar — refill/
        // cascade sürerken de.
        public void TryTap(Potion tapped)
        {
            if (tapped == null || grid.PotionAt(new Vector2Int(tapped.XIndex, tapped.YIndex)) != tapped) return;
            if (tapped.IsMerging) return;

            bool usedStrike = specialStrikes != null && specialStrikes.TryUseOn(tapped);

            if (!usedStrike && tapped.PotionType.IsSpecial() && HasMoveLeft) StartCoroutine(TapDetonate(tapped));
        }

        // Dokunarak patlatma. Takasla aynı akış: zincir, refill ve cascade tamamen
        // bitene kadar sürer, sonunda bir hamle düşer.
        private IEnumerator TapDetonate(Potion special)
        {
            openMoves++;

            yield return specialChain.ExplodeChain(special);
            yield return RefillAndCascade();
            yield return SpendMove();
        }

        // Hamleyi düşer. Havadaki çekiç ya da bomba son hedefi toplayabilir; kaybetme
        // kararı onu bekler.
        private IEnumerator SpendMove()
        {
            while (isStrikeActive) yield return null;

            openMoves--;
            GameManager.Instance.ProcessTurn();
        }

        // Tahtayı aktif level'ın layout'undan kurar ve ilk taşları üretir.
        private void InitializeBoard()
        {
            // Tahta şekli aktif level'ın ArrayLayout'undan okunur.
            ArrayLayout levelLayout = GameManager.Instance.ActiveLevel.arrayLayout;

            grid = new BoardGrid(levelLayout);
            matchFinder = new MatchFinder(grid);

            // Maske tahtanın şeklinden üretilir; elle yerleştirilmiş çerçeveler yalnızca
            // dikdörtgen tahtalarda doğruydu.
            float cornerRadius = boardFrame != null ? boardFrame.CornerRadius : 0f;
            if (boardMask != null) boardMask.Build(levelLayout, geometry, boardPresentation, cornerRadius);

            // Çerçeve varsa eski tilemap gizli kalır; sahnede de kapalı durur.
            if (boardGrid != null) boardGrid.gameObject.SetActive(boardFrame == null);

            if (boardFrame != null)
            {
                boardFrame.Build(levelLayout, geometry, boardPresentation);
            }
            else
            {
                LoadBoardTilemap();
            }

            refill.Initialize(grid, geometry);
            specialChain.Initialize(grid, geometry, effects, propellers, lightBall, ReturnPotionToPool);
            specialCombos.Initialize(geometry, effects, refill, specialChain, lightBall);
            propellers.Initialize(grid, geometry, effects, specialChain, landed: refill.StartRefill);
            lightBall.Initialize(grid, geometry, effects, specialChain);
            strikes.Initialize(grid, geometry, specialChain, effects, boardPresentation);
            refill.CreateInitialPotions();
        }

        // Aktif level'ın tilemap prefab'ını Grid altına kurar (yalnızca görsel).
        // Level'da prefab tanımlı değilse sahnedeki mevcut tilemap olduğu gibi kalır.
        private void LoadBoardTilemap()
        {
            GameObject tilemapPrefab = GameManager.Instance.ActiveLevel.boardTilemapPrefab;

            if (tilemapPrefab == null || boardGrid == null)
            {
                return;
            }

            // Sahnede duran eski tahta görselini kaldır.
            for (int i = boardGrid.childCount - 1; i >= 0; i--)
            {
                GameObject oldTilemap = boardGrid.GetChild(i).gameObject;
                oldTilemap.SetActive(false);
                Destroy(oldTilemap);
            }

            GameObject newTilemap = Instantiate(tilemapPrefab, boardGrid);
            newTilemap.transform.localPosition = tilemapPrefab.transform.localPosition;
            newTilemap.transform.localRotation = tilemapPrefab.transform.localRotation;
            newTilemap.transform.localScale = tilemapPrefab.transform.localScale;
        }

        // Eşleşmeleri çözer ve tahta durulana kadar yenilerini kovalar. Gruplar birbirini
        // beklemez: biri kırılırken diğer sütunlar düşmeyi ve eşleşmeyi sürdürür. Havada
        // pervane varken tahta durulmuş sayılmaz; o da taş kıracak.
        private IEnumerator Cascade(List<MatchResult> matchGroups)
        {
            // Her karede sorulan soru yeni bir delegate üretmesin.
            System.Predicate<Potion> isReady = HasSettled;

            while (true)
            {
                if (matchGroups != null)
                {
                    foreach (MatchResult matchGroup in matchGroups) StartCoroutine(ResolveGroup(matchGroup));
                }

                yield return null;

                matchGroups = null;

                if (matchFinder.HasAnyMatch(isReady))
                {
                    matchGroups = FindReadyMatches();
                }
                else if (resolvingGroups == 0 && !propellers.IsFlying &&
                         !grid.AnyVisiblePotionMoving() && !matchFinder.HasAnyMatch())
                {
                    yield break;
                }
            }
        }

        // Tek grup: taşları ayır, kır ya da birleştir, sonra sütunlarını doldur.
        private IEnumerator ResolveGroup(MatchResult matchGroup)
        {
            resolvingGroups++;

            // Kırılmakta olan taş sayısı. Taşın aktif olup olmadığına bakılmaz: havuza
            // dönen taş başka bir refill ile hemen yeniden aktif olabilir.
            SpecialChain.ChainContext pending = new();
            List<int> columns = new();

            if (matchGroup.IsSuperMatch)
            {
                effects.PlaySuperMatch();
                GameManager.Instance.AddPoints(superMatchPoints);
            }
            else
            {
                effects.PlayMatch();
                GameManager.Instance.AddPoints(matchPoints);
            }

            Potion survivor = matchGroup.IsSuperMatch ? matchGroup.ProtectedPotion : null;

            if (survivor != null) survivor.SetMerging(true);

            foreach (Potion item in matchGroup.ConnectedPotions)
            {
                if (item == null || item == survivor) continue;

                Vector2Int cell = new(item.XIndex, item.YIndex);

                // Aynı turda başka bir grup bu taşı zaten aldı.
                if (grid.PotionAt(cell) != item) continue;

                grid.Clear(cell);
                refill.HoldColumn(cell.x);
                columns.Add(cell.x);
                pending.running++;

                StartCoroutine(survivor != null
                    ? MergeThenRelease(item, survivor, pending)
                    : ShrinkThenBreak(item, pending));
            }

            if (survivor != null)
            {
                pending.running++;
                StartCoroutine(TurnIntoSpecial(survivor, matchGroup, pending));
            }

            yield return new WaitUntil(() => pending.running == 0);

            foreach (int column in columns) refill.ReleaseColumn(column);

            refill.StartRefill();
            resolvingGroups--;
        }

        // Bütün taşları oturmuş ve dörtlü/beşliye büyüme ihtimali kalmamış gruplar.
        private List<MatchResult> FindReadyMatches()
        {
            List<MatchResult> matches = matchFinder.FindAll();

            matches.RemoveAll(match =>
                !match.ConnectedPotions.TrueForAll(HasSettled) || match.ConnectedPotions.Exists(HasFallingTwin));

            return matches;
        }

        // İniş yaylanması bitmeden kırılan taş, tahtaya hiç inmemiş gibi görünür.
        private bool HasSettled(Potion potion) => Time.time - potion.SettledAt >= cascadeMatchDelay;

        // Aynı renkten bir komşusu hâlâ düşen grup bekletilir; üçlü olarak erken
        // kırılsaydı dörtlü ve beşliler (özel taşlar) hiç oluşamazdı.
        private bool HasFallingTwin(Potion potion)
        {
            Vector2Int cell = new(potion.XIndex, potion.YIndex);

            return IsFallingTwin(potion, cell + Vector2Int.up)
                || IsFallingTwin(potion, cell + Vector2Int.down)
                || IsFallingTwin(potion, cell + Vector2Int.left)
                || IsFallingTwin(potion, cell + Vector2Int.right);
        }

        private bool IsFallingTwin(Potion potion, Vector2Int cell)
        {
            if (!BoardDefinition.IsPlayable(cell)) return false;

            Potion neighbour = grid.PotionAt(cell);

            return neighbour != null && neighbour.IsMoving && !neighbour.IsMerging
                && neighbour.PotionType == potion.PotionType;
        }

        // Özel vuruş: sinematik oynar, zincir biter, sonra tahta dolar. false dönmesi
        // UI'ın hakkı düşürmemesi ve seçimin açık kalması gerektiği anlamına gelir.
        public bool TryRunStrike(
            StrikeKind kind,
            Vector2Int origin,
            IEnumerable<Vector2Int> cells,
            Transform strikeSource = null)
        {
            if (kind != StrikeKind.Cannon && (strikes.IsCannonCinematic || isStrikeActive)) return false;

            switch (kind)
            {
                case StrikeKind.Cannon:
                    if (!strikes.CanFireCannon) return false;
                    StartCoroutine(RunStrike(strikes.FireCannon(origin)));
                    return true;

                case StrikeKind.Hammer:
                    if (cells == null || !strikes.HasHammer) return false;
                    StartCoroutine(RunStrike(strikes.PlayHammer(origin, cells, strikeSource)));
                    return true;

                case StrikeKind.Bomb:
                    if (!strikes.HasBomb) return false;
                    StartCoroutine(RunStrike(strikes.PlayBomb(origin, strikeSource)));
                    return true;
            }

            return false;
        }

        // Sinematik + zincir bitince tahta dolar; kilit ne olursa olsun bırakılır.
        private IEnumerator RunStrike(IEnumerator presentation)
        {
            isStrikeActive = true;

            try
            {
                yield return presentation;
                yield return RefillAndCascade();
            }
            finally
            {
                isStrikeActive = false;
            }
        }

        // Cannon butonu: board sinematik duruşa kayar, tek dokunuşla hedef satır beklenir.
        public bool TryBeginCannonAim()
        {
            if (isStrikeActive) return false;

            return strikes.TryBeginCannonAim();
        }

        // Hedef seçilmeden Cannon'a tekrar basmak nişanı iptal eder.
        public bool TryCancelCannonAim()
        {
            return strikes.TryCancelCannonAim();
        }

        // Patlama bittikten sonraki ortak kuyruk: boşalan hücreleri doldur,
        // yeni oluşan eşleşmeleri cascade et, tahtayı Idle'a bırak.
        private IEnumerator RefillAndCascade()
        {
            refill.StartRefill();

            yield return Cascade(null);
        }

        // Normal eşleşme: kısa küçülme, kırılma, efektin okunacağı kadar boşluk.
        private IEnumerator ShrinkThenBreak(Potion item, SpecialChain.ChainContext pending)
        {
            yield return item.ShrinkOut();

            effects.SpawnDestroyParticle(item);
            ReturnPotionToPool(item);

            if (matchSettleDelay > 0f) yield return new WaitForSeconds(matchSettleDelay);

            pending.running--;
        }

        // Süper eşleşme: taş hayatta kalanın üstüne kayar ve havuza döner.
        private IEnumerator MergeThenRelease(Potion item, Potion survivor, SpecialChain.ChainContext pending)
        {
            effects.SpawnMergeStreak(item, survivor.transform.position - item.transform.position);
            item.MergeInto(survivor.transform, superMatchMergeDuration);

            yield return new WaitUntil(() => !item.IsMoving);

            ReturnPotionToPool(item);
            pending.running--;
        }

        // Taşlar üst üste binince korunan taş, şeklin verdiği özel taşa dönüşür. Uzun yatay
        // eşleşme yatay roket (satır), uzun dikey eşleşme dikey roket (sütun) verir.
        private IEnumerator TurnIntoSpecial(Potion survivor, MatchResult matchGroup, SpecialChain.ChainContext pending)
        {
            yield return new WaitForSeconds(superMatchMergeDuration);

            survivor.BecomeSpecial(matchGroup.Reward.Value, vertical: matchGroup.Direction == MatchDirection.LongVertical);

            effects.SpawnSpecialParticle(survivor);
            survivor.PlayAppear();
            survivor.SetMerging(false);

            pending.running--;
        }

        // Temizlenen taş hedeflere sayılır (özel taş ayrıca kendi hedefine) ve havuza döner.
        private void ReturnPotionToPool(Potion item)
        {
            PotionType clearedType = item.PotionType;

            refill.Release(item);   // ClearSpecial tipi orijinaline döndürür

            GameManager.Instance.RegisterClearedPotion(item.PotionType);

            if (clearedType != item.PotionType)
            {
                GameManager.Instance.RegisterClearedPotion(clearedType);
            }
        }

        // Takas yalnızca iki taş da DURUYORSA ve ikisi de hâlâ kendi hücresindeyse
        // kabul edilir. Düşen ya da temizlenmekte olan bir taşa takas yapılamaz;
        // öyle bir girdi kuyruğa alınmaz, sessizce yok sayılır.
        private bool CanSwapNow(Potion currentPotion, Potion targetPotion)
        {
            if (currentPotion == null || targetPotion == null) return false;
            if (currentPotion.IsMoving || targetPotion.IsMoving) return false;

            return IsOnBoard(currentPotion) && IsOnBoard(targetPotion);
        }

        private bool IsOnBoard(Potion potion)
        {
            return grid.PotionAt(new Vector2Int(potion.XIndex, potion.YIndex)) == potion;
        }

        // Takası uygular ve çözümlemeyi başlatır (testler de buradan girer).
        private void BeginSwap(Potion currentPotion, Potion targetPotion)
        {
            openMoves++;
            DoSwap(currentPotion, targetPotion);

            StartCoroutine(ProcessMatches(currentPotion, targetPotion));
        }

        // Grid'de ve dünyada takas. İki özel taş birleşiyorsa ikisi de ev sahibinin hücresine
        // gider: patlama ve uçan parçalar hücre merkezinden çıkar, ortada buluşsalar yarım
        // hücre zıplardı.
        private void DoSwap(Potion moved, Potion other)
        {
            grid.Swap(moved, other);

            // Grid, taşların tek doğruluk kaynağıdır: takas düşüş sırasında başlasa bile
            // ara transform konumları değil, yeni hücre merkezleri hedeflenir.
            Vector2 movedTarget = geometry.CellToWorld(moved.Cell);
            Vector2 otherTarget = geometry.CellToWorld(other.Cell);

            if (SpecialCombos.Meet(moved, other))
            {
                movedTarget = otherTarget = geometry.CellToWorld(SpecialCombos.HostOf(moved, other).Cell);
            }

            moved.MoveToTarget(movedTarget);
            other.MoveToTarget(otherTarget);
        }

        // Takas bitene kadar iki sütun doldurulmaz; yoksa altı boşalan taş yarı yolda
        // takası bırakıp düşer ve diğeriyle üst üste binerdi. Bekleyen refill hemen
        // ardından gelir; taşlar onunla inerse inişleri de beklenir.
        private IEnumerator WaitForSwap(Potion first, Potion second)
        {
            int firstColumn = first.XIndex;
            int secondColumn = second.XIndex;

            refill.HoldColumn(firstColumn);
            refill.HoldColumn(secondColumn);

            yield return new WaitUntil(() => !first.IsMoving && !second.IsMoving);

            refill.ReleaseColumn(firstColumn);
            refill.ReleaseColumn(secondColumn);
            refill.StartRefill();

            while (first.IsMoving || second.IsMoving) yield return null;
        }

        // Takas yerleşince: iki taştan biri özelse ilgili zincir, değilse takasın
        // eşleşmeleri; eşleşme yoksa geri takas ve hamle harcanmaz. Sonunda bir hamle düşer.
        private IEnumerator ProcessMatches(Potion _currentPotion, Potion _targetPotion)
        {
            int currentVersion = _currentPotion.PoolVersion;
            int targetVersion = _targetPotion.PoolVersion;
            PotionType currentType = _currentPotion.PotionType;
            PotionType targetType = _targetPotion.PotionType;

            yield return WaitForSwap(_currentPotion, _targetPotion);

            // Süren başka bir cascade ya da patlama, iner inmez taşlardan birini almış
            // olabilir (havuza döndü ya da özel taşa dönüştü). Takas işini görmüştür:
            // geri alınmaz, o taş yeniden kullanılmaz.
            if (_currentPotion.PoolVersion != currentVersion || _targetPotion.PoolVersion != targetVersion ||
                _currentPotion.PotionType != currentType || _targetPotion.PotionType != targetType ||
                !IsOnBoard(_currentPotion) || !IsOnBoard(_targetPotion))
            {
                yield return RefillAndCascade();
                yield return SpendMove();
                yield break;
            }

            // Özel taş varsa onun işi: patlama, refill ve cascade tamamen biter; normal
            // eşleşme ve geri takas çalışmaz.
            IEnumerator specialResolution = specialCombos.Resolve(_currentPotion, _targetPotion);

            if (specialResolution != null)
            {
                yield return specialResolution;
                yield return RefillAndCascade();
            }
            else
            {
                // Takasın geçerliliğine YALNIZCA takas edilen iki taş karar verir ve
                // ilk temizleme de yalnızca onların gruplarını alır. Tahta geneli tarama
                // burada YANLIŞ: takas kendi iki taşı yerleşir yerleşmez çözülüyor, o
                // anda başka bir sütunda süren cascade'in henüz almadığı bir eşleşme
                // durabilir. Onu burada kapmak refill bitmeden birleşme başlatıyordu.
                // O eşleşme cascade'in işi, tahta durunca kendisi alacak.
                List<MatchResult> matchGroups = matchFinder.FindAround(_currentPotion, _targetPotion);

                if (matchGroups.Count == 0)
                {
                    openMoves--;

                    // Beklerken altları boşalıp ayrı hücrelere indilerse geri alınacak
                    // bir takas kalmamıştır.
                    if (!IsAdjacent(_currentPotion, _targetPotion))
                    {
                        yield return Cascade(null);
                        yield break;
                    }

                    // Geçersiz takas: geri al, hamle harcanmaz.
                    DoSwap(_currentPotion, _targetPotion);

                    yield return WaitForSwap(_currentPotion, _targetPotion);

                    // Takas sırasında bekletilen refill yeni eşleşme kurmuş olabilir.
                    yield return Cascade(null);
                    yield break;
                }

                yield return Cascade(matchGroups);
            }

            yield return SpendMove();
        }

        // Yatay ya da dikey komşu mu?
        private bool IsAdjacent(Potion _currentPotion, Potion _targetPotion)
        {
            return Mathf.Abs(_currentPotion.XIndex - _targetPotion.XIndex) + Mathf.Abs(_currentPotion.YIndex - _targetPotion.YIndex) == 1;
        }

    }
}
