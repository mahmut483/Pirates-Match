using System.Collections.Generic;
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

        // Düz kenar (a-b) ya da köşe yayı: merkezi Center, vertex'e bakan çeyrek Facing.
        private readonly struct Corner
        {
            public readonly Vector2 Center;
            public readonly Vector2 Facing;
            public readonly bool IsConvex;

            public Corner(Vector2 center, Vector2 facing, bool isConvex)
            {
                Center = center;
                Facing = facing;
                IsConvex = isConvex;
            }
        }

        // PotionBoard tahtayı kurarken çağırır.
        public void Build(ArrayLayout layout, BoardGeometry geometry, Transform boardPresentation)
        {
            Release();

            int columns = BoardDefinition.VisibleWidth + Margin * 2;
            int rows = BoardDefinition.VisibleHeight + Margin * 2;

            distanceTexture = CreateDistanceTexture(layout, columns, rows);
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

            Vector2 bottomLeft = geometry.CellToWorld(Vector2Int.zero);
            Vector2 topRight = geometry.CellToWorld(
                new Vector2Int(BoardDefinition.VisibleWidth - 1, BoardDefinition.VisibleHeight - 1));
            Vector2 center = (bottomLeft + topRight) * 0.5f;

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
            Build(new ArrayLayout(), new BoardGeometry(BoardDefinition.CellSize, presentation), presentation);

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
        private Texture2D CreateDistanceTexture(ArrayLayout layout, int columns, int rows)
        {
            List<Vector4> edges = new();
            List<Corner> corners = new();

            CollectOutline(layout, edges, corners);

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

                    distances[y * width + x] = Mathf.FloatToHalf(SignedDistance(point, layout, edges, corners));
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

        private static bool IsOpen(ArrayLayout layout, int x, int y)
        {
            return BoardDefinition.IsPlayable(new Vector2Int(x, y)) && !layout.rows[y].row[x];
        }

        // Hücre köşelerini gezer: tek açık komşu dış köşe, tek kapalı komşu iç köşedir.
        // Çapraz iki açık hücre iki ayrı dış köşe verir.
        private void CollectOutline(ArrayLayout layout, List<Vector4> edges, List<Corner> corners)
        {
            const int width = BoardDefinition.VisibleWidth;
            const int height = BoardDefinition.VisibleHeight;

            bool[,] isCorner = new bool[width + 1, height + 1];

            for (int y = 0; y <= height; y++)
            {
                for (int x = 0; x <= width; x++)
                {
                    int openCount = 0;

                    for (int i = 0; i < 4; i++) if (IsOpen(layout, x - 1 + i % 2, y - 1 + i / 2)) openCount++;

                    bool isDiagonal = openCount == 2 &&
                        IsOpen(layout, x - 1, y - 1) == IsOpen(layout, x, y);

                    if (openCount != 1 && openCount != 3 && !isDiagonal) continue;

                    isCorner[x, y] = true;

                    for (int i = 0; i < 4; i++)
                    {
                        bool open = IsOpen(layout, x - 1 + i % 2, y - 1 + i / 2);

                        if (open == (openCount == 3)) continue;

                        Vector2 towardCell = new(i % 2 == 0 ? -1f : 1f, i / 2 == 0 ? -1f : 1f);
                        corners.Add(new Corner(new Vector2(x, y) + towardCell * cornerRadius, -towardCell, open));
                    }
                }
            }

            for (int y = 0; y <= height; y++)
            {
                for (int x = 0; x <= width; x++)
                {
                    if (x < width && IsOpen(layout, x, y) != IsOpen(layout, x, y - 1))
                    {
                        edges.Add(new Vector4(
                            x + (isCorner[x, y] ? cornerRadius : 0f), y,
                            x + 1 - (isCorner[x + 1, y] ? cornerRadius : 0f), y));
                    }

                    if (y < height && IsOpen(layout, x, y) != IsOpen(layout, x - 1, y))
                    {
                        edges.Add(new Vector4(
                            x, y + (isCorner[x, y] ? cornerRadius : 0f),
                            x, y + 1 - (isCorner[x, y + 1] ? cornerRadius : 0f)));
                    }
                }
            }
        }

        private float SignedDistance(Vector2 point, ArrayLayout layout, List<Vector4> edges, List<Corner> corners)
        {
            bool isInside = IsOpen(layout, Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y));
            float distance = float.MaxValue;

            foreach (Vector4 edge in edges)
            {
                // Kenarlar eksene paralel: en yakın nokta doğrudan sınırlanır.
                float dx = point.x - Mathf.Clamp(point.x, edge.x, edge.z);
                float dy = point.y - Mathf.Clamp(point.y, edge.y, edge.w);

                distance = Mathf.Min(distance, Mathf.Sqrt(dx * dx + dy * dy));
            }

            foreach (Corner corner in corners)
            {
                Vector2 offset = point - corner.Center;

                if (offset.x * corner.Facing.x < 0f || offset.y * corner.Facing.y < 0f) continue;

                float fromArc = offset.magnitude - cornerRadius;
                distance = Mathf.Min(distance, Mathf.Abs(fromArc));

                // Köşe karesinin yayın dışında kalan parçası: dış köşede tahta değildir,
                // iç köşede tahtaya katılır.
                bool isInCornerSquare = Mathf.Abs(offset.x) <= cornerRadius && Mathf.Abs(offset.y) <= cornerRadius;

                if (isInCornerSquare && fromArc > 0f) isInside = !corner.IsConvex;
            }

            return isInside ? -distance : distance;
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
