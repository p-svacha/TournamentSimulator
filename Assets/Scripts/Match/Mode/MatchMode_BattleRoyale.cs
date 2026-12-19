using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// As long as players from 2 or more sides (players in solo matches, teams in team matches) are alive, two random alive players from different sides play a full classic 1v1 (a duel).
/// <br/>The loser of a duel is eliminated and the winner gains 1 elimination point. A tie eliminates nobody and gives no points.
/// <br/>Additionally, placement points are awarded to each side based on when it was eliminated (in team matches, when its last player falls).
/// <br/>Solo: player score = elimination points + placement points.
/// <br/>Team: player score = elimination points, team score = elimination points of all its players + team placement points.
/// </summary>
public class MatchMode_BattleRoyale : MatchMode
{
    public override MatchModeDef Def => MatchModeDefOf.BattleRoyale;

    public static List<int> DefaultPlacementPoints => new List<int>() { 10, 6, 5, 4, 3, 2, 1, 1 };
    private static readonly List<int> DuelPointDistribution = new List<int>() { 1, 0 };

    /// <summary>
    /// Placement points by final rank of a side (index 0 = winner). Ranks beyond the list get 0 points.
    /// </summary>
    public List<int> PlacementPoints { get; private set; }

    /// <summary>
    /// All duels of this match in the order they were played.
    /// </summary>
    public List<BattleRoyaleDuel> Duels { get; private set; }

    private List<BattleRoyaleDuelData> LoadedDuelData;

    public MatchMode_BattleRoyale(List<int> placementPoints = null)
    {
        PlacementPoints = placementPoints ?? DefaultPlacementPoints;
        Duels = new List<BattleRoyaleDuel>();
    }
    private MatchMode_BattleRoyale() { }

    protected override void Validate()
    {
        if (PlacementPoints == null) throw new Exception("Placement points must be set in battle royale mode.");
    }

    private bool IsTeamMode => Match.IsTeamMatch;

    #region Simulation

    /// <summary>
    /// The duel that is currently being played, or null if no duel is running.
    /// </summary>
    public BattleRoyaleDuel CurrentDuel => (Duels.Count > 0 && !Duels.Last().IsDone) ? Duels.Last() : null;

    public override bool IsOver() => CurrentDuel == null && GetNumAliveSides() < 2;

    /// <summary>
    /// Picks a random pair of alive players (from different teams in team matches) and starts a duel between them.
    /// </summary>
    public BattleRoyaleDuel StartNextDuel()
    {
        if (CurrentDuel != null) throw new Exception("Can't start a new duel while another one is running.");
        if (IsOver()) throw new Exception("Can't start a new duel in a battle royale match that is over.");

        List<Player> alive = GetAlivePlayers();
        List<(Player, Player)> candidates = new List<(Player, Player)>();
        for (int i = 0; i < alive.Count; i++)
        {
            for (int j = i + 1; j < alive.Count; j++)
            {
                if (IsTeamMode && GetTeam(alive[i]) == GetTeam(alive[j])) continue;
                candidates.Add((alive[i], alive[j]));
            }
        }

        (Player a, Player b) = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        if (UnityEngine.Random.value < 0.5f) (a, b) = (b, a);

        BattleRoyaleDuel duel = new BattleRoyaleDuel(Match, a, b);
        Duels.Add(duel);
        return duel;
    }

    public override SkillDef GetNextRoundSkill()
    {
        int roundIndex = CurrentDuel == null ? 0 : CurrentDuel.NumRounds;
        return Match.Skills[roundIndex];
    }

    public override List<MatchParticipant_Player> GetNextRoundParticipants()
    {
        if (CurrentDuel == null) StartNextDuel();
        return CurrentDuel.Players.Select(p => Match.GetParticipant(p)).ToList();
    }

    public override void AssignRoundPoints(List<PlayerMatchRound> results) => AssignPointsByRank(results, DuelPointDistribution);

    public override void OnRoundApplied(MatchRound round)
    {
        BattleRoyaleDuel duel = CurrentDuel;
        duel.OnRoundAdded();
        if (duel.NumRounds >= Match.Skills.Count) duel.Conclude();
    }

    #endregion

    #region State

    private Team GetTeam(Player p) => Match.GetParticipant(p).Team;

    /// <summary>
    /// Returns all eliminated players in the order they were eliminated.
    /// </summary>
    public List<Player> GetEliminationOrder() => Duels.Where(d => d.IsDone && !d.IsTie).Select(d => d.Loser).ToList();

    /// <summary>
    /// Returns all eliminated teams in the order they were eliminated. A team is eliminated when its last player falls.
    /// </summary>
    public List<Team> GetTeamEliminationOrder()
    {
        List<Team> order = new List<Team>();
        Dictionary<Team, int> numAlive = TeamMatch.TeamParticipants.ToDictionary(t => t.Team, t => Match.PlayerParticipants.Count(p => p.Team == t.Team));
        foreach (Player p in GetEliminationOrder())
        {
            Team team = GetTeam(p);
            numAlive[team]--;
            if (numAlive[team] == 0) order.Add(team);
        }
        return order;
    }

    public bool IsAlive(Player p) => !Duels.Any(d => d.IsDone && d.Loser == p);
    public bool IsAlive(Team t) => Match.PlayerParticipants.Any(p => p.Team == t && IsAlive(p.Player));
    public List<Player> GetAlivePlayers() => Match.PlayerParticipants.Select(p => p.Player).Where(p => IsAlive(p)).ToList();
    public int GetNumAliveSides() => IsTeamMode ? TeamMatch.TeamParticipants.Count(t => IsAlive(t.Team)) : GetAlivePlayers().Count;

    /// <summary>
    /// Returns the amount of duels the given player has won.
    /// </summary>
    public int GetEliminationPoints(Player p) => Duels.Count(d => d.IsDone && d.Winner == p);

    /// <summary>
    /// Returns how long a player survived, used for ranking. Higher is better. Players that are still alive have the highest value.
    /// </summary>
    public int GetSurvivalValue(Player p)
    {
        List<Player> order = GetEliminationOrder();
        int index = order.IndexOf(p);
        return index == -1 ? order.Count : index;
    }

    /// <summary>
    /// Returns how long a team survived, used for ranking. Higher is better. Teams that are still alive have the highest value.
    /// </summary>
    public int GetTeamSurvivalValue(Team t)
    {
        List<Team> order = GetTeamEliminationOrder();
        int index = order.IndexOf(t);
        return index == -1 ? order.Count : index;
    }

    /// <summary>
    /// Returns the final rank (0 = winner) a side has secured, or null if it is not known yet.
    /// </summary>
    private int? GetPlacementRank(int eliminationIndex, int numSides)
    {
        if (eliminationIndex != -1) return numSides - eliminationIndex - 1;
        if (IsOver()) return 0; // Last one standing
        return null;
    }

    private int GetPointsForPlacement(int? rank)
    {
        if (rank == null) return 0;
        return rank.Value < PlacementPoints.Count ? PlacementPoints[rank.Value] : 0;
    }

    /// <summary>
    /// Returns the placement points of a player in a solo match. 0 as long as the player is alive and the match is not over.
    /// </summary>
    public int GetPlacementPoints(Player p)
    {
        if (IsTeamMode) return 0; // Placement points go to the team in team matches
        return GetPointsForPlacement(GetPlacementRank(GetEliminationOrder().IndexOf(p), Match.NumPlayerParticipants));
    }

    /// <summary>
    /// Returns the placement points of a team. 0 as long as the team is alive and the match is not over.
    /// </summary>
    public int GetTeamPlacementPoints(Team t) => GetPointsForPlacement(GetPlacementRank(GetTeamEliminationOrder().IndexOf(t), TeamMatch.NumTeamParticipants));

    public int GetTeamEliminationPoints(Team t) => Match.PlayerParticipants.Where(p => p.Team == t).Sum(p => GetEliminationPoints(p.Player));

    #endregion

    #region Results

    public override int GetPlayerScore(MatchParticipant_Player participant) => GetEliminationPoints(participant.Player) + GetPlacementPoints(participant.Player);

    /// <summary>
    /// Solo: ranked by score, then by how long they survived.
    /// <br/>Team: ranked by order of elimination, then by elimination points.
    /// </summary>
    public override List<MatchParticipant_Player> GetPlayerRanking()
    {
        if (IsTeamMode) return Match.PlayerParticipants.OrderByDescending(p => GetSurvivalValue(p.Player)).ThenByDescending(p => GetEliminationPoints(p.Player)).ThenByDescending(p => GetPlayerTiebreakerScore(p)).ToList();
        else return Match.PlayerParticipants.OrderByDescending(p => GetPlayerScore(p)).ThenByDescending(p => GetSurvivalValue(p.Player)).ThenByDescending(p => GetPlayerTiebreakerScore(p)).ToList();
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
        data.PlacementPoints = PlacementPoints;
        data.Duels = Duels.Select(d => d.ToData()).ToList();
    }

    protected override void LoadData(MatchModeData data)
    {
        PlacementPoints = data.PlacementPoints;
        LoadedDuelData = data.Duels ?? new List<BattleRoyaleDuelData>();
    }

    protected override void OnSetMatch()
    {
        if (LoadedDuelData != null)
        {
            Duels = LoadedDuelData.Select(d => new BattleRoyaleDuel(Match, d)).ToList();
            LoadedDuelData = null;
        }
    }

    #endregion
}
