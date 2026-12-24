using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The rules of a single match. Each match has its own instance, which holds the mode settings of that match (like point distributions) and implements how the match is played and ranked.
/// </summary>
public abstract class MatchMode
{
    public abstract MatchModeDef Def { get; }
    public Match Match { get; private set; }

    protected TeamMatch TeamMatch => (TeamMatch)Match;

    /// <summary>
    /// If true, the match has no rounds itself but only wraps other matches (like the engagements of a battle royale). Elo, skill drift and match counts are then handled by these matches.
    /// </summary>
    public virtual bool IsWrapper => false;

    /// <summary>
    /// Binds this mode to a match. Gets called once when the match is created or loaded.
    /// </summary>
    public void SetMatch(Match match)
    {
        if (Match != null) throw new Exception("MatchMode is already bound to a match. Each match needs its own MatchMode instance.");
        if (match.IsTeamMatch && !Def.SupportsTeamMatches) throw new Exception($"Match mode {Def.Label} does not support team matches.");

        Match = match;
        Validate();
        OnSetMatch();
    }

    /// <summary>
    /// Throws an exception if the settings of this mode are invalid for its match.
    /// </summary>
    protected virtual void Validate() { }

    /// <summary>
    /// Gets called after the mode has been bound to its match. Used to resolve loaded references to the match.
    /// </summary>
    protected virtual void OnSetMatch() { }

    #region Simulation

    /// <summary>
    /// The total number of rounds the match will have, or null if it isn't known in advance.
    /// </summary>
    public virtual int? TotalRounds => null;

    /// <summary>
    /// Returns if the match is over, given the rounds that have been played so far.
    /// </summary>
    public abstract bool IsOver();

    /// <summary>
    /// Returns the skill that is competed on in the next round.
    /// </summary>
    public abstract SkillDef GetNextRoundSkill();

    /// <summary>
    /// Returns the players that take part in the next round.
    /// </summary>
    public abstract List<MatchParticipant_Player> GetNextRoundParticipants();

    /// <summary>
    /// Sets the points gained of all player results of a round.
    /// </summary>
    public abstract void AssignRoundPoints(List<PlayerMatchRound> results);

    /// <summary>
    /// Gets called after a round has been added to the match.
    /// </summary>
    public virtual void OnRoundApplied(MatchRound round) { }

    #endregion

    #region Results

    /// <summary>
    /// The primary value the players are ranked by in this match.
    /// </summary>
    public abstract int GetPlayerScore(MatchParticipant_Player participant);

    /// <summary>
    /// A secondary value used to break ties. By default the accumulated skill score of all rounds.
    /// </summary>
    public virtual int GetPlayerTiebreakerScore(MatchParticipant_Player participant) => GetTotalSkillScore(participant);

    /// <summary>
    /// Returns all player participants ordered by their result in the match.
    /// </summary>
    public abstract List<MatchParticipant_Player> GetPlayerRanking();

    /// <summary>
    /// The primary value the teams are ranked by in a team match.
    /// </summary>
    public virtual int GetTeamScore(MatchParticipant_Team team) => throw new NotImplementedException($"Team score not implemented for match mode {Def.Label}.");

    /// <summary>
    /// Returns all team participants ordered by their result in a team match.
    /// </summary>
    public virtual List<MatchParticipant_Team> GetTeamRanking() => throw new NotImplementedException($"Team ranking not implemented for match mode {Def.Label}.");

    /// <summary>
    /// Returns the accumulated skill score a player has made over all rounds of the match.
    /// </summary>
    public int GetTotalSkillScore(MatchParticipant_Player participant) => Match.Rounds.Sum(r => r.GetScore(participant.Player));

    /// <summary>
    /// Returns the amount of rounds a player has taken part in.
    /// </summary>
    public int GetNumRoundsParticipated(MatchParticipant_Player participant) => Match.Rounds.Count(r => r.HasParticipated(participant.Player));

    #endregion

    #region Helpers

    /// <summary>
    /// Sets the points of all results according to their score rank and the given distribution (index 0 = points for the best score).
    /// <br/>A score of 0 always gives 0 points and equal scores give equal points.
    /// </summary>
    protected static void AssignPointsByRank(List<PlayerMatchRound> results, List<int> distribution)
    {
        List<PlayerMatchRound> ascending = results.OrderBy(r => r.Score).ToList();
        int lastScore = -1;
        int lastPoints = -1;
        for (int reverseRank = 0; reverseRank < ascending.Count; reverseRank++)
        {
            PlayerMatchRound result = ascending[reverseRank];
            int rank = ascending.Count - reverseRank - 1;

            int points = rank < distribution.Count ? distribution[rank] : 0;
            if (result.Score == 0) points = 0;
            else if (result.Score == lastScore) points = lastPoints;

            result.SetPointsGained(points);
            lastScore = result.Score;
            lastPoints = points;
        }
    }

    #endregion

    #region Save / Load

    public MatchModeData ToData()
    {
        MatchModeData data = new MatchModeData();
        data.Def = Def.DefName;
        FillData(data);
        return data;
    }
    protected abstract void FillData(MatchModeData data);

    public static MatchMode LoadMatchMode(MatchModeData data)
    {
        MatchModeDef def = DefDatabase<MatchModeDef>.GetNamed(data.Def);
        MatchMode mode = (MatchMode)Activator.CreateInstance(def.WorkerClass, nonPublic: true);
        mode.LoadData(data);
        return mode;
    }
    protected abstract void LoadData(MatchModeData data);

    #endregion
}
