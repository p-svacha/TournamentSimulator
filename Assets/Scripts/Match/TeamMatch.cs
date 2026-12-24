using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// A team vs team vs team ... vs team match.
/// </summary>
public class TeamMatch : Match
{
    public int NumTeams { get; private set; }
    public int NumPlayersPerTeam { get; private set; } // In engagements this is the size of the biggest team
    public List<MatchParticipant_Team> TeamParticipants { get; private set; }
    public int NumTeamParticipants => TeamParticipants.Count;


    public MatchParticipant_Team GetParticipant(Team t) => TeamParticipants.First(x => x.Team == t);
    public bool IncludesTeam(Team t) => TeamParticipants.Any(x => x.Team == t);
    public override int NumParticipants => TeamParticipants.Count;

    #region Before match

    // Create a new match with all attributes that are known from the start
    public TeamMatch(string name, Tournament tournament, int quarter, int day, MatchMode mode, int numTeams, int numPlayersPerTeam, TournamentGroup group = null)
        : base(name, tournament, quarter, day, mode, maxPlayers: numTeams * numPlayersPerTeam, minPlayers: numTeams * numPlayersPerTeam, group)
    {
        NumTeams = numTeams;
        NumPlayersPerTeam = numPlayersPerTeam;
        TeamParticipants = new List<MatchParticipant_Team>();
    }

    /// <summary>
    /// Creates an engagement, which is a match that is part of a battle royale match. The players are already known and the teams may have different amounts of them.
    /// </summary>
    public TeamMatch(string name, TeamMatch parentMatch, int orderIndex, MatchMode mode, Dictionary<Team, List<Player>> lineups, List<SkillDef> skills)
        : base(name, parentMatch.Tournament, parentMatch.Quarter, parentMatch.Day, mode, maxPlayers: lineups.Sum(l => l.Value.Count), parentMatch: parentMatch, orderIndex: orderIndex)
    {
        NumTeams = lineups.Count;
        NumPlayersPerTeam = lineups.Max(l => l.Value.Count);
        TeamParticipants = new List<MatchParticipant_Team>();
        Skills = new List<SkillDef>(skills);

        foreach (KeyValuePair<Team, List<Player>> lineup in lineups)
        {
            AddTeamToMatch(lineup.Key, seed: TeamParticipants.Count);
            foreach (Player p in lineup.Value) AddPlayerToMatch(p, seed: 0, lineup.Key);
        }
    }

    public override bool IsTeamMatch => true;

    public void AddTeamToMatch(Team t, int seed = 0)
    {
        if (IsDone) throw new System.Exception("Cannot add a team to match that is already done.");
        if (TeamParticipants.Count >= NumTeams) throw new System.Exception("Can't add a team to a match that is already full. (match has " + TeamParticipants.Count + "/" + NumTeams + " teams)");
        if (TeamParticipants.Any(x => x.Team == t)) throw new System.Exception("Can't add the same team to the match twice (" + t.Name + ")");

        TeamParticipants.Add(new MatchParticipant_Team(this, t, seed));
        t.AddMatch(this);
    }

    public override bool CanStartMatch()
    {
        if (!base.CanStartMatch()) return false;

        if (TeamParticipants.Count != NumTeams) return false; // wrong amount of teams
        return true;
    }

    public override void StartMatch()
    {
        foreach (MatchParticipant_Team teamParticipant in TeamParticipants)
            teamParticipant.SetPreMatchStats();

        base.StartMatch();
    }

    public override void OnDayStart()
    {
        base.OnDayStart();

        // Select the players that will play for each team
        foreach (MatchParticipant_Team teamParticipant in TeamParticipants)
        {
            List<Player> teamPlayers = teamParticipant.Team.GetPlayersForMatch(this);
            foreach (Player teamPlayer in teamPlayers)
            {
                AddPlayerToMatch(teamPlayer, seed: 0, teamParticipant.Team);
            }
        }

        if (TeamParticipants.Any(t => PlayerParticipants.Where(p => p.Team == t.Team).Count() != NumPlayersPerTeam))
            throw new System.Exception("Not all teams are exactly full"); // used as a fail-safe
    }

    #endregion

    #region After match

    protected override void SetDone()
    {
        MarkMatchAsDone();
        if (IsWrapper) RecordElos();
        else
        {
            AdjustTeamElos();
            AdjustPlayerElos();
        }

        if (IsEngagement)
        {
            Database.AddMatch(this);
            return; // Advancements and the tournament are handled by the parent match
        }

        SetTeamAdvancements();
        TryConcludeParents();
    }

    /// <summary>
    /// Stores the current elos as the elos after this match, without changing them. Used when they have already been changed by the engagements within this match.
    /// </summary>
    private void RecordElos()
    {
        foreach (MatchParticipant_Team t in TeamParticipants) t.SetEloAfterMatch(t.Team.Elo);
        foreach (MatchParticipant_Player p in PlayerParticipants) p.SetEloAfterMatch(p.Player.Elo);
    }

    private void AdjustTeamElos()
    {
        Dictionary<Team, int> newTeamElos = GetNewTeamEloRatings();
        foreach (KeyValuePair<Team, int> kvp in newTeamElos)
        {
            Team t = kvp.Key;
            int newElo = kvp.Value;

            GetParticipant(t).SetEloAfterMatch(newElo);
            t.SetElo(newElo);
        }
    }

    private void SetTeamAdvancements()
    {
        for (int i = 0; i < AdvancementsTargets.Count; i++)
        {
            MatchAdvancementTarget advancement = AdvancementsTargets[i];
            Team advancingTeam = GetTeamRanking()[advancement.SourceRank].Team;
            TeamMatch targetMatch = (TeamMatch)advancement.TargetMatch;
            Debug.Log(advancingTeam.Name + " is advancing to " + targetMatch.ToString());

            int targetSeed = advancement.TargetSeed;
            targetMatch.AddTeamToMatch(advancingTeam, targetSeed);
        }
    }

    private Dictionary<Team, int> GetNewTeamEloRatings()
    {
        List<MatchParticipant_Team> ranking = GetTeamRanking();

        Dictionary<Team, float> eloDeltas = ranking.Select(x => x.Team).ToDictionary(t => t, t => 0f);

        if (ranking.Count < 2) return ranking.ToDictionary(x => x.Team, x => x.Team.Elo); // No elo change if only 1 team

        float kBase = 20f;
        float kFactor = kBase / (ranking.Count - 1);  // Impact of each player-to-player comparison in a match is normalized by player count so match size doesn't have an impact on overall elo changes.

        // Calculate deltas
        for (int i = 0; i < ranking.Count; i++)
        {
            for (int j = i + 1; j < ranking.Count; j++)
            {
                // ranking[i] is the winner (higher rank), ranking[j] is the loser
                CalculatePairwiseTeamEloDelta(eloDeltas, ranking[i].Team, ranking[j].Team, kFactor);
            }
        }

        // Apply deltas to original ratings
        Dictionary<Team, int> finalRatings = new Dictionary<Team, int>();
        foreach (Team team in eloDeltas.Keys)
        {
            int originalElo = team.Elo;
            int change = Mathf.RoundToInt(eloDeltas[team]);
            finalRatings.Add(team, originalElo + change);
        }

        return finalRatings;
    }

    private void CalculatePairwiseTeamEloDelta(Dictionary<Team, float> deltas, Team winner, Team loser, float kFactor)
    {
        int eloWinner = winner.Elo;
        int eloLoser = loser.Elo;

        float expWinner = 1f / (1f + Mathf.Pow(10f, (eloLoser - eloWinner) / 400f));
        float expLoser = 1f / (1f + Mathf.Pow(10f, (eloWinner - eloLoser) / 400f));

        bool isDraw = false;
        if (IsEngagement) isDraw = GetTeamMatchScore(winner) == GetTeamMatchScore(loser);
        else if (NumTeams == 2) isDraw = IsDraw();

        if (isDraw)
        {
            deltas[winner] += kFactor * (0.5f - expWinner);
            deltas[loser] += kFactor * (0.5f - expLoser);
        }
        else
        {
            deltas[winner] += kFactor * (1f - expWinner);
            deltas[loser] += kFactor * (0f - expLoser);
        }
    }

    public override List<MatchParticipant_Player> GetPlayerSeeding()
    {
        return PlayerParticipants.OrderBy(x => GetParticipant(x.Team).Seed).ThenBy(x => x.Seed).ThenByDescending(x => x.EloBeforeMatch).ToList();
    }

    /// <summary>
    /// Returns the team ranking as a dictionary ordered by end score.
    /// </summary>
    public List<MatchParticipant_Team> GetTeamRanking()
    {
        if (IsDone)
        {
            if (CachedTeamRanking == null) CachedTeamRanking = Mode.GetTeamRanking();
            return new List<MatchParticipant_Team>(CachedTeamRanking);
        }
        if (IsRunning) return Mode.GetTeamRanking();
        else return GetTeamSeeding();
    }

    public int GetTeamMatchScore(Team team) => GetTeamMatchScore(GetParticipant(team));
    public int GetTeamMatchScore(MatchParticipant_Team team)
    {
        if (!IsDone) return Mode.GetTeamScore(team);
        if (CachedTeamScores == null) CachedTeamScores = new Dictionary<MatchParticipant_Team, int>();
        if (!CachedTeamScores.TryGetValue(team, out int score))
        {
            score = Mode.GetTeamScore(team);
            CachedTeamScores.Add(team, score);
        }
        return score;
    }

    // Result cache (see Match): team results never change once the match is done.
    private List<MatchParticipant_Team> CachedTeamRanking;
    private Dictionary<MatchParticipant_Team, int> CachedTeamScores;

    public List<MatchParticipant_Team> GetTeamSeeding()
    {
        return TeamParticipants.OrderBy(x => x.Seed).ThenByDescending(x => x.Team.Elo).ToList();
    }

    /// <summary>
    /// Returns the opponent team in a 1v1 match.
    /// </summary>
    public MatchParticipant_Team GetOpponent(Team team)
    {
        if (TeamParticipants.Count != 2) throw new System.Exception("Can only get opponent in a 1v1 match");

        return TeamParticipants.First(x => x != GetParticipant(team));
    }

    /// <summary>
    /// Returns the team of a player in this match.
    /// </summary>
    public Team GetTeamOf(Player p) => GetParticipant(p).Team;

    public List<Player> GetTeamMembersOf(Team t)
    {
        if (!IncludesTeam(t)) throw new System.Exception($"Team {t.Name} is not in this match.");

        return PlayerParticipants.Select(p => p.Player).Where(p => GetTeamOf(p) == t).ToList();
    }

    public bool IsDraw()
    {
        if (!IsDone) throw new System.Exception("Match has to be done to identify if it has been a draw.");
        if (TeamParticipants.Count != 2) throw new System.Exception("Draws are only possible for 1v1 matches.");

        if (Group == null && !IsEngagement) return false; // Matches outside of groups can never end in a draw, except engagements
        return GetTeamMatchScore(TeamParticipants[0]) == GetTeamMatchScore(TeamParticipants[1]);
    }

    /// <summary>
    /// Returns if the given team has won this match. Throws exception for none 1v1 matches.
    /// </summary>
    /// <param name="team"></param>
    /// <returns></returns>
    public bool IsWinner(Team team)
    {
        if (IsDraw()) return false;

        return GetTeamRanking().IndexOf(GetParticipant(team)) == 0;
    }

    #endregion

    #region Save / Load

    public override MatchData ToData()
    {
        MatchData data = base.ToData();
        data.NumTeams = NumTeams;
        data.NumPlayersPerTeam = NumPlayersPerTeam;
        data.TeamParticipants = TeamParticipants.Select(x => x.ToData()).ToList();
        return data;
    }

    public TeamMatch(MatchData data) : base(data)
    {
        NumTeams = data.NumTeams;
        NumPlayersPerTeam = data.NumPlayersPerTeam;
        TeamParticipants = data.TeamParticipants.Select(x => new MatchParticipant_Team(this, x)).ToList();

        foreach (MatchParticipant_Team t in TeamParticipants) t.Team.AddMatch(this);

        LoadMatchMode(data);
    }

    #endregion

}
