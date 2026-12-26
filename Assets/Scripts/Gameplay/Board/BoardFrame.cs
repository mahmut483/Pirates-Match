using UnityEngine;

namespace Match3.Gameplay.Board
{
    // Tahtanın zeminini, altın çerçevesini ve gölgesini level layout'undan çizer.
    // Buradan yalnızca şeklin mesafe alanı çıkar (küçük bir doku); renkler, kalınlıklar
    // ve kareler Board.mat'tadır, her çözünürlükte keskin kalır.
    // Oyun çalışmazken de sahnede dolu bir tahta önizlemesi gösterir.
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BoardFrame : MonoBehaviour
    {
        [Tooltip("Köşe yuvarlaklığı (hücre cinsinden). İç köşeler ve delikler de yuvarlanır.")]
        [SerializeField, Range(0.05f, 0.45f)] private float cornerRadius = 0.26f;

        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private int sortingOrder;

        public float CornerRadius => cornerRadius;

        // Çerçeve ve gölge için şeklin çevresinde bırakılan pay (hücre).
        private const int Margin = 1;
        private const int TexelsPerCell = 24;

        private static readonly int DistanceId = Shader.PropertyToID("_DistanceTex");
        private static readonly int GridId = Shader.PropertyToID("_Grid");

        private Texture2D distanceTexture;
        private Mesh mesh;

        // PotionBoard tahtayı kurarken çağırır.
        public void Build(BoardOutline outline, BoardGeometry geometry, Transform boardPresentation)
        {
            Release();

            int columns = BoardDefinition.VisibleWidth + Margin * 2;
            int rows = BoardDefinition.VisibleHeight + Margin * 2;

            distanceTexture = CreateDistanceTexture(outline, columns, rows);
            mesh = CreateQuad(columns * geometry.CellSize, rows * geometry.CellSize);

            GetComponent<MeshFilter>().sharedMesh = mesh;

            MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.sortingLayerName = sortingLayer;
            meshRenderer.sortingOrder = sortingOrder;

            MaterialPropertyBlock block = new();
            block.SetTexture(DistanceId, distanceTexture);
            block.SetVector(GridId, new Vector4(columns, rows, 1f / columns, 1f / rows));
            meshRenderer.SetPropertyBlock(block);

            // Cannon tahtayı kaydırırken çerçeve de onunla gider.
            if (boardPresentation != null) transform.SetParent(boardPresentation, worldPositionStays: true);

            Vector2 center = geometry.Center;
            transform.position = new Vector3(center.x, center.y, transform.position.z);
        }

        private void OnDestroy() => Release();

        private void Release()
        {
            Discard(distanceTexture);
            Discard(mesh);
        }

        private static void Discard(Object generated)
        {
            if (generated == null) return;

            if (Application.isPlaying) Destroy(generated);
            else DestroyImmediate(generated);
        }

#if UNITY_EDITOR
        // Level ancak oyun başlayınca seçilir; önizleme bütün hücreleri açık varsayar.
        private void OnEnable()
        {
            if (Application.isPlaying || !gameObject.scene.IsValid()) return;

            Transform presentation = transform.parent;
            Build(new BoardOutline(new ArrayLayout(), cornerRadius), new BoardGeometry(BoardDefinition.CellSize, presentation), presentation);

            // Üretilen mesh ve doku sahne dosyasına yazılmasın.
            mesh.hideFlags = HideFlags.DontSave;
            distanceTexture.hideFlags = HideFlags.DontSave;
        }

        private void OnDisable()
        {
            if (!Application.isPlaying) Release();
        }
#endif

        // Her texel: tahta kenarına uzaklık (hücre cinsinden); içeride negatif.
        private static Texture2D CreateDistanceTexture(BoardOutline outline, int columns, int rows)
        {
            int width = columns * TexelsPerCell;
            int height = rows * TexelsPerCell;
            ushort[] distances = new ushort[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 point = new(
                        (x + 0.5f) / TexelsPerCell - Margin,
                        (y + 0.5f) / TexelsPerCell - Margin);

                    distances[y * width + x] = Mathf.FloatToHalf(outline.SignedDistance(point));
                }
            }

            Texture2D texture = new(width, height, TextureFormat.RHalf, mipChain: false, linear: true)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            texture.SetPixelData(distances, 0);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);

            return texture;
        }

        private static Mesh CreateQuad(float width, float height)
        {
            float x = width * 0.5f;
            float y = height * 0.5f;

            Mesh quad = new()
            {
                name = "BoardFrame",
                vertices = new Vector3[] { new(-x, -y), new(-x, y), new(x, y), new(x, -y) },
                uv = new Vector2[] { new(0f, 0f), new(0f, 1f), new(1f, 1f), new(1f, 0f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };

            quad.RecalculateBounds();
            return quad;
        }
    }
}
