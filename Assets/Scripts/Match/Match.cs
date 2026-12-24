using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A match is a single competition between a set of players (or teams) on a specific day.
/// <br/>Matches are made up of rounds, where in each round the values of a specific skill are pitted against each other.
/// <br/>The rules of the match (who plays in which round, how points are given, when it's over) are defined by its match mode.
/// </summary>
public abstract class Match
{
    // General
    public int Id { get; private set; }
    public string Name { get; private set; }
    public MatchMode Mode { get; private set; }
    public Tournament Tournament { get; private set; }
    public TournamentGroup Group { get; private set; }

    /// <summary>
    /// The match this match is part of (like the battle royale match of an engagement), or null for all normal matches. Child matches are not part of the match list of the tournament.
    /// </summary>
    public Match ParentMatch { get; private set; }
    private int? LoadedParentMatchId;
    public int OrderIndex { get; private set; } // Position within the parent match
    public bool IsEngagement => ParentMatch != null;

    /// <summary>
    /// If true, this match only wraps other matches. It does not count as a played match and gives no elo itself.
    /// </summary>
    public bool IsWrapper => Mode.IsWrapper;

    public int Quarter { get; private set; }
    public int Day { get; private set; }
    public int AbsoluteDay => Database.ToAbsoluteDay(Tournament.Season, Quarter, Day);
    public int Season => Tournament.Season;
    public string DateString => Database.GetDateString(Season, Quarter, Day);
    public abstract bool IsTeamMatch { get; }

    /// <summary>
    /// The country this match takes place in. Players from there (or nearby) get a bonus on all skills. Null for matches without a location.
    /// </summary>
    public Country Location { get; private set; }
    public int GetLocationBonus(Player p) => MatchLocation.GetBonus(Location, p);

    /// <summary>
    /// Overrides the location given by the tournament, for tournaments where the location depends on the participants of each match.
    /// </summary>
    public void SetLocation(Country location) => Location = location;

    // Rules
    public int MinPlayers { get; private set; } // How many players must be in the match at minimum for it to be able to start.
    public int MaxPlayers { get; private set; } // How many players can be in the match at maximum for it to be able to start.
    public int NumAdvancements => AdvancementsTargets == null ? 0 : AdvancementsTargets.Count;
    /// <summary>
    /// List containing all information about which ranks in this match advance to what matches with what seeds.
    /// </summary>
    public List<MatchAdvancementTarget> AdvancementsTargets { get; private set; }
    /// <summary>
    /// Contains all ranks where the advancement to the next round changes. For example if top 8 advance to the upper bracket and up to top 20 to lower, this would return { 7, 19 }.
    /// </summary>
    public List<int> AdvancementLimits { get; private set; }
    public List<MatchAdvancementTarget> IncomingAdvancements { get; set; }

    // State
    public bool IsDone { get; protected set; }
    public bool IsRunning { get; protected set; }
    public List<MatchParticipant_Player> PlayerParticipants { get; private set; }
    public MatchParticipant_Player GetParticipant(Player p) => PlayerParticipants.First(x => x.Player == p);
    private HashSet<Player> ParticipantPlayerSet = new HashSet<Player>();

    // Result cache: the results of a match never change once it is done, so they are computed once (lazily) and reused afterwards.
    private List<MatchParticipant_Player> CachedPlayerRanking;
    private Dictionary<MatchParticipant_Player, int> CachedPlayerScores;
    private Dictionary<MatchParticipant_Player, int> CachedPlayerTiebreakers;

    /// <summary>
    /// The complete set of skills that are competed on in this match. Set when the match starts.
    /// </summary>
    public List<SkillDef> Skills { get; protected set; }

    /// <summary>
    /// The set of match modifiers that are active in this match. Set when the match starts.
    /// </summary>
    public List<MatchModifier> Modifiers { get; private set; }

    /// <summary>
    /// All rounds that have been played in this match.
    /// </summary>
    public List<MatchRound> Rounds { get; private set; }


    #region Init / Before start

    // Create a new match with all attributes that are known from the start
    protected Match(string name, Tournament tournament, int quarter, int day, MatchMode mode, int maxPlayers, int minPlayers = -1, TournamentGroup group = null, Match parentMatch = null, int orderIndex = 0)
    {
        Id = Database.GetNewMatchId();
        Name = name;
        Tournament = tournament;
        Quarter = quarter;
        Day = day;
        MaxPlayers = maxPlayers;
        MinPlayers = minPlayers == -1 ? maxPlayers : minPlayers; // If min not explicitly set, set it the same as maximum
        Group = group;
        ParentMatch = parentMatch;
        OrderIndex = orderIndex;
        Location = parentMatch != null ? parentMatch.Location : tournament.GetLocationForMatch(quarter, day);

        PlayerParticipants = new List<MatchParticipant_Player>();
        AdvancementsTargets = new List<MatchAdvancementTarget>();
        IncomingAdvancements = new List<MatchAdvancementTarget>();
        AdvancementLimits = new List<int>();
        Skills = new List<SkillDef>();
        Modifiers = new List<MatchModifier>();
        Rounds = new List<MatchRound>();

        if (MinPlayers > MaxPlayers) throw new System.Exception($"minPlayers cannot be higher than maxPlayers. max: {MaxPlayers}, min: {MinPlayers}");
        if (MinPlayers == 0 || MinPlayers == 1) throw new System.Exception($"minPlayers cannot be 0 or 1. It is {MinPlayers}.");

        Mode = mode;
        Mode.SetMatch(this);
    }

    public void AddPlayerToMatch(Player p, int seed = 0, Team team = null)
    {
        if (IsDone) throw new System.Exception("Cannot add a player to match that is already done.");
        if (PlayerParticipants.Count >= MaxPlayers) throw new System.Exception("Can't add a player to a match that is already full. (match has " + PlayerParticipants.Count + "/" + MaxPlayers + " players)");
        if (PlayerParticipants.Any(x => x.Player == p)) throw new System.Exception("Can't add the same player to the match twice (" + p.Name + ")");

        PlayerParticipants.Add(new MatchParticipant_Player(this, p, seed, team));
        ParticipantPlayerSet.Add(p);
        p.AddMatch(this);
    }

    /// <summary>
    /// Starts the match and its simulation in the UI.
    /// </summary>
    public void StartSimulation()
    {
        StartMatch();
        UI_Base.Instance.StartMatchSimulation(this);
    }

    /// <summary>
    /// Adds advancement targets to this match that define which ranks will move on to which other matches with which seeds.
    /// <br/>All advancement targets added in one call are recoginzed as a "group", leading to the same category of matches.
    /// </summary>
    public void SetAdvancements(List<MatchAdvancementTarget> targets)
    {
        foreach(MatchAdvancementTarget target in targets)
        {
            // Validate
            if (target.SourceMatch != this) throw new System.Exception("Cannot add an advancement target that is not for this match.");
            if (AdvancementsTargets.Any(t => t.SourceRank == target.SourceRank)) throw new System.Exception("An advancement target for the same rank has already been set.");

            // Add
            AdvancementsTargets.Add(target);
        }

        // Add limit
        int maxRankToAdvance = targets.Max(t => t.SourceRank);
        if (maxRankToAdvance < MinPlayers - 1) AdvancementLimits.Add(maxRankToAdvance);
    }

    /// <summary>
    /// Short of way of setting advancement target matches for this match.
    /// List contains the LOCAL (within torunament) id of the match, the ranks according to the list index advance to.
    /// Seeds will be equivalent to rank if not set specifically.
    /// </summary>
    public void SetTargetMatches(List<int> targetMatchIds, List<int> targetMatchSeeds = null)
    {
        for (int i = 0; i < targetMatchIds.Count; i++)
        {
            int seed = i;
            if (targetMatchSeeds != null && i < targetMatchSeeds.Count) seed = targetMatchSeeds[i];
            MatchAdvancementTarget target = new MatchAdvancementTarget(this, i, Tournament.Matches[targetMatchIds[i]], seed);
            AdvancementsTargets.Add(target);
        }
    }

    public virtual bool CanStartMatch()
    {
        if (IsDone) return false; // match already done
        if (IsRunning) return false; // match already running
        if (PlayerParticipants.Count < MinPlayers) return false; // not enough players
        if (PlayerParticipants.Count > MaxPlayers) return false; // too many players
        if (!IsToday) return false; // match not today
        return true;
    }

    public bool IsToday => Database.Season == Season && Database.Quarter == Quarter && Database.Day == Day;

    /// <summary>
    /// Starts the match without displaying it.
    /// </summary>
    public virtual void StartMatch()
    {
        if (!CanStartMatch()) throw new System.Exception("Can't start a match that doesn't fulfill all starting requirements.");

        foreach (MatchParticipant_Player participant in PlayerParticipants) participant.SetPreMatchStats();

        // Generate set of skills
        if (!IsWrapper && !IsEngagement) // Wrappers have no rounds, engagements have their own skills set at creation
        {
            Modifiers = Tournament.Modifiers.Select(def => new MatchModifier(def)).ToList();
            Skills = new List<SkillDef>(Tournament.Skills);
            foreach (MatchModifier modifier in Modifiers) Skills.AddRange(modifier.Skills);
        }
        Rounds = new List<MatchRound>();

        IsRunning = true;
    }

    /// <summary>
    /// Gets executed when the day this match happens is starting.
    /// </summary>
    public virtual void OnDayStart() { }

    #endregion

    #region During Match

    /// <summary>
    /// Returns if all rounds of the match have been played according to its mode.
    /// </summary>
    public bool IsSimulationOver() => Mode.IsOver();

    /// <summary>
    /// Calculates the results of the next round according to the match mode. The round is not yet part of the match until ApplyRound is called.
    /// </summary>
    public MatchRound CreateNextRound()
    {
        if (!IsRunning) throw new System.Exception("Can't create a round for a match that is not running.");
        if (Mode.IsOver()) throw new System.Exception("Can't create a round for a match that is over.");

        List<MatchParticipant_Player> participants = Mode.GetNextRoundParticipants();
        SkillDef skill = Mode.GetNextRoundSkill();
        List<PlayerMatchRound> results = participants.Select(p => p.Player.GetMatchRoundResult(skill, GetLocationBonus(p.Player))).ToList();
        Mode.AssignRoundPoints(results);
        return new MatchRound(this, skill, results);
    }

    /// <summary>
    /// Adds a round to this match.
    /// </summary>
    public void ApplyRound(MatchRound round)
    {
        if (round.Match != this) throw new System.Exception("Can't apply a round of another match.");
        Rounds.Add(round);
        Mode.OnRoundApplied(round);
    }

    /// <summary>
    /// Gets called when the simulation of this match is done. Concludes the match and saves the simulation state.
    /// <br/>Engagements are not saved on their own, but together with their battle royale match once that is done.
    /// </summary>
    public void EndSimulation()
    {
        // Validate
        if (IsDone) throw new System.Exception("Can't end the simulation of a match that is already done.");
        if (!IsRunning) throw new System.Exception("Can't end the simulation of a match that is not running.");
        if (!Mode.IsOver()) throw new System.Exception("Can't end the simulation of a match that is not over.");

        // Adjust skill values of all players
        if (!IsWrapper)
        {
            foreach (MatchParticipant_Player playerParticipant in PlayerParticipants)
            {
                SkillDriftManager.ApplyEndOfMatchDrift(playerParticipant.Player);
            }
        }

        SetDone();
        if (!IsEngagement) TournamentSimulator.Instance.Save();
    }

    /// <summary>
    /// Ends the match, calculates the new elo ratings for all players and moves advancing players to the next matches.
    /// </summary>
    protected abstract void SetDone();

    protected void MarkMatchAsDone()
    {
        if (Rounds.Count == 0 && !IsWrapper) throw new System.Exception("Can't end a match without any rounds.");
        IsDone = true;
        IsRunning = false;
    }

    /// <summary>
    /// Checks if the group or torunament of this match is done if so concludes them.
    /// </summary>
    protected void TryConcludeParents()
    {
        if (Group != null && Group.IsDone) Group.Conclude();
        if (Tournament.Matches.All(x => x.IsDone)) Tournament.SetDone();
    }

    protected void AdjustPlayerElos()
    {
        Dictionary<Player, int> newEloRatings = GetNewPlayerEloRatings();
        foreach (KeyValuePair<Player, int> kvp in newEloRatings)
        {
            Player p = kvp.Key;
            int newElo = kvp.Value;

            GetParticipant(p).SetEloAfterMatch(newElo);
            p.SetElo(newElo);
        }
    }

    #endregion

    #region After Match

    private Dictionary<Player, int> GetNewPlayerEloRatings()
    {
        List<Player> ranking = PlayerRanking;

        if (ranking.Count < 2) return ranking.ToDictionary(p => p, p => p.Elo); // No elo change if only 1 player

        Dictionary<Player, float> eloDeltas = ranking.ToDictionary(p => p, p => 0f);

        float kBase = 20f;
        float kFactor = kBase / (ranking.Count - 1); // Impact of each player-to-player comparison in a match is normalized by player count so match size doesn't have an impact on overall elo changes.

        // Calculate deltas
        for (int i = 0; i < ranking.Count; i++)
        {
            for (int j = i + 1; j < ranking.Count; j++)
            {
                // i is higher rank (winner), j is lower rank (loser)
                CalculatePairwiseEloDelta(eloDeltas, ranking[i], ranking[j], kFactor);
            }
        }

        // Apply deltas to original ratings
        Dictionary<Player, int> finalRatings = new Dictionary<Player, int>();
        foreach (var p in ranking)
        {
            int originalElo = p.Elo;
            int change = Mathf.RoundToInt(eloDeltas[p]);
            finalRatings.Add(p, originalElo + change);
        }

        return finalRatings;
    }

    private void CalculatePairwiseEloDelta(Dictionary<Player, float> deltas, Player winner, Player loser, float kFactor)
    {
        // Get snapshot of current elo
        int eloWinner = winner.Elo;
        int eloLoser = loser.Elo;

        float expWinner = 1f / (1f + Mathf.Pow(10f, (eloLoser - eloWinner) / 400f));
        float expLoser = 1f / (1f + Mathf.Pow(10f, (eloWinner - eloLoser) / 400f));

        deltas[winner] += kFactor * (1 - expWinner);
        deltas[loser] += kFactor * (0 - expLoser);
    }

    /// <summary>
    /// Returns an a list of all match participants ordered by match result.
    /// </summary>
    public List<MatchParticipant_Player> GetPlayerRanking()
    {
        if (IsDone)
        {
            if (CachedPlayerRanking == null) CachedPlayerRanking = Mode.GetPlayerRanking();
            return new List<MatchParticipant_Player>(CachedPlayerRanking);
        }
        if (IsRunning) return Mode.GetPlayerRanking();
        else return GetPlayerSeeding();
    }
    public int GetPlayerMatchScore(MatchParticipant_Player player)
    {
        if (!IsDone) return Mode.GetPlayerScore(player);
        if (CachedPlayerScores == null) CachedPlayerScores = new Dictionary<MatchParticipant_Player, int>();
        if (!CachedPlayerScores.TryGetValue(player, out int score))
        {
            score = Mode.GetPlayerScore(player);
            CachedPlayerScores.Add(player, score);
        }
        return score;
    }
    public int GetPlayerMatchTiebreakerScore(MatchParticipant_Player player)
    {
        if (!IsDone) return Mode.GetPlayerTiebreakerScore(player);
        if (CachedPlayerTiebreakers == null) CachedPlayerTiebreakers = new Dictionary<MatchParticipant_Player, int>();
        if (!CachedPlayerTiebreakers.TryGetValue(player, out int score))
        {
            score = Mode.GetPlayerTiebreakerScore(player);
            CachedPlayerTiebreakers.Add(player, score);
        }
        return score;
    }

    public virtual List<MatchParticipant_Player> GetPlayerSeeding()
    {
        if (Tournament.League != null) return PlayerParticipants.OrderBy(x => x.Seed).ThenByDescending(x => Tournament.League.Standings[x.Player]).ThenByDescending(x => x.Player.Elo).ToList();
        else return PlayerParticipants.OrderBy(x => x.Seed).ThenByDescending(x => x.Player.Elo).ToList();
    }

    /// <summary>
    /// The amount of participating parties that are ranked. Equals the amount of players in a free for all match or the amount of teams in a team match.
    /// </summary>
    public abstract int NumParticipants { get; }

    public int NumPlayerParticipants => PlayerParticipants.Count;

    public List<Player> PlayerRanking => GetPlayerRanking().Select(x => x.Player).ToList();
    public Dictionary<int, List<Player>> GetPlayerRankingWithRanks()
    {
        Dictionary<int, List<Player>> dict = new Dictionary<int, List<Player>>();
        List<Player> ranking = PlayerRanking;
        for (int i = 0; i < ranking.Count; i++)
        {
            dict.Add(i, new List<Player>() { ranking[i] });
        }
        return dict;
    }

    public override string ToString() => Tournament.ToString() + " " + Name + " (" + Id + ")";

    #endregion

    #region Getters

    /// <summary>
    /// Returns if the given player is a participant of this match.
    /// </summary>
    public bool IsParticipant(Player player) => ParticipantPlayerSet.Contains(player);

    public int GetIdWithinTournament() => Tournament.Matches.IndexOf(this);

    #endregion

    #region Save / Load

    public virtual MatchData ToData()
    {
        MatchData data = new MatchData();
        data.Id = Id;
        data.Name = Name;
        data.IsTeamMatch = IsTeamMatch;
        data.TournamentId = Tournament.Id;
        data.ParentMatchId = ParentMatch == null ? (int?)null : ParentMatch.Id;
        data.OrderIndex = OrderIndex;
        data.GroupIndex = Group == null ? -1 : Tournament.Groups.IndexOf(Group);
        data.Quarter = Quarter;
        data.Day = Day;
        data.LocationCountryId = Location == null ? (int?)null : Location.Id;
        data.Mode = Mode.ToData();
        data.IsDone = IsDone;
        data.MinPlayers = MinPlayers;
        data.MaxPlayers = MaxPlayers;
        data.AdvancementTargets = AdvancementsTargets.Select(x => x.ToData()).ToList();
        data.AdvancementLimits = AdvancementLimits;
        data.Participants = PlayerParticipants.Select(x => x.ToData()).ToList();
        if (IsDone)
        {
            data.Skills = Skills.Select(s => s.DefName).ToList();
            data.Modifiers = Modifiers.Select(m => m.ToData()).ToList();
            data.Rounds = Rounds.Select(r => r.ToData()).ToList();
        }
        return data;
    }

    public static Match LoadMatch(MatchData data)
    {
        if (data.IsTeamMatch) return new TeamMatch(data);
        else return new SoloMatch(data);
    }
    protected Match(MatchData data)
    {
        Id = data.Id;
        Name = data.Name;
        Tournament = Database.GetTournament(data.TournamentId);
        LoadedParentMatchId = data.ParentMatchId;
        OrderIndex = data.OrderIndex;
        Group = data.GroupIndex == -1 ? null : Tournament.Groups[data.GroupIndex];
        Quarter = data.Quarter;
        Day = data.Day;
        Location = data.LocationCountryId.HasValue ? Database.GetCountry(data.LocationCountryId.Value) : null;
        MaxPlayers = data.MaxPlayers;
        MinPlayers = data.MinPlayers;
        AdvancementsTargets = data.AdvancementTargets.Select(x => new MatchAdvancementTarget(this, x)).ToList();
        AdvancementLimits = data.AdvancementLimits;
        IncomingAdvancements = new List<MatchAdvancementTarget>();
        IsDone = data.IsDone;
        PlayerParticipants = data.Participants.Select(x => new MatchParticipant_Player(this, x)).ToList();
        ParticipantPlayerSet = new HashSet<Player>(PlayerParticipants.Select(x => x.Player));
        Skills = data.Skills == null ? new List<SkillDef>() : data.Skills.Select(s => DefDatabase<SkillDef>.GetNamed(s)).ToList();
        Modifiers = data.Modifiers == null ? new List<MatchModifier>() : data.Modifiers.Select(m => new MatchModifier(m)).ToList();
        Rounds = data.Rounds == null ? new List<MatchRound>() : data.Rounds.Select(r => new MatchRound(this, r)).ToList();

        // References
        if (LoadedParentMatchId == null) Tournament.Matches.Add(this);
        foreach (var p in PlayerParticipants) p.Player.AddMatch(this);
        if (Group != null) Group.Matches.Add(this);
    }

    /// <summary>
    /// Gets called by subclasses at the end of loading, once all data the match mode might need is set.
    /// </summary>
    protected void LoadMatchMode(MatchData data)
    {
        Mode = MatchMode.LoadMatchMode(data.Mode);
        Mode.SetMatch(this);
    }

    public void OnLoadingDone()
    {
        foreach (MatchAdvancementTarget advTarget in AdvancementsTargets) advTarget.ResolveReferences();

        if (LoadedParentMatchId.HasValue)
        {
            ParentMatch = Database.GetMatch(LoadedParentMatchId.Value);
            ((MatchMode_BattleRoyale)ParentMatch.Mode).AddLoadedEngagement((TeamMatch)this);
        }
    }

    #endregion
}
