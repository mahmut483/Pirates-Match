using System.Collections.Generic;
using Match3.Gameplay.Potions;

namespace Match3.Gameplay.Board
{
    public enum MatchDirection { Vertical, Horizontal, LongVertical, LongHorizontal, Super, Square, Rainbow, None }

    // Bir eşleşme grubu: hangi taşlar, hangi şekil, süper eşleşmede hangi taş hayatta kalır.
    public class MatchResult
    {
        public List<Potion> ConnectedPotions { get; set; }
        public MatchDirection Direction { get; set; }
        public Potion ProtectedPotion { get; set; }

        // Bu şeklin verdiği özel taş; sıradan üçlüde yoktur.
        public PotionType? Reward => Direction switch
        {
            MatchDirection.LongHorizontal or MatchDirection.LongVertical => PotionType.Rocket,
            MatchDirection.Super => PotionType.Bomb,
            MatchDirection.Square => PotionType.Propeller,
            MatchDirection.Rainbow => PotionType.LightBall,
            _ => null
        };

        public bool IsSuperMatch => Reward.HasValue;
    }
}
