using UnityEngine;

namespace Match3.Gameplay.Board
{
    // Tahtanın dışını ve kapalı hücreleri örten maskeyi level layout'undan üretir.
    // Taşlar "Visible Outside Mask" olduğu için maskenin opak olduğu yerde görünmezler.
    public sealed class BoardMask : MonoBehaviour
    {
        [Tooltip("Şekil maskesini taşıyacak SpriteMask'ler. Her sorting layer için bir tane.")]
        [SerializeField] private SpriteMask[] shapeMasks;

        // Tahtanın dışını örten çerçeve kalınlığı (hücre cinsinden). Ekranın tamamını
        // kapatacak kadar geniş olmalı.
        private const int OutsidePadding = 10;

        // Yuvarlak köşelerin çözünürlüğü; kenarı süzme yumuşatır.
        private const int TexelsPerCell = 16;

        private Sprite generatedSprite;

        // PotionBoard tahtayı kurarken çağırır.
        public void Build(BoardOutline outline, BoardGeometry geometry, Transform boardPresentation)
        {
            ReplaceSprite(CreateShapeSprite(outline, geometry.CellSize));
            PlaceMasks(geometry, boardPresentation);
        }

        private void OnDestroy()
        {
            if (generatedSprite != null) Destroy(generatedSprite.texture);
            if (generatedSprite != null) Destroy(generatedSprite);
        }

        // Kapalı hücre opak, açık hücre şeffaf.
        // Görünür alanın çevresine opak bir halka eklenir; tahtanın dışını o örter.
        private static Sprite CreateShapeSprite(BoardOutline outline, float cellSize)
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
                    float coverage = Mathf.Clamp01(outline.SignedDistance(point) * TexelsPerCell + 0.5f);
                    alpha[row + x] = (byte)(coverage * byte.MaxValue);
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
            Vector2 center = geometry.Center;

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
