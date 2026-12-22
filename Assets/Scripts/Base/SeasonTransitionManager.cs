using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Handles everything that happens between two seasons: aging, skill drift, promotions and relegations, retirements,
/// revivals, new player generations, club transitions and setting up the leagues and tournaments of the new season.
/// </summary>
public static class SeasonTransitionManager
{
    // Promotions / relegations
    private const int NUM_GRAND_CHALLENGE_SWAPS = 5;
    private const int NUM_CHALLENGE_OPEN_SWAPS = 5;
    private const int NUM_OPEN_LEAGUE_RELEGATIONS = 10;

    // Refilling the open league spots of the relegated players
    private const int NUM_BEST_ELO_REVIVES = 2; // Best elo players without a league that get back into the open league.
    // All other spots get filled with new players.

    // New players that are generated each season without being added to any league
    private const int NUM_NEW_FREE_PLAYERS = 0;

    #region Start Season

    /// <summary>
    /// Creates the leagues of the current season and schedules all its tournaments.
    /// </summary>
    public static void StartSeason()
    {
        int season = Database.Season;

        // Create seasonal leagues
        AddNewLeague("Grand League", season, 0, GetLeaguePlayers(TournamentType.GrandLeague), numPromotions: 0, numRelegations: NUM_GRAND_CHALLENGE_SWAPS);
        AddNewLeague("Challenger League", season, 1, GetLeaguePlayers(TournamentType.ChallengeLeague), numPromotions: NUM_GRAND_CHALLENGE_SWAPS, numRelegations: NUM_CHALLENGE_OPEN_SWAPS);
        AddNewLeague("Open League", season, 2, GetLeaguePlayers(TournamentType.OpenLeague), numPromotions: NUM_CHALLENGE_OPEN_SWAPS, numRelegations: NUM_OPEN_LEAGUE_RELEGATIONS);

        // League tournaments
        ScheduleTournament(TournamentType.GrandLeague, 1, 10);
        ScheduleTournament(TournamentType.GrandLeague, 2, 10);
        ScheduleTournament(TournamentType.GrandLeague, 3, 10);
        ScheduleTournament(TournamentType.GrandLeague, 3, 14);
        ScheduleTournament(TournamentType.GrandLeague, 4, 4);

        ScheduleTournament(TournamentType.ChallengeLeague, 1, 6);
        ScheduleTournament(TournamentType.ChallengeLeague, 2, 6);
        ScheduleTournament(TournamentType.ChallengeLeague, 2, 14);
        ScheduleTournament(TournamentType.ChallengeLeague, 3, 6);
        ScheduleTournament(TournamentType.ChallengeLeague, 4, 3);

        ScheduleTournament(TournamentType.OpenLeague, 1, 2);
        ScheduleTournament(TournamentType.OpenLeague, 1, 14);
        ScheduleTournament(TournamentType.OpenLeague, 2, 2);
        ScheduleTournament(TournamentType.OpenLeague, 3, 2);
        ScheduleTournament(TournamentType.OpenLeague, 4, 2);

        // Cups
        ScheduleTournament(TournamentType.SeasonCup);
        ScheduleTournament(TournamentType.WorldCup);
        ScheduleTournament(TournamentType.BIGCup, quarter: 3, day: 1);

        // Battle Royale Club Championship
        ScheduleTournament(TournamentType.BRCC);
    }

    private static List<Player> GetLeaguePlayers(TournamentType league) => Database.ActivePlayers.Where(p => p.LeagueType == league).ToList();

    private static void AddNewLeague(string name, int season, int formatId, List<Player> players, int numPromotions, int numRelegations)
    {
        League newLeague = new League(name, season, formatId, players, numPromotions, numRelegations);
        Database.AddLeague(newLeague);
    }

    public static void ScheduleTournament(TournamentType type, int quarter = 0, int day = 0)
    {
        int season = Database.Season;

        Tournament newTournament;
        if (type == TournamentType.GrandLeague) newTournament = new Format_GrandLeague(season, quarter, day, Database.CurrentGrandLeague);
        else if (type == TournamentType.ChallengeLeague) newTournament = new Format_ChallengeLeague(season, quarter, day, Database.CurrentChallengeLeague);
        else if (type == TournamentType.OpenLeague) newTournament = new Format_OpenLeague(season, quarter, day, Database.CurrentOpenLeague);
        else if (type == TournamentType.SeasonCup) newTournament = new Format_SeasonCup(season);
        else if (type == TournamentType.WorldCup) newTournament = new Format_WorldCup(season);
        else if (type == TournamentType.BIGCup) newTournament = new Format_BigCup(season, quarter, day);
        else if (type == TournamentType.BRCC)
        {
            if (!Format_BRCC.CanBeHeld())
            {
                Debug.LogWarning($"The BRCC can't be held in season {season}: fewer than {Format_BRCC.MIN_PARTICIPANTS} clubs have {Format_BRCC.PLAYERS_PER_TEAM}+ players.");
                return;
            }
            newTournament = new Format_BRCC(season);
        }
        else throw new System.Exception("TournamentType " + type.ToString() + " not handled.");

        Database.AddTournament(newTournament);
        foreach (Match m in newTournament.Matches) Database.AddMatch(m);

        // The world cup creates its continental qualifiers itself
        if (newTournament is Format_WorldCup worldCup)
        {
            foreach (Format_WorldCupQualifier qualifier in worldCup.Qualifiers)
            {
                Database.AddTournament(qualifier);
                foreach (Match m in qualifier.Matches) Database.AddMatch(m);
            }
        }
    }

    #endregion

    #region End Season

    /// <summary>
    /// Wraps up the previous season. Database.Season must already be set to the new season.
    /// </summary>
    public static void EndSeason()
    {
        int previousSeason = Database.Season - 1;

        // Aging
        foreach (Player p in Database.ActivePlayers) p.Age++;

        // Skill drift
        Debug.Log("Shuffling skills and attributes of all players.");
        ApplyEndOfSeasonSkillDrift();

        // Promotions and relegations
        Debug.Log("Performing promotions and relegations.");
        List<Player> relegatedOpenLeaguePlayers = PerformPromotionsAndRelegations(previousSeason);

        // Retirements (only players without a league, so leagues are never affected)
        Debug.Log("Retiring players.");
        RetirePlayers();

        // Refill the open league: best elo players without a league first, the remaining spots with new players
        Debug.Log("Refilling the open league.");
        int numRevived = ReviveBestEloPlayers(NUM_BEST_ELO_REVIVES, excludedPlayers: relegatedOpenLeaguePlayers);
        int numNewLeaguePlayers = relegatedOpenLeaguePlayers.Count - numRevived;
        for (int i = 0; i < numNewLeaguePlayers; i++) AddRandomPlayer(league: TournamentType.OpenLeague);

        // New players outside of any league
        Debug.Log("Generating new players without a league.");
        for (int i = 0; i < NUM_NEW_FREE_PLAYERS; i++) AddRandomPlayer(league: TournamentType.None);

        // Clubs: create new clubs, release expiring contracts, transfer window
        Debug.Log("Performing club transitions.");
        ClubManager.OnSeasonTransition();
    }

    public static void ApplyEndOfSeasonSkillDrift()
    {
        foreach (Player p in Database.ActivePlayers) SkillDriftManager.ApplyEndOfSeasonDrift(p);
    }

    /// <summary>
    /// Moves players between the leagues based on the final standings of the given season.
    /// <br/>Returns the players that got relegated out of the open league.
    /// </summary>
    private static List<Player> PerformPromotionsAndRelegations(int season)
    {
        League grandLeague = Database.GetLeague(TournamentType.GrandLeague, season);
        League challengeLeague = Database.GetLeague(TournamentType.ChallengeLeague, season);
        League openLeague = Database.GetLeague(TournamentType.OpenLeague, season);

        foreach (Player p in GetRelegatedPlayers(grandLeague)) p.SetLeague(TournamentType.ChallengeLeague);

        foreach (Player p in GetPromotedPlayers(challengeLeague)) p.SetLeague(TournamentType.GrandLeague);
        foreach (Player p in GetRelegatedPlayers(challengeLeague)) p.SetLeague(TournamentType.OpenLeague);

        foreach (Player p in GetPromotedPlayers(openLeague)) p.SetLeague(TournamentType.ChallengeLeague);
        List<Player> relegatedOpenLeaguePlayers = GetRelegatedPlayers(openLeague);
        foreach (Player p in relegatedOpenLeaguePlayers) p.SetLeague(TournamentType.None);

        return relegatedOpenLeaguePlayers;
    }

    private static List<Player> GetPromotedPlayers(League league) => league.Ranking.Take(league.NumPromotions).ToList();
    private static List<Player> GetRelegatedPlayers(League league)
    {
        List<Player> ranking = league.Ranking;
        return ranking.Skip(ranking.Count - league.NumRelegations).ToList();
    }

    /// <summary>
    /// Retires all players without a league that reached their retirement age. Players in a league keep playing until they drop out of it.
    /// </summary>
    private static void RetirePlayers()
    {
        List<Player> retiringPlayers = Database.ActivePlayers.Where(p => p.LeagueType == TournamentType.None && p.Age >= p.AgeProfile.RetirementAge).ToList();
        foreach (Player p in retiringPlayers) p.Retire();
    }

    /// <summary>
    /// Puts the active players without a league with the highest elo into the open league. Returns how many players were revived.
    /// </summary>
    private static int ReviveBestEloPlayers(int amount, List<Player> excludedPlayers)
    {
        List<Player> playersToRevive = Database.ActivePlayers
            .Where(p => p.LeagueType == TournamentType.None && !excludedPlayers.Contains(p))
            .OrderByDescending(p => p.Elo)
            .Take(amount)
            .ToList();

        foreach (Player p in playersToRevive)
        {
            p.SetLeague(TournamentType.OpenLeague);
            Debug.Log($"Reviving inactive player {p} (elo {p.Elo}).");
        }
        if (playersToRevive.Count < amount) Debug.LogWarning($"Could only revive {playersToRevive.Count} of {amount} players.");

        return playersToRevive.Count;
    }

    #endregion

    #region Player Generation

    /// <summary>
    /// Generates a new random player with default rating, puts them into the given league and adds them to their national team.
    /// </summary>
    public static void AddRandomPlayer(string region = "", string continent = "", TournamentType league = TournamentType.OpenLeague)
    {
        Player newPlayer = PlayerGenerator.GenerateRandomPlayer(region, continent);
        newPlayer.SetLeague(league);
        Database.AddPlayer(newPlayer);

        // Add to country team
        Team nationalTeam = Database.GetNationalTeam(newPlayer.Country);
        if (nationalTeam == null) Database.AddTeam(new Team(newPlayer.Country));
        else nationalTeam.AddPlayer(newPlayer);

        Debug.Log($"{newPlayer} from {newPlayer.Country.Name} has been generated.");
    }

    #endregion
}
