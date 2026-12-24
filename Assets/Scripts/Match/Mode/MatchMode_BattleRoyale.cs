using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// As long as 2 or more teams have players alive, random teams are drawn into engagements, which are full classic matches between some of their alive players.
/// <br/>All participating players are eliminated, except the ones of the winning team. Teams that tie for the win all survive.
/// <br/>The winning team gains 1 elimination point per eliminated player. If multiple teams survive they share the points equally (rounded up).
/// <br/>Additionally, placement points are awarded to each team based on when its last player falls. Alive teams already own the points of the worst placement they can still get.
/// <br/>The battle royale match itself is just a wrapper: rounds, elo and skill drift all happen in the engagements.
/// <br/>
/// <br/>The very first battle royale match (S8 BRCC, Match 1) was played with an older ruleset, where all fights were 1v1 duels that were part of the match itself. These duels are still loaded so the match stays as it was.
/// </summary>
public class MatchMode_BattleRoyale : MatchMode
{
    public override MatchModeDef Def => MatchModeDefOf.BattleRoyale;

    public static List<int> DefaultPlacementPoints => new List<int>() { 10, 6, 5, 4, 3, 2, 1, 1 };

    // Chances for the size of an engagement
    private static readonly Dictionary<int, int> NumTeamsWeights = new Dictionary<int, int>() { { 2, 65 }, { 3, 25 }, { 4, 10 } };
    private static readonly Dictionary<int, int> NumPlayersPerTeamWeights = new Dictionary<int, int>() { { 1, 40 }, { 2, 30 }, { 3, 20 }, { 4, 10 } };
    private const int MIN_ENGAGEMENT_SKILLS = 4;
    private const int MAX_ENGAGEMENT_SKILLS = 12;

    /// <summary>
    /// Placement points by final rank of a team (index 0 = winner). Ranks beyond the list get 0 points.
    /// </summary>
    public List<int> PlacementPoints { get; private set; }

    /// <summary>
    /// All engagements of this match in the order they were played.
    /// </summary>
    public List<TeamMatch> Engagements { get; private set; } = new List<TeamMatch>();

    /// <summary>
    /// The duels of a match that was played with the old ruleset. Empty for all other matches.
    /// </summary>
    public List<BattleRoyaleDuel> Duels { get; private set; } = new List<BattleRoyaleDuel>();
    private List<BattleRoyaleDuelData> LoadedDuelData;

    /// <summary>
    /// If true, this match was played with the old ruleset, where fights were 1v1 duels within the match instead of engagements.
    /// </summary>
    public bool IsDuelMatch => Duels.Count > 0;

    public override bool IsWrapper => !IsDuelMatch;

    public MatchMode_BattleRoyale(List<int> placementPoints = null)
    {
        PlacementPoints = placementPoints ?? DefaultPlacementPoints;
    }
    private MatchMode_BattleRoyale() { }

    protected override void Validate()
    {
        if (!Match.IsTeamMatch) throw new Exception("Battle royale mode only supports team matches.");
        if (PlacementPoints == null) throw new Exception("Placement points must be set in battle royale mode.");
    }

    #region Simulation

    /// <summary>
    /// The engagement that is currently being played, or null if none is running.
    /// </summary>
    public TeamMatch CurrentEngagement => (Engagements.Count > 0 && !Engagements.Last().IsDone) ? Engagements.Last() : null;

    public override bool IsOver() => CurrentEngagement == null && GetNumAliveTeams() < 2;

    /// <summary>
    /// Draws random alive teams and players and starts an engagement between them.
    /// </summary>
    public TeamMatch StartNextEngagement()
    {
        if (CurrentEngagement != null) throw new Exception("Can't start a new engagement while another one is running.");
        if (IsOver()) throw new Exception("Can't start a new engagement in a battle royale match that is over.");

        // Teams
        int numTeams = HelperFunctions.GetWeightedRandomElement(NumTeamsWeights);
        List<Team> teams = GetRandomElements(TeamMatch.TeamParticipants.Select(t => t.Team).Where(t => IsAlive(t)), numTeams);

        // Players. Teams that don't have enough players left take part with all they have.
        int numPlayersPerTeam = HelperFunctions.GetWeightedRandomElement(NumPlayersPerTeamWeights);
        Dictionary<Team, List<Player>> lineups = teams.ToDictionary(t => t, t => GetRandomElements(GetAlivePlayers(t), numPlayersPerTeam));

        // Skills
        int numSkills = UnityEngine.Random.Range(MIN_ENGAGEMENT_SKILLS, MAX_ENGAGEMENT_SKILLS + 1);
        List<SkillDef> skills = GetRandomElements(DefDatabase<SkillDef>.AllDefs, numSkills);

        // Match
        MatchMode_Classic mode = new MatchMode_Classic(GetEngagementPointDistribution(lineups.Sum(l => l.Value.Count)), GetEngagementTeamPointDistribution(teams.Count));
        int orderIndex = Engagements.Count;
        TeamMatch engagement = new TeamMatch($"{Match.Name}, Engagement {orderIndex + 1}", TeamMatch, orderIndex, mode, lineups, skills);
        Engagements.Add(engagement);
        engagement.StartMatch();
        return engagement;
    }

    private static List<T> GetRandomElements<T>(IEnumerable<T> elements, int amount) => elements.OrderBy(x => UnityEngine.Random.value).Take(amount).ToList();

    /// <summary>
    /// Only the better half of the players (rounded up) gets points in a round of an engagement. For example { 3, 2, 1, 0, 0 } for 5 players.
    /// </summary>
    public static List<int> GetEngagementPointDistribution(int numPlayers)
    {
        int numPlayersWithPoints = (numPlayers + 1) / 2;
        return Enumerable.Range(0, numPlayers).Select(rank => Mathf.Max(0, numPlayersWithPoints - rank)).ToList();
    }

    /// <summary>
    /// The last team gets 0 points in a round of an engagement, the others 1 more per rank. For example { 2, 1, 0 } for 3 teams.
    /// </summary>
    public static List<int> GetEngagementTeamPointDistribution(int numTeams) => Enumerable.Range(0, numTeams).Select(rank => numTeams - 1 - rank).ToList();

    // The rounds are played in the engagements
    public override SkillDef GetNextRoundSkill() => throw new NotSupportedException("Battle royale matches have no rounds, they are played in the engagements.");
    public override List<MatchParticipant_Player> GetNextRoundParticipants() => throw new NotSupportedException("Battle royale matches have no rounds, they are played in the engagements.");
    public override void AssignRoundPoints(List<PlayerMatchRound> results) => throw new NotSupportedException("Battle royale matches have no rounds, they are played in the engagements.");

    #endregion

    #region Eliminations

    /// <summary>
    /// The outcome of a finished engagement (or a duel in the old ruleset).
    /// </summary>
    public class FightResult
    {
        public TeamMatch Engagement; // Null for duels
        public List<Team> Survivors;
        public List<Player> EliminatedPlayers;
        public int PointsPerSurvivor; // Elimination points each surviving team gets
    }

    private List<FightResult> CachedFightResults;
    private int NumCachedFights;

    /// <summary>
    /// The results of all finished engagements (or duels) in the order they were played.
    /// </summary>
    private List<FightResult> FightResults
    {
        get
        {
            int numFights = IsDuelMatch ? Duels.Count : Engagements.Count(e => e.IsDone);
            if (CachedFightResults == null || NumCachedFights != numFights)
            {
                CachedFightResults = IsDuelMatch ? Duels.Where(d => !d.IsTie).Select(GetDuelResult).ToList() : Engagements.Where(e => e.IsDone).Select(GetEngagementResult).ToList();
                NumCachedFights = numFights;
            }
            return CachedFightResults;
        }
    }

    private FightResult GetDuelResult(BattleRoyaleDuel duel) => new FightResult()
    {
        Survivors = new List<Team>() { GetTeam(duel.Winner) },
        EliminatedPlayers = new List<Player>() { duel.Loser },
        PointsPerSurvivor = 1,
    };

    /// <summary>
    /// Returns who survived a finished engagement, who got eliminated and how many elimination points that gave.
    /// </summary>
    public static FightResult GetEngagementResult(TeamMatch engagement)
    {
        int bestScore = engagement.TeamParticipants.Max(t => engagement.GetTeamMatchScore(t));
        List<Team> survivors = engagement.TeamParticipants.Where(t => engagement.GetTeamMatchScore(t) == bestScore).Select(t => t.Team).ToList();
        List<Player> eliminated = engagement.PlayerParticipants.Where(p => !survivors.Contains(p.Team)).Select(p => p.Player).ToList();
        return new FightResult()
        {
            Engagement = engagement,
            Survivors = survivors,
            EliminatedPlayers = eliminated,
            PointsPerSurvivor = (eliminated.Count + survivors.Count - 1) / survivors.Count, // Shared equally, rounded up
        };
    }

    #endregion

    #region State

    private Team GetTeam(Player p) => Match.GetParticipant(p).Team;

    /// <summary>
    /// Returns all eliminated teams in the order they were eliminated. A team is eliminated when its last player falls.
    /// <br/>If multiple teams fall in the same engagement, the ones with fewer elimination points count as eliminated first, then the ones with the lower score in that engagement.
    /// </summary>
    public List<Team> GetTeamEliminationOrder()
    {
        List<Team> order = new List<Team>();
        Dictionary<Team, int> numAlive = TeamMatch.TeamParticipants.ToDictionary(t => t.Team, t => Match.PlayerParticipants.Count(p => p.Team == t.Team));
        foreach (FightResult fight in FightResults)
        {
            List<Team> fallenTeams = new List<Team>();
            foreach (Player p in fight.EliminatedPlayers)
            {
                Team team = GetTeam(p);
                numAlive[team]--;
                if (numAlive[team] == 0) fallenTeams.Add(team);
            }

            if (fallenTeams.Count > 1)
            {
                TeamMatch engagement = fight.Engagement;
                fallenTeams = fallenTeams
                    .OrderBy(t => GetTeamEliminationPoints(t))
                    .ThenBy(t => engagement.GetTeamMatchScore(t))
                    .ThenBy(t => ((MatchMode_Classic)engagement.Mode).GetTotalTeamScore(engagement.GetParticipant(t)))
                    .ToList();
            }
            order.AddRange(fallenTeams);
        }
        return order;
    }

    /// <summary>
    /// Returns the index of the fight the player was eliminated in, or -1 if they are still alive.
    /// </summary>
    private int GetEliminationIndex(Player p) => FightResults.FindIndex(f => f.EliminatedPlayers.Contains(p));

    public bool IsAlive(Player p) => GetEliminationIndex(p) == -1;
    public bool IsAlive(Team t) => Match.PlayerParticipants.Any(p => p.Team == t && IsAlive(p.Player));
    private List<Player> GetAlivePlayers(Team t) => Match.PlayerParticipants.Where(p => p.Team == t).Select(p => p.Player).Where(p => IsAlive(p)).ToList();
    public int GetNumAliveTeams() => TeamMatch.TeamParticipants.Count(t => IsAlive(t.Team));

    /// <summary>
    /// Returns how long a team survived, used for ranking. Higher is better. Teams that are still alive have the highest value.
    /// </summary>
    private int GetTeamSurvivalValue(Team t)
    {
        List<Team> order = GetTeamEliminationOrder();
        int index = order.IndexOf(t);
        return index == -1 ? order.Count : index;
    }

    /// <summary>
    /// Returns the placement points of a team. Teams that are still alive have the points of the worst placement they can still get.
    /// </summary>
    public int GetTeamPlacementPoints(Team t)
    {
        List<Team> order = GetTeamEliminationOrder();
        int index = order.IndexOf(t);
        int numTeams = TeamMatch.NumTeamParticipants;
        int rank = index != -1 ? numTeams - index - 1 : numTeams - order.Count - 1;
        return rank < PlacementPoints.Count ? PlacementPoints[rank] : 0;
    }

    public int GetTeamEliminationPoints(Team t) => FightResults.Where(f => f.Survivors.Contains(t)).Sum(f => f.PointsPerSurvivor);

    #endregion

    #region Results

    /// <summary>
    /// Points are only awarded to teams.
    /// </summary>
    public override int GetPlayerScore(MatchParticipant_Player participant) => 0;

    /// <summary>
    /// Players are ranked by how long they survived.
    /// </summary>
    public override List<MatchParticipant_Player> GetPlayerRanking()
    {
        return Match.PlayerParticipants.OrderByDescending(p => IsAlive(p.Player) ? int.MaxValue : GetEliminationIndex(p.Player)).ThenByDescending(p => GetTeamScore(TeamMatch.GetParticipant(p.Team))).ToList();
    }

    public override int GetTeamScore(MatchParticipant_Team team) => GetTeamEliminationPoints(team.Team) + GetTeamPlacementPoints(team.Team);

    public override List<MatchParticipant_Team> GetTeamRanking()
    {
        return TeamMatch.TeamParticipants.OrderByDescending(t => GetTeamScore(t)).ThenByDescending(t => GetTeamSurvivalValue(t.Team)).ToList();
    }

    #endregion

    #region Save / Load

    protected override void FillData(MatchModeData data)
    {
        // Engagements are saved as own matches
        data.PlacementPoints = PlacementPoints;
        data.Duels = IsDuelMatch ? Duels.Select(d => d.ToData()).ToList() : null;
    }

    protected override void LoadData(MatchModeData data)
    {
        PlacementPoints = data.PlacementPoints;
        LoadedDuelData = data.Duels;
    }

    protected override void OnSetMatch()
    {
        if (LoadedDuelData == null) return;
        Duels = LoadedDuelData.Select(d => new BattleRoyaleDuel(Match, d)).ToList();
        LoadedDuelData = null;
    }

    /// <summary>
    /// Reconnects a loaded engagement with this match.
    /// </summary>
    public void AddLoadedEngagement(TeamMatch engagement)
    {
        Engagements.Add(engagement);
        Engagements = Engagements.OrderBy(e => e.OrderIndex).ToList();
    }

    #endregion
}
