using System;
using System.Collections.Generic;
using UnityEngine;
using Match3.Gameplay.Potions;
using Random = UnityEngine.Random;

namespace Match3.Gameplay.Board
{
    // Tahtadaki eşleşmeleri bulur. Durumsuz; her çağrı grid'i yeniden okur.
    //
    // Ortak taşı olan hatlar ve kareler tek gruptur. Grubun verdiği, güçlüden zayıfa: düz
    // beşli ya da altı ve üstü taş ışık topu, L/T bomba, düz dörtlü roket, 2x2 kare
    // pervane, düz üçlü sıradan eşleşme.
    public sealed class MatchFinder
    {
        private const int LineLength = 3;
        private const int RocketLength = 4;
        private const int LightBallLength = 5;
        private const int LightBallSize = 6;

        private static readonly Vector2Int[] SquareCorners = { new(1, 1), new(-1, 1), new(1, -1), new(-1, -1) };

        private readonly BoardGrid grid;

        public MatchFinder(BoardGrid grid)
        {
            this.grid = grid;
        }

        // Tahtada bir eşleşme duruyor mu? Bellek ayırmaz; cascade sürerken her karede
        // sorulur, FindAll yalnızca cevap evetse çağrılır.
        // isReady verilirse yalnızca onu sağlayan taşlardan başlayan eşleşmeler sayılır.
        public bool HasAnyMatch(Predicate<Potion> isReady = null)
        {
            for (int x = 0; x < BoardDefinition.VisibleWidth; x++)
            {
                for (int y = 0; y < BoardDefinition.VisibleHeight; y++)
                {
                    Potion potion = grid[x, y].Potion;

                    if (potion == null || potion.IsMoving || potion.PotionType.IsSpecial()) continue;
                    if (isReady != null && !isReady(potion)) continue;
                    if (IsInLine(potion) || IsSquare(potion, Vector2Int.one)) return true;
                }
            }

            return false;
        }

        private bool IsInLine(Potion potion)
        {
            return CountSame(potion, Vector2Int.right) + CountSame(potion, Vector2Int.left) >= LineLength - 1
                || CountSame(potion, Vector2Int.up) + CountSame(potion, Vector2Int.down) >= LineLength - 1;
        }

        private int CountSame(Potion potion, Vector2Int direction)
        {
            int count = 0;

            while (Twin(potion, direction * (count + 1)) != null) count++;

            return count;
        }

        // Görünür alandaki tüm grupları bulur. Havadaki taşlar eşleşmeye girmez.
        public List<MatchResult> FindAll()
        {
            List<MatchResult> groups = new();
            HashSet<Potion> matched = new();

            for (int x = 0; x < BoardDefinition.VisibleWidth; x++)
            {
                for (int y = 0; y < BoardDefinition.VisibleHeight; y++)
                {
                    Potion potion = grid[x, y].Potion;

                    if (potion == null || potion.IsMoving || matched.Contains(potion)) continue;

                    AddGroup(FindGroup(potion), null, groups, matched);
                }
            }

            return groups;
        }

        // Yalnızca takas edilen iki taşın gruplarını bulur; tahtanın geri kalanı
        // cascade'in işidir. Süper eşleşmede eşleşmeyi yapan takas taşı korunur.
        public List<MatchResult> FindAround(Potion first, Potion second)
        {
            List<MatchResult> groups = new();
            HashSet<Potion> matched = new();

            foreach (Potion potion in new[] { first, second })
            {
                if (potion == null || matched.Contains(potion)) continue;

                AddGroup(FindGroup(potion), potion, groups, matched);
            }

            return groups;
        }

        private static void AddGroup(
            MatchResult group, Potion preferred, List<MatchResult> groups, HashSet<Potion> matched)
        {
            if (group == null) return;

            if (group.IsSuperMatch) group.ProtectedPotion = ChooseProtected(group, preferred);

            groups.Add(group);
            matched.UnionWith(group.ConnectedPotions);
        }

        // Tercih edilen taş gruptaysa o, değilse rastgele bir üye.
        private static Potion ChooseProtected(MatchResult group, Potion preferred)
        {
            if (preferred != null && group.ConnectedPotions.Contains(preferred)) return preferred;

            return group.ConnectedPotions[Random.Range(0, group.ConnectedPotions.Count)];
        }

        // Taşın hattından ya da karesinden başlar; gruba giren her taşın kendi hatlarını ve
        // karelerini de katar. Taş hiçbir şeklin parçası değilse null.
        private MatchResult FindGroup(Potion start)
        {
            if (start.PotionType.IsSpecial() || !(IsInLine(start) || IsInSquare(start))) return null;

            List<Potion> group = new() { start };
            int longestRow = 0;
            int longestColumn = 0;

            // Liste dönerken büyür; sonradan katılanlara da sıra gelir.
            for (int i = 0; i < group.Count; i++)
            {
                longestRow = Mathf.Max(longestRow, AddLine(group[i], Vector2Int.right, group));
                longestColumn = Mathf.Max(longestColumn, AddLine(group[i], Vector2Int.up, group));

                foreach (Vector2Int corner in SquareCorners) AddSquare(group[i], corner, group);
            }

            return new MatchResult
            {
                ConnectedPotions = group,
                Direction = Classify(group.Count, longestRow, longestColumn)
            };
        }

        // longestRow ve longestColumn: gruptaki en uzun yatay ve dikey hat; hat yoksa 0.
        private static MatchDirection Classify(int size, int longestRow, int longestColumn)
        {
            int longest = Mathf.Max(longestRow, longestColumn);

            if (longest >= LightBallLength || size >= LightBallSize) return MatchDirection.Rainbow;
            if (longestRow > 0 && longestColumn > 0) return MatchDirection.Super;
            if (longestRow == RocketLength) return MatchDirection.LongHorizontal;
            if (longestColumn == RocketLength) return MatchDirection.LongVertical;
            if (size > longest) return MatchDirection.Square;

            return longestRow > 0 ? MatchDirection.Horizontal : MatchDirection.Vertical;
        }

        // Taşın verilen eksendeki hattını gruba katar ve boyunu verir; hat üçe ulaşmıyorsa 0.
        private int AddLine(Potion potion, Vector2Int axis, List<Potion> group)
        {
            int before = CountSame(potion, -axis);
            int after = CountSame(potion, axis);
            int length = before + 1 + after;

            if (length < LineLength) return 0;

            for (int step = -before; step <= after; step++) AddOnce(potion.Cell + axis * step, group);

            return length;
        }

        private void AddSquare(Potion potion, Vector2Int corner, List<Potion> group)
        {
            if (!IsSquare(potion, corner)) return;

            AddOnce(potion.Cell + new Vector2Int(corner.x, 0), group);
            AddOnce(potion.Cell + new Vector2Int(0, corner.y), group);
            AddOnce(potion.Cell + corner, group);
        }

        private void AddOnce(Vector2Int cell, List<Potion> group)
        {
            Potion potion = grid.PotionAt(cell);

            if (!group.Contains(potion)) group.Add(potion);
        }

        private bool IsInSquare(Potion potion)
        {
            foreach (Vector2Int corner in SquareCorners)
            {
                if (IsSquare(potion, corner)) return true;
            }

            return false;
        }

        // Taş ile verilen çaprazındaki taş, aynı renkten bir 2x2 karenin köşeleri mi?
        private bool IsSquare(Potion potion, Vector2Int corner)
        {
            return Twin(potion, new Vector2Int(corner.x, 0)) != null
                && Twin(potion, new Vector2Int(0, corner.y)) != null
                && Twin(potion, corner) != null;
        }

        // Verilen uzaklıkta duran aynı renkli taş; yoksa null.
        private Potion Twin(Potion potion, Vector2Int offset)
        {
            Vector2Int cell = potion.Cell + offset;

            if (!BoardDefinition.IsPlayable(cell)) return null;

            Potion other = grid.PotionAt(cell);

            return other == null || other.IsMoving || other.PotionType != potion.PotionType ? null : other;
        }
    }
}
