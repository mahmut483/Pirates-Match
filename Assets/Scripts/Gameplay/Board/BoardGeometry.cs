using UnityEngine;

namespace Match3.Gameplay.Board
{
    // Hücre → dünya konumu. BoardPresentation tahtanın tam ortasıdır: sahnede onu taşımak
    // bütün tahtayı taşır. Cannon board'u kaydırdığında da hücreler onunla gider.
    public sealed class BoardGeometry
    {
        private readonly Transform boardPresentation;
        private readonly float spacingX;
        private readonly float spacingY;

        public float CellSize { get; }
        public Vector3 PresentationHome { get; }

        public BoardGeometry(float cellSize, Transform boardPresentation)
        {
            CellSize = cellSize;
            this.boardPresentation = boardPresentation;
            PresentationHome = boardPresentation != null ? boardPresentation.position : Vector3.zero;
            spacingX = (BoardDefinition.VisibleWidth - 1) / 2f;
            spacingY = (BoardDefinition.VisibleHeight - 1) / 2f;
        }

        public Vector2 CellToWorld(Vector2Int cell)
        {
            Vector2 world = new((cell.x - spacingX) * CellSize, (cell.y - spacingY) * CellSize);

            if (boardPresentation != null)
            {
                Vector3 center = boardPresentation.position;
                world += new Vector2(center.x, center.y);
            }

            return world;
        }

        // Konumu, görünür tahtanın kenar hücrelerinin merkezleri arasında tutar; z korunur.
        public Vector3 ClampToBoard(Vector3 world)
        {
            Vector2 min = CellToWorld(Vector2Int.zero);
            Vector2 max = CellToWorld(new Vector2Int(BoardDefinition.VisibleWidth - 1, BoardDefinition.VisibleHeight - 1));

            return new Vector3(Mathf.Clamp(world.x, min.x, max.x), Mathf.Clamp(world.y, min.y, max.y), world.z);
        }

        // Taş tahtaya girdi mi? Yukarıdan düşen taş, hücresi görünür olsa da henüz dışarıdadır.
        public bool HasEntered(Vector3 world) =>
            world.y < CellToWorld(new Vector2Int(0, BoardDefinition.VisibleHeight - 1)).y + CellSize * 0.5f;

        // Hücre merkezi, taşların bir adım önünde: patlama ve ateşleme efektleri için.
        public Vector3 CellToFront(Vector2Int cell)
        {
            Vector3 world = CellToWorld(cell);
            world.z = -0.1f;

            return world;
        }
    }
}
