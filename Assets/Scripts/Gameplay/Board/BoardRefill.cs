using System.Collections.Generic;
using UnityEngine;
using Match3.Gameplay.Potions;

namespace Match3.Gameplay.Board
{
    // Taş üretimi ve havuz: ilk dolum, boşalan hücrelerin yukarıdan doldurulması,
    // temizlenen taşların havuza alınıp yeniden kullanılması.
    public sealed class BoardRefill : MonoBehaviour
    {
        [SerializeField] private GameObject[] potionPrefabs;
        [SerializeField] private GameObject potionParent;

        [SerializeField, Min(0f)] private float dropStaggerDelay = 0.05f;

        [Tooltip("Bir sütundaki düşüş başlangıçlarının toplamda bekleyebileceği en uzun süre.")]
        [SerializeField, Min(0f)] private float maxDropStagger = 1f;

        [Tooltip("Patlamayla boşalan hücre en az bu kadar boş kalır; o sırada başka bir eşleşme dolum başlatsa da.")]
        [SerializeField, Min(0f)] private float minOpenDuration = 0.12f;

        [Tooltip("Başta havuza konan yedek taş, renk başına. Tek rengi silen bir patlamadan sonra diğer renkler buradan gelir.")]
        [SerializeField, Min(0)] private int sparesPerColor = 4;

        private readonly List<GameObject> deactivePotionPool = new();
        private BoardGrid grid;
        private BoardGeometry geometry;
        private SpecialModelPool specialModels;

        public void Initialize(BoardGrid grid, BoardGeometry geometry, SpecialModelPool specialModels)
        {
            this.grid = grid;
            this.geometry = geometry;
            this.specialModels = specialModels;
        }

        // Her açık hücreye, o anda eşleşme oluşturmayacak rastgele bir renk koyar; havuza
        // yedek taş ekler.
        public void CreateInitialPotions()
        {
            for (int y = 0; y < BoardDefinition.TotalHeight; y++)
            {
                for (int x = 0; x < BoardDefinition.VisibleWidth; x++)
                {
                    Vector2Int cell = new(x, y);

                    if (!grid.IsUsable(cell)) continue;

                    int randomIndex = GetValidPotionPrefabIndex(x, y);

                    grid.Place(CreatePotion(potionPrefabs[randomIndex], geometry.CellToWorld(cell)), cell);
                }
            }

            foreach (GameObject prefab in potionPrefabs)
            {
                for (int i = 0; i < sparesPerColor; i++)
                {
                    Release(CreatePotion(prefab, geometry.CellToWorld(Vector2Int.zero)));
                }
            }
        }

        private Potion CreatePotion(GameObject prefab, Vector3 position)
        {
            Potion potion = Instantiate(prefab, position, Quaternion.identity, potionParent.transform).GetComponent<Potion>();
            potion.UseModels(specialModels);

            return potion;
        }

        // Temizlenen taş: özel görselleri sıfırlanır, kapatılır, havuza girer.
        // Hedef kaydı çağıranın işidir (ClearSpecial tipi orijinaline döndürür).
        public void Release(Potion potion)
        {
            potion.ClearSpecial();
            potion.gameObject.SetActive(false);

            if (!deactivePotionPool.Contains(potion.gameObject))
            {
                deactivePotionPool.Add(potion.gameObject);
            }
        }

        // Sütunda kırılan ya da birleşen taşlar var; bitene kadar sütun doldurulmaz.
        // Böylece her eşleşme kendi temposunda akar, başka bir eşleşmenin refill'i
        // hâlâ kırılan taşların yerini erken doldurmaz.
        private readonly int[] columnHolds = new int[BoardDefinition.VisibleWidth];

        public void HoldColumn(int x) => columnHolds[x]++;
        public void ReleaseColumn(int x) => columnHolds[x]--;

        // Merkezin iki yanında reach kadar sütun; tahta dışına taşan kısım atlanır.
        public void HoldColumns(int center, int reach) => AddHolds(center, reach, 1);
        public void ReleaseColumns(int center, int reach) => AddHolds(center, reach, -1);

        private void AddHolds(int center, int reach, int amount)
        {
            int last = Mathf.Min(BoardDefinition.VisibleWidth - 1, center + reach);

            for (int x = Mathf.Max(0, center - reach); x <= last; x++) columnHolds[x] += amount;
        }

        // Sütunda az önce bir taş patladı: boşluk görülmeden üstteki taşlar inmesin.
        private readonly float[] openUntil = new float[BoardDefinition.VisibleWidth];

        public void KeepOpen(int x) => openUntil[x] = Time.time + minOpenDuration;

        // Boşluğu görülsün diye ertelenmiş bir dolum var; tahta henüz durulmuş sayılmaz.
        public bool IsWaiting { get; private set; }

        private void Update()
        {
            if (IsWaiting) StartRefill();
        }

        // Her sütunda boş hücreleri alttan yukarı doldurur: önce üstteki taşlar iner,
        // inecek taş kalmayınca havuzdan yeni taş doğar. Aynı sütunun yeni taşları
        // birer hücre daha yukarıdan gelir ki uzun düşüşte üst üste binmesinler.
        public void StartRefill()
        {
            IsWaiting = false;

            for (int x = 0; x < BoardDefinition.VisibleWidth; x++)
            {
                if (columnHolds[x] > 0) continue;

                if (Time.time < openUntil[x])
                {
                    IsWaiting = true;
                    continue;
                }

                int dropOrder = 0;
                int spawnOrder = 0;

                for (int y = 0; y < BoardDefinition.TotalHeight; y++)
                {
                    if (!grid[x, y].IsUsable || grid[x, y].Potion != null) continue;

                    float startDelay = Mathf.Min(dropOrder * dropStaggerDelay, maxDropStagger);

                    if (RefillPotion(x, y, startDelay, spawnOrder)) spawnOrder++;

                    dropOrder++;
                }

                LinkFalling(x);
            }
        }

        // Havadaki taşların altındaki komşu bir takas ya da patlamayla değişmiş olabilir;
        // eskisini izleyen taş yenisinin içinden geçerdi.
        private void LinkFalling(int x)
        {
            Potion below = null;

            for (int y = 0; y < BoardDefinition.TotalHeight; y++)
            {
                Potion potion = grid[x, y].Potion;

                if (potion == null) continue;

                potion.SetFallBelow(below);
                below = potion;
            }
        }

        // Mevcut hücrede üçlü ya da 2x2 kare oluşturmayacak prefablardan rastgele biri.
        private int GetValidPotionPrefabIndex(int x, int y)
        {
            List<int> validIndexes = new();

            for (int i = 0; i < potionPrefabs.Length; i++)
            {
                Potion prefabPotion = potionPrefabs[i].GetComponent<Potion>();

                if (prefabPotion == null) continue;

                if (!WouldCreateInitialMatch(x, y, prefabPotion.PotionType)) validIndexes.Add(i);
            }

            if (validIndexes.Count == 0) return Random.Range(0, potionPrefabs.Length);

            return validIndexes[Random.Range(0, validIndexes.Count)];
        }

        private bool WouldCreateInitialMatch(int x, int y, PotionType candidateType)
        {
            bool horizontalMatch = IsSamePotionType(x - 1, y, candidateType) && IsSamePotionType(x - 2, y, candidateType);
            bool verticalMatch = IsSamePotionType(x, y - 1, candidateType) && IsSamePotionType(x, y - 2, candidateType);

            bool squareMatch = IsSamePotionType(x - 1, y, candidateType) && IsSamePotionType(x, y - 1, candidateType)
                && IsSamePotionType(x - 1, y - 1, candidateType);

            return horizontalMatch || verticalMatch || squareMatch;
        }

        private bool IsSamePotionType(int x, int y, PotionType candidateType)
        {
            Potion potion = grid.PotionAt(new Vector2Int(x, y));

            return potion != null && potion.PotionType == candidateType;
        }

        // (x, y) boş; üstteki ilk taşı indirir, yoksa havuzdan doğurur.
        // Kapalı ve boş hücreler atlanır: taşlar kapalı hücrelerin üzerinden düşer.
        // true: havuzdan yeni taş doğdu.
        private bool RefillPotion(int x, int y, float startDelay, int spawnOrder)
        {
            int yOffset = 1;

            while (y + yOffset < BoardDefinition.TotalHeight &&
                   (!grid[x, y + yOffset].IsUsable || grid[x, y + yOffset].Potion == null))
            {
                yOffset++;
            }

            if (y + yOffset < BoardDefinition.TotalHeight)
            {
                Potion potion = grid[x, y + yOffset].Potion;

                potion.MoveToDown(DropTarget(x, y, potion.transform.position.z), startDelay, BoardDefinition.CellSize);

                grid.Clear(new Vector2Int(x, y + yOffset));
                grid.Place(potion, new Vector2Int(x, y));

                return false;
            }

            SpawnPotionAtTop(x, y, startDelay, spawnOrder);

            return true;
        }

        // Aynı sütunda (x, y)'nin altındaki ilk taş; yoksa null.
        private Potion PotionBelow(int x, int y)
        {
            for (int below = y - 1; below >= 0; below--)
            {
                if (grid[x, below].Potion != null) return grid[x, below].Potion;
            }

            return null;
        }

        // Tahtanın üstünden (x, y)'ye yeni bir taş düşürür. Renk eşit olasılıkla seçilir ve
        // havuzda ne olduğuna bakmaz: ışık topu bir rengi silince havuz yalnızca o renkle
        // dolar, oradan seçilseydi silinen renk geri yağardı. Havuzda yoksa yenisi üretilir.
        private void SpawnPotionAtTop(int x, int y, float startDelay, int spawnOrder)
        {
            GameObject prefab = potionPrefabs[Random.Range(0, potionPrefabs.Length)];
            PotionType wantedType = prefab.GetComponent<Potion>().PotionType;

            Potion below = PotionBelow(x, y);
            Vector3 spawnPosition = geometry.CellToWorld(new Vector2Int(x, BoardDefinition.TotalHeight + spawnOrder));

            // Önceki refill'in taşı hâlâ yukarıda düşüyorsa yenisi onun da üstünden başlar.
            if (below != null) spawnPosition.y = Mathf.Max(spawnPosition.y, below.transform.position.y + geometry.CellSize);

            int pooledIndex = deactivePotionPool.FindIndex(pooled => pooled.GetComponent<Potion>().PotionType == wantedType);
            Potion newPotion;

            if (pooledIndex >= 0)
            {
                newPotion = deactivePotionPool[pooledIndex].GetComponent<Potion>();
                deactivePotionPool.RemoveAt(pooledIndex);
                newPotion.transform.position = spawnPosition;
                newPotion.gameObject.SetActive(true);
            }
            else
            {
                newPotion = CreatePotion(prefab, spawnPosition);
            }

            grid.Place(newPotion, new Vector2Int(x, y));
            newPotion.MoveToDown(DropTarget(x, y, newPotion.transform.position.z), startDelay, BoardDefinition.CellSize);
        }

        // Hedef CellToWorld'den gelir: Cannon board'u kaydırmışken de taş görsel
        // hücre merkezine iner.
        private Vector3 DropTarget(int x, int y, float z)
        {
            Vector2 cell = geometry.CellToWorld(new Vector2Int(x, y));

            return new Vector3(cell.x, cell.y, z);
        }
    }
}
