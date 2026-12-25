using UnityEngine;

namespace Match3.Gameplay.Board
{
    // Tahtanın dışını ve kapalı hücreleri örten maskeyi level layout'undan üretir.
    // Taşlar "Visible Outside Mask" olduğu için maskenin opak olduğu yerde görünmezler.
    //
    // Elle yerleştirilen dikdörtgen çerçeveler yalnızca dikdörtgen tahtalarda doğruydu;
    // artı/L gibi şekillerde kapalı köşelerin üstündeki spawn taşları açıkta kalıyordu.
    public sealed class BoardMask : MonoBehaviour
    {
        [Tooltip("Şekil maskesini taşıyacak SpriteMask'ler. Her sorting layer için bir tane.")]
        [SerializeField] private SpriteMask[] shapeMasks;

        [Tooltip("Artık kullanılmayan elle yerleştirilmiş çerçeveler; kurulumda kapatılır.")]
        [SerializeField] private GameObject[] legacyFrames;

        // Tahtanın dışını örten çerçeve kalınlığı (hücre cinsinden). Ekranın tamamını
        // kapatacak kadar geniş olmalı.
        private const int OutsidePadding = 24;

        // Yuvarlak köşelerin çözünürlüğü; kenarı süzme yumuşatır.
        private const int TexelsPerCell = 16;

        private Sprite generatedSprite;

        // PotionBoard tahtayı kurarken çağırır. cornerRadius: çerçevenin köşe yuvarlaklığı
        // (hücre); gölgeler köşede çerçevenin üstüne taşmasın diye maske de aynı kıvrılır.
        public void Build(ArrayLayout layout, BoardGeometry geometry, Transform boardPresentation, float cornerRadius)
        {
            if (layout == null || geometry == null) return;

            foreach (GameObject frame in legacyFrames)
            {
                if (frame != null) frame.SetActive(false);
            }

            ReplaceSprite(CreateShapeSprite(layout, geometry.CellSize, cornerRadius));
            PlaceMasks(geometry, boardPresentation);
        }

        private void OnDestroy()
        {
            if (generatedSprite != null) Destroy(generatedSprite.texture);
            if (generatedSprite != null) Destroy(generatedSprite);
        }

        // Kapalı hücre opak, açık hücre şeffaf.
        // Görünür alanın çevresine opak bir halka eklenir; tahtanın dışını o örter.
        private static Sprite CreateShapeSprite(ArrayLayout layout, float cellSize, float cornerRadius)
        {
            int width = (BoardDefinition.VisibleWidth + OutsidePadding * 2) * TexelsPerCell;
            int height = (BoardDefinition.VisibleHeight + OutsidePadding * 2) * TexelsPerCell;

            byte[] alpha = new byte[width * height];
            System.Array.Fill(alpha, byte.MaxValue);

            // Bir hücre dışarıdan başlar ve biter: iç köşe kapalı hücrenin içine kıvrılır.
            for (int y = -TexelsPerCell; y < (BoardDefinition.VisibleHeight + 1) * TexelsPerCell; y++)
            {
                int row = (y + OutsidePadding * TexelsPerCell) * width + OutsidePadding * TexelsPerCell;

                for (int x = -TexelsPerCell; x < (BoardDefinition.VisibleWidth + 1) * TexelsPerCell; x++)
                {
                    Vector2 point = new((x + 0.5f) / TexelsPerCell, (y + 0.5f) / TexelsPerCell);
                    alpha[row + x] = (byte)(Coverage(point, layout, cornerRadius) * byte.MaxValue);
                }
            }

            Texture2D texture = new(width, height, TextureFormat.Alpha8, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            texture.SetPixelData(alpha, 0);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);

            return Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                TexelsPerCell / cellSize,
                0,
                SpriteMeshType.FullRect);
        }

        // Noktanın ne kadarı örtülü: tahtanın içinde 0, dışında 1.
        private static float Coverage(Vector2 point, ArrayLayout layout, float cornerRadius)
        {
            int x = Mathf.FloorToInt(point.x);
            int y = Mathf.FloorToInt(point.y);
            bool isOpen = IsOpen(layout, x, y);

            // Noktanın en yakın olduğu hücre köşesi ve o yöndeki komşular
            Vector2 local = new(point.x - x - 0.5f, point.y - y - 0.5f);
            int sideX = local.x < 0f ? -1 : 1;
            int sideY = local.y < 0f ? -1 : 1;

            // İki yan komşusu da hücrenin tersiyse köşe yuvarlanır. Kapalı hücrede çapraz
            // komşu da açık olmalı; değilse orada iki ayrı dış köşe vardır.
            bool isRounded = IsOpen(layout, x + sideX, y) != isOpen &&
                             IsOpen(layout, x, y + sideY) != isOpen &&
                             (isOpen || IsOpen(layout, x + sideX, y + sideY));

            float inset = 0.5f - cornerRadius;
            Vector2 offset = new(Mathf.Abs(local.x) - inset, Mathf.Abs(local.y) - inset);

            if (!isRounded || offset.x <= 0f || offset.y <= 0f) return isOpen ? 0f : 1f;

            float beyondArc = Mathf.Clamp01((offset.magnitude - cornerRadius) * TexelsPerCell + 0.5f);
            return isOpen ? beyondArc : 1f - beyondArc;
        }

        // layout'ta true = kapalı hücre
        private static bool IsOpen(ArrayLayout layout, int x, int y) =>
            BoardDefinition.IsPlayable(new Vector2Int(x, y)) && !layout.rows[y].row[x];

        private void ReplaceSprite(Sprite sprite)
        {
            if (generatedSprite != null)
            {
                Destroy(generatedSprite.texture);
                Destroy(generatedSprite);
            }

            generatedSprite = sprite;

            foreach (SpriteMask mask in shapeMasks)
            {
                if (mask == null) continue;

                mask.sprite = sprite;
                mask.alphaCutoff = 0.5f;
                mask.transform.localScale = Vector3.one;
                mask.gameObject.SetActive(true);
            }
        }

        // Maske görünür alanın merkezine oturur ve tahtayla birlikte hareket eder
        // (Cannon sinematiği boardPresentation'ı kaydırıyor).
        private void PlaceMasks(BoardGeometry geometry, Transform boardPresentation)
        {
            Vector2 bottomLeft = geometry.CellToWorld(Vector2Int.zero);
            Vector2 topRight = geometry.CellToWorld(
                new Vector2Int(BoardDefinition.VisibleWidth - 1, BoardDefinition.VisibleHeight - 1));

            Vector2 center = (bottomLeft + topRight) * 0.5f;

            foreach (SpriteMask mask in shapeMasks)
            {
                if (mask == null) continue;

                if (boardPresentation != null && mask.transform.parent != boardPresentation)
                {
                    mask.transform.SetParent(boardPresentation, worldPositionStays: false);
                }

                mask.transform.position = new Vector3(center.x, center.y, mask.transform.position.z);
            }
        }
    }
}
