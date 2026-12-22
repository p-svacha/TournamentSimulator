using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A contract of a player with a club, covering all seasons from StartSeason to EndSeason (both included).
/// <br/>Contracts are never deleted when they end, so they also form the club history of every player.
/// </summary>
public class Contract
{
    public Player Player { get; private set; }
    public Team Club { get; private set; }
    public int StartSeason { get; private set; }
    public int EndSeason { get; private set; }

    public Contract(Player player, Team club, int startSeason, int endSeason)
    {
        if (endSeason < startSeason) throw new System.Exception($"Contract of {player} with {club.Name} can't end (S{endSeason}) before it starts (S{startSeason}).");

        Player = player;
        Club = club;
        StartSeason = startSeason;
        EndSeason = endSeason;
    }

    /// <summary>
    /// Returns if this contract covers the given season.
    /// </summary>
    public bool Covers(int season) => StartSeason <= season && season <= EndSeason;

    /// <summary>
    /// Ends the contract early so that the given season is its last one. Has no effect if the contract already ends before that.
    /// </summary>
    public void EndAfter(int lastSeason)
    {
        if (lastSeason < EndSeason) EndSeason = lastSeason;
    }

    public override string ToString() => $"{Player} at {Club.Name} (S{StartSeason}-S{EndSeason})";

    #region Save / Load

    public ContractData ToData()
    {
        return new ContractData()
        {
            PlayerId = Player.Id,
            ClubId = Club.Id,
            StartSeason = StartSeason,
            EndSeason = EndSeason,
        };
    }

    public Contract(ContractData data)
    {
        Player = Database.GetPlayer(data.PlayerId);
        Club = Database.GetTeam(data.ClubId);
        StartSeason = data.StartSeason;
        EndSeason = data.EndSeason;
    }

    #endregion
}
