using System;
using System.Collections.Generic;

[Serializable]
public class BattleRoyaleDuelData
{
    public int Player1Id { get; set; }
    public int Player2Id { get; set; }
    public int FirstRoundIndex { get; set; }
    public int NumRounds { get; set; }
    public bool IsDone { get; set; }
    public int WinnerId { get; set; }
}
