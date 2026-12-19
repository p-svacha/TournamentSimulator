using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// All participants start with a number of lives. Each round, the worst participants lose a life and the best ones may gain one. The skills are cycled until only one participant remains.
/// </summary>
public class MatchMode_Knockout : MatchMode
{
    public override MatchModeDef Def => MatchModeDefOf.Knockout;

    public int StartingLives { get; private set; }
    public int NumLifeGainers { get; private set; } // First x every round get back a life
    public int NumLifeLosers { get; private set; } // Last x every round lose a life

    public MatchMode_Knockout(int startingLives, int numLifeGainers, int numLifeLosers)
    {
        StartingLives = startingLives;
        NumLifeGainers = numLifeGainers;
        NumLifeLosers = numLifeLosers;
    }
    private MatchMode_Knockout() { }

    protected override void Validate()
    {
        if (StartingLives <= 0) throw new Exception("StartingLives must be greater than 0 in knockout mode.");
        if (NumLifeGainers >= NumLifeLosers) throw new Exception("More players have to lose a life than gain a life in knockout.");
    }

    #region Simulation

    public override bool IsOver() => GetRemainingParticipants().Count <= 1;
    public override SkillDef GetNextRoundSkill() => Match.Skills[Match.Rounds.Count % Match.Skills.Count]; // Cycle through skills
    public override List<MatchParticipant_Player> GetNextRoundParticipants() => GetRemainingParticipants();

    public override void AssignRoundPoints(List<PlayerMatchRound> results)
    {
        int numRemainingPlayers = results.Count;

        int numLifeGainers = NumLifeGainers;
        if (numLifeGainers >= numRemainingPlayers - 1) numLifeGainers = numRemainingPlayers - 2;

        int numLifeLosers = NumLifeLosers;
        if (numLifeLosers >= numRemainingPlayers) numLifeLosers = numRemainingPlayers - 1;

        List<PlayerMatchRound> ascending = results.OrderBy(r => r.Score).ToList();
        int lastScore = -1;
        int lastPoints = -1;
        for (int reverseRank = 0; reverseRank < ascending.Count; reverseRank++)
        {
            PlayerMatchRound result = ascending[reverseRank];
            int score = result.Score;
            int rank = ascending.Count - reverseRank - 1;

            int points = 0;
            if (score == 0) points = -1; // Always lose a life with a score of 0
            else if (reverseRank < numLifeLosers) points = -1; // Lose a life if in worst x
            else if (rank < numLifeGainers) points = 1; // Gain a life if in top x

            if (score != 0 && score == lastScore) points = lastPoints; // Same score should always result in same points

            result.SetPointsGained(points);
            lastScore = score;
            lastPoints = points;
        }
    }

    public List<MatchParticipant_Player> GetRemainingParticipants() => Match.PlayerParticipants.Where(p => GetPlayerScore(p) > 0).ToList();

    #endregion

    #region Results

    /// <summary>
    /// The score in knockout is the amount of lives left.
    /// </summary>
    public override int GetPlayerScore(MatchParticipant_Player participant) => StartingLives + Match.Rounds.Sum(r => r.GetPointsGained(participant.Player));

    public override List<MatchParticipant_Player> GetPlayerRanking()
    {
        return Match.PlayerParticipants.OrderByDescending(p => GetPlayerScore(p)).ThenByDescending(p => GetNumRoundsParticipated(p)).ThenByDescending(p => GetPlayerTiebreakerScore(p)).ToList();
    }

    #endregion

    #region Save / Load

    protected override void FillData(MatchModeData data)
    {
        data.KnockoutStartingLives = StartingLives;
        data.KnockoutNumLifeGainers = NumLifeGainers;
        data.KnockoutNumLifeLosers = NumLifeLosers;
    }

    protected override void LoadData(MatchModeData data)
    {
        StartingLives = data.KnockoutStartingLives;
        NumLifeGainers = data.KnockoutNumLifeGainers;
        NumLifeLosers = data.KnockoutNumLifeLosers;
    }

    #endregion
}
