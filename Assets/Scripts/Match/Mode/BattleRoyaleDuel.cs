using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A full 1v1 between two players within a battle royale match of the old ruleset. No new duels are created anymore, this only exists so that the match played with them stays as it was.
/// <br/>The rounds of the duel are stored in the match, the duel only references them.
/// </summary>
public class BattleRoyaleDuel
{
    public Match Match { get; private set; }
    public Player Player1 { get; private set; }
    public Player Player2 { get; private set; }

    /// <summary>
    /// Index of the first round of this duel within the rounds of the match.
    /// </summary>
    public int FirstRoundIndex { get; private set; }
    public int NumRounds { get; private set; }

    /// <summary>
    /// The winner of the duel, or null if it ended in a tie.
    /// </summary>
    public Player Winner { get; private set; }

    public List<MatchRound> Rounds => Match.Rounds.GetRange(FirstRoundIndex, NumRounds);
    public bool IsTie => Winner == null;
    public Player Loser => Winner == null ? null : (Winner == Player1 ? Player2 : Player1);

    /// <summary>
    /// Returns the amount of rounds the given player has won in this duel.
    /// </summary>
    public int GetPoints(Player p) => Rounds.Sum(r => r.GetPointsGained(p));

    #region Save / Load

    public BattleRoyaleDuelData ToData()
    {
        BattleRoyaleDuelData data = new BattleRoyaleDuelData();
        data.Player1Id = Player1.Id;
        data.Player2Id = Player2.Id;
        data.FirstRoundIndex = FirstRoundIndex;
        data.NumRounds = NumRounds;
        data.IsDone = true;
        data.WinnerId = Winner == null ? -1 : Winner.Id;
        return data;
    }

    public BattleRoyaleDuel(Match match, BattleRoyaleDuelData data)
    {
        Match = match;
        Player1 = Database.GetPlayer(data.Player1Id);
        Player2 = Database.GetPlayer(data.Player2Id);
        FirstRoundIndex = data.FirstRoundIndex;
        NumRounds = data.NumRounds;
        Winner = data.WinnerId == -1 ? null : Database.GetPlayer(data.WinnerId);
    }

    #endregion
}
