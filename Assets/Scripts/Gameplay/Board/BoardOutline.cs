using System.Collections.Generic;
using UnityEngine;

namespace Match3.Gameplay.Board
{
    // Tahtanın yuvarlak köşeli dış hattı, level layout'undan. Çerçeve ve maske aynı hattı
    // kullanır; taşlar tam çerçevenin iç kenarında kesilir.
    public sealed class BoardOutline
    {
        private readonly ArrayLayout layout;
        private readonly float cornerRadius;

        // Düz kenarlar: (x1, y1) - (x2, y2).
        private readonly List<Vector4> edges = new();
        private readonly List<Corner> corners = new();

        // cornerRadius: köşe yuvarlaklığı (hücre). İç köşeler ve delikler de yuvarlanır.
        public BoardOutline(ArrayLayout layout, float cornerRadius)
        {
            this.layout = layout;
            this.cornerRadius = cornerRadius;

            CollectOutline();
        }

        // Köşe yayı: merkezi Center, vertex'e bakan çeyrek Facing.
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

        private bool IsOpen(int x, int y)
        {
            return BoardDefinition.IsPlayable(new Vector2Int(x, y)) && !layout.rows[y].row[x];
        }

        // Hücre köşelerini gezer: tek açık komşu dış köşe, tek kapalı komşu iç köşedir.
        // Çapraz iki açık hücre iki ayrı dış köşe verir.
        private void CollectOutline()
        {
            const int width = BoardDefinition.VisibleWidth;
            const int height = BoardDefinition.VisibleHeight;

            bool[,] isCorner = new bool[width + 1, height + 1];

            for (int y = 0; y <= height; y++)
            {
                for (int x = 0; x <= width; x++)
                {
                    int openCount = 0;

                    for (int i = 0; i < 4; i++) if (IsOpen(x - 1 + i % 2, y - 1 + i / 2)) openCount++;

                    bool isDiagonal = openCount == 2 &&
                        IsOpen(x - 1, y - 1) == IsOpen(x, y);

                    if (openCount != 1 && openCount != 3 && !isDiagonal) continue;

                    isCorner[x, y] = true;

                    for (int i = 0; i < 4; i++)
                    {
                        bool open = IsOpen(x - 1 + i % 2, y - 1 + i / 2);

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
                    if (x < width && IsOpen(x, y) != IsOpen(x, y - 1))
                    {
                        edges.Add(new Vector4(
                            x + (isCorner[x, y] ? cornerRadius : 0f), y,
                            x + 1 - (isCorner[x + 1, y] ? cornerRadius : 0f), y));
                    }

                    if (y < height && IsOpen(x, y) != IsOpen(x - 1, y))
                    {
                        edges.Add(new Vector4(
                            x, y + (isCorner[x, y] ? cornerRadius : 0f),
                            x, y + 1 - (isCorner[x, y + 1] ? cornerRadius : 0f)));
                    }
                }
            }
        }

        // Tahta kenarına uzaklık; point ve sonuç hücre cinsinden, içeride negatif.
        public float SignedDistance(Vector2 point)
        {
            bool isInside = IsOpen(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y));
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
    }
}
