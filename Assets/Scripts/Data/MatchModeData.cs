using System;
using System.Collections.Generic;

[Serializable]
public class MatchModeData
{
    public string Def { get; set; }

    // Classic
    public List<int> PointDistribution { get; set; }
    public List<int> TeamPointDistribution { get; set; }

    // Knockout
    public int KnockoutStartingLives { get; set; }
    public int KnockoutNumLifeGainers { get; set; }
    public int KnockoutNumLifeLosers { get; set; }

    // Battle royale
    public List<int> PlacementPoints { get; set; }
    public List<BattleRoyaleDuelData> Duels { get; set; }
}
