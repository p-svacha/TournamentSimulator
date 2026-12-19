using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A full 1v1 between two players within a battle royale match. The rounds of the duel are stored in the match, the duel only references them.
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

    public bool IsDone { get; private set; }

    /// <summary>
    /// The winner of the duel, or null if the duel is not done yet or ended in a tie.
    /// </summary>
    public Player Winner { get; private set; }

    public BattleRoyaleDuel(Match match, Player player1, Player player2)
    {
        Match = match;
        Player1 = player1;
        Player2 = player2;
        FirstRoundIndex = match.Rounds.Count;
        NumRounds = 0;
    }

    public List<MatchRound> Rounds => Match.Rounds.GetRange(FirstRoundIndex, NumRounds);
    public List<Player> Players => new List<Player>() { Player1, Player2 };
    public bool IsParticipant(Player p) => p == Player1 || p == Player2;
    public bool IsTie => IsDone && Winner == null;
    public Player Loser => Winner == null ? null : (Winner == Player1 ? Player2 : Player1);
    public Player GetOpponent(Player p) => p == Player1 ? Player2 : Player1;

    /// <summary>
    /// Returns the amount of rounds the given player has won in this duel.
    /// </summary>
    public int GetPoints(Player p) => Rounds.Sum(r => r.GetPointsGained(p));

    public void OnRoundAdded()
    {
        NumRounds++;
    }

    /// <summary>
    /// Ends the duel. The player that won more rounds wins the duel, if both won the same amount it's a tie.
    /// </summary>
    public void Conclude()
    {
        int points1 = GetPoints(Player1);
        int points2 = GetPoints(Player2);
        if (points1 > points2) Winner = Player1;
        else if (points2 > points1) Winner = Player2;
        else Winner = null;
        IsDone = true;
    }

    #region Save / Load

    public BattleRoyaleDuelData ToData()
    {
        BattleRoyaleDuelData data = new BattleRoyaleDuelData();
        data.Player1Id = Player1.Id;
        data.Player2Id = Player2.Id;
        data.FirstRoundIndex = FirstRoundIndex;
        data.NumRounds = NumRounds;
        data.IsDone = IsDone;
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
        IsDone = data.IsDone;
        Winner = data.WinnerId == -1 ? null : Database.GetPlayer(data.WinnerId);
    }

    #endregion
}
