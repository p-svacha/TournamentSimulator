using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// All participants compete in every skill once. Points are awarded based on the ranking within each skill.
/// <br/>In team matches, the team score of a round is the sum of the points of its players, and team points are awarded based on the ranking of team scores.
/// </summary>
public class MatchMode_Classic : MatchMode
{
    public override MatchModeDef Def => MatchModeDefOf.Classic;

    /// <summary>
    /// How the round points are distributed among the players based on ranks. Usually {1,0} in 2 player matches, or something like {10,6,4,3} else.
    /// </summary>
    public List<int> PointDistribution { get; private set; }

    /// <summary>
    /// How the round points are distributed among the teams based on team rank. Only used in team matches.
    /// </summary>
    public List<int> TeamPointDistribution { get; private set; }

    public MatchMode_Classic(List<int> pointDistribution, List<int> teamPointDistribution = null)
    {
        PointDistribution = pointDistribution;
        TeamPointDistribution = teamPointDistribution;
    }
    private MatchMode_Classic() { }

    protected override void Validate()
    {
        if (PointDistribution == null || PointDistribution.Count == 0) throw new Exception("Point distribution must be set in classic mode.");
        if (Match.IsTeamMatch && (TeamPointDistribution == null || TeamPointDistribution.Count == 0)) throw new Exception("Team point distribution must be set in classic team matches.");
    }

    #region Simulation

    public override int? TotalRounds => Match.Skills.Count;
    public override bool IsOver() => Match.Rounds.Count >= Match.Skills.Count;
    public override SkillDef GetNextRoundSkill() => Match.Skills[Match.Rounds.Count];
    public override List<MatchParticipant_Player> GetNextRoundParticipants() => new List<MatchParticipant_Player>(Match.PlayerParticipants);
    public override void AssignRoundPoints(List<PlayerMatchRound> results) => AssignPointsByRank(results, PointDistribution);

    #endregion

    #region Results

    public override int GetPlayerScore(MatchParticipant_Player participant) => Match.Rounds.Sum(r => r.GetPointsGained(participant.Player));

    public override List<MatchParticipant_Player> GetPlayerRanking()
    {
        return Match.PlayerParticipants.OrderByDescending(p => GetPlayerScore(p)).ThenByDescending(p => GetPlayerTiebreakerScore(p)).ToList();
    }

    public override int GetTeamScore(MatchParticipant_Team team) => Match.Rounds.Sum(r => GetRoundTeamPoints(r)[team]);

    /// <summary>
    /// Returns the accumulated team score of all rounds. Team score is the combined number of POINTS its players have made.
    /// </summary>
    public int GetTotalTeamScore(MatchParticipant_Team team) => Match.Rounds.Sum(r => GetRoundTeamScores(r)[team.Team]);

    public override List<MatchParticipant_Team> GetTeamRanking()
    {
        return TeamMatch.TeamParticipants.OrderByDescending(t => GetTeamScore(t)).ThenByDescending(t => GetTotalTeamScore(t)).ToList();
    }

    /// <summary>
    /// Returns the score that each team achieved in a round, ordered by score. The score is the cumulative amount of POINTS (not score!) of every player of that team.
    /// </summary>
    public Dictionary<Team, int> GetRoundTeamScores(MatchRound round)
    {
        Dictionary<Team, int> teamScores = TeamMatch.TeamParticipants.ToDictionary(t => t.Team, t => 0);
        foreach (PlayerMatchRound playerResult in round.PlayerResults)
        {
            Team team = TeamMatch.GetTeamOf(playerResult.Player);
            teamScores[team] += playerResult.PointsGained;
        }
        return teamScores.OrderByDescending(x => x.Value).ToDictionary(x => x.Key, x => x.Value);
    }

    /// <summary>
    /// Returns the points that each team achieved in a round. The points are awarded based on team score ranking.
    /// </summary>
    public Dictionary<MatchParticipant_Team, int> GetRoundTeamPoints(MatchRound round)
    {
        Dictionary<MatchParticipant_Team, int> teamPoints = TeamMatch.TeamParticipants.ToDictionary(t => t, t => 0);

        Dictionary<Team, int> teamScores = GetRoundTeamScores(round);
        List<Team> ascendingTeams = teamScores.Keys.Reverse().ToList();

        int lastScore = -1;
        int lastPoints = -1;
        for (int reverseRank = 0; reverseRank < ascendingTeams.Count; reverseRank++)
        {
            Team team = ascendingTeams[reverseRank];
            int score = teamScores[team];
            int rank = ascendingTeams.Count - reverseRank - 1;

            int points = rank < TeamPointDistribution.Count ? TeamPointDistribution[rank] : 0;
            if (score == 0) points = 0;
            else if (score == lastScore) points = lastPoints;

            teamPoints[TeamMatch.GetParticipant(team)] += points;
            lastScore = score;
            lastPoints = points;
        }

        return teamPoints;
    }

    #endregion

    #region Save / Load

    protected override void FillData(MatchModeData data)
    {
        data.PointDistribution = PointDistribution;
        data.TeamPointDistribution = TeamPointDistribution;
    }

    protected override void LoadData(MatchModeData data)
    {
        PointDistribution = data.PointDistribution;
        TeamPointDistribution = data.TeamPointDistribution;
    }

    #endregion
}
