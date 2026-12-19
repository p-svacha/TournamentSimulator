using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;

public class TournamentSimulator : MonoBehaviour
{
    public static TournamentSimulator Instance;

    public const int DEFAULT_RATING = 5000;

    private const int NUM_GRAND_CHALLENGE_SWAPS = 5;
    private const int NUM_CHALLENGE_OPEN_SWAPS = 5;
    private const int NUM_OPEN_LEAGUE_RELEGATIONS = 10;

    private const int NUM_RANDOM_REVIVES = 2;
    private const int NUM_NEW_GENERATIONS = 7;

    [HideInInspector]
    public UI_Base UI;

    #region Init

    private void Awake()
    {
        Instance = this;
        Application.targetFrameRate = 60;
    }

    // Start is called before the first frame update
    void Start()
    {
        DefDatabaseRegistry.AddAllDefs();
        DefDatabaseRegistry.ResolveAllReferences();
        DefDatabaseRegistry.OnLoadingDone();

        Database.LoadData();
        PlayerGenerator.InitGenerator(Database.AllCountries);

        Database.ListCountriesByPlayerAmount();

        AddMissingPlayerSkills();
        AddMissingCountryTeams();
        // FlagImageScraper.DownloadAllFlagImages();

        UI = GetComponent<UI_Base>();
        UI.Init(this);
        UpdateUI();

        // ### TESTS
        // StartTestMatch();
        // StartBigTestMatch();
        // StartKnockoutTestMatch();
        // StartBattleRoyaleTestMatch();
        // StartBattleRoyaleTestTeamMatch();

        /*
        int n = 16;
        for (int i = 0; i < n; i++)
        {
            Debug.Log($"first match id for seed {i} = {SingleElimination.GetFirstMatchId(i, n)}");
        }

        int numQualified = 4;
        int groupSize = 4;
        int numPlayers = numQualified * groupSize;
        for (int seed = 0; seed < numPlayers; seed++)
        {
            Debug.Log($"Seed {seed} is assigned to group {SingleElimination.GetGroupForSeed(seed, numPlayers, numQualified)} with group seed {SingleElimination.GetSeedWithinGroup(seed, numPlayers, numQualified)}.");
        }
        */
    }

    private void AddMissingCountryTeams()
    {
        foreach(Country c in Database.AllCountries)
        {
            if (Database.AllTeams.Where(x => x.Country == c).Count() > 0) continue; // Country team already exists
            if (Database.AllPlayers.Where(x => x.Country == c).Count() == 0) continue; // No player with that country exists yet

            CreateNationalTeam(c);
        }
    }

    /// <summary>
    /// If a new SkillDef was added, randomized values will be added to all players that don't yet have it.
    /// </summary>
    private void AddMissingPlayerSkills()
    {
        foreach (SkillDef skillDef in DefDatabase<SkillDef>.AllDefs)
        {
            foreach (Player player in Database.AllPlayers)
            {
                if (!player.Skills.ContainsKey(skillDef))
                {
                    Skill skill = PlayerGenerator.GenerateNewRandomizedSkill(skillDef);
                    player.Skills.Add(skillDef, skill);
                }
            }
        }
    }

    private void CreateNationalTeam(Country c)
    {
        Team newCountryTeam = new Team(c);
        Database.AddTeam(newCountryTeam);
    }

    #endregion

    public void UpdateUI()
    {
        UI.UpdateTime();
        UI.DashboardScreen.Refresh();
    }


    public void GoToNextDay()
    {
        if(Database.Season == 0 && Database.Quarter == 0 && Database.Day == 0)
        {
            Database.Season = 1;
            Database.Quarter = 1;
            Database.Day = 1;
            StartSeason();
        }

        else if (Database.Quarter == Database.QUARTERS_PER_SEASON && Database.Day == Database.DAYS_PER_QUARTER)
        {
            Database.Season++;
            Database.Quarter = 1;
            Database.Day = 1;
            EndSeason();
            StartSeason();
        }
        else if (Database.Day == Database.DAYS_PER_QUARTER)
        {
            Database.Quarter++;
            Database.Day = 1;
        }
        else Database.Day++;

        OnDayStart();
        Save();
        UpdateUI();
    }
    public bool CanGoToNextDay()
    {
        return Database.AllMatches.Where(x => x.Tournament.Season == Database.Season && x.Quarter == Database.Quarter && x.Day == Database.Day && !x.IsDone).Count() == 0;
    }

    /// <summary>
    /// Gets executed whenever a new day has started.
    /// </summary>
    private void OnDayStart()
    {
        foreach (Tournament t in Database.AllTournaments.Where(t => t.StartsToday())) t.OnTournamentStart();
        foreach (Match m in Database.AllMatches.Where(x => x.IsToday)) m.OnDayStart();
    }

    #region Season Transition

    private void StartSeason()
    {
        // Create seasonal leagues
        List<Player> grandLeaguePlayers = new List<Player>();
        List<Player> challengeLeaguePlayers = new List<Player>();
        List<Player> openLeaguePlayers = new List<Player>();
        foreach (Player p in Database.AllPlayers)
        {
            if (p.LeagueType == TournamentType.GrandLeague) grandLeaguePlayers.Add(p);
            else if (p.LeagueType == TournamentType.ChallengeLeague) challengeLeaguePlayers.Add(p);
            else if (p.LeagueType == TournamentType.OpenLeague) openLeaguePlayers.Add(p);
        }
        AddNewLeague("Grand League", Database.Season, 0, grandLeaguePlayers, numPromotions: 0, numRelegations: NUM_GRAND_CHALLENGE_SWAPS);
        AddNewLeague("Challenger League", Database.Season, 1, challengeLeaguePlayers, numPromotions: NUM_GRAND_CHALLENGE_SWAPS, numRelegations: NUM_CHALLENGE_OPEN_SWAPS);
        AddNewLeague("Open League", Database.Season, 2, openLeaguePlayers, numPromotions: NUM_CHALLENGE_OPEN_SWAPS, numRelegations: NUM_OPEN_LEAGUE_RELEGATIONS);

        // Create league tournaments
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

        // Season Cup
        ScheduleTournament(TournamentType.SeasonCup);

        // World Cup
        ScheduleTournament(TournamentType.WorldCup);

        // BIG Cup
        ScheduleTournament(TournamentType.BIGCup, quarter: 3, day: 1);

        // Battle Royale Club Championship
        ScheduleTournament(TournamentType.BRCC);

        // Switch season view
        UI.DashboardScreen.RefreshDropdownOptions();
        UI.DashboardScreen.SelectSeason(Database.Season);

        Save();
    }

    private void AddNewLeague(string name, int season, int formatId, List<Player> players, int numPromotions, int numRelegations)
    {
        League newLeague = new League(name, season, formatId, players, numPromotions, numRelegations);
        Database.AddLeague(newLeague);
    }

    public void ScheduleTournament(TournamentType type, int quarter = 0, int day = 0)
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
        foreach (Match m in newTournament.Matches)
        {
            Database.AddMatch(m);
        }
    }

    public void EndSeason()
    {
        // Increment age of all players
        foreach (Player p in Database.AllPlayers) p.Age++;

        // Skill and attribute shuffle
        Debug.Log("Shuffling skills and attributes of all players.");
        AdjustAllSkillsOfAllPlayers_EndOfSeason();

        // Relegations
        Debug.Log("Performing relegations.");
        League greandLeague = Database.GetLeague(TournamentType.GrandLeague, Database.Season - 1);
        for(int i = greandLeague.Ranking.Count - greandLeague.NumRelegations; i < greandLeague.Ranking.Count; i++) greandLeague.Ranking[i].SetLeague(TournamentType.ChallengeLeague);

        League challengeLeague = Database.GetLeague(TournamentType.ChallengeLeague, Database.Season - 1);
        for(int i = 0; i < challengeLeague.NumPromotions; i++) challengeLeague.Ranking[i].SetLeague(TournamentType.GrandLeague);
        for (int i = challengeLeague.Ranking.Count - challengeLeague.NumRelegations; i < challengeLeague.Ranking.Count; i++) challengeLeague.Ranking[i].SetLeague(TournamentType.OpenLeague);

        League openLeague = Database.GetLeague(TournamentType.OpenLeague, Database.Season - 1);
        for (int i = 0; i < openLeague.NumPromotions; i++) openLeague.Ranking[i].SetLeague(TournamentType.ChallengeLeague);
        List<Player> eliminatedPlayers = new List<Player>();
        for (int i = openLeague.Ranking.Count - openLeague.NumRelegations; i < openLeague.Ranking.Count; i++)
        {
            eliminatedPlayers.Add(openLeague.Ranking[i]);
            openLeague.Ranking[i].SetLeague(TournamentType.None);
        }

        // Retirements
        Debug.Log("Retiring players.");
        int numRetiredLeaguePlayers = RetirePlayers(challengeLeague, openLeague);

        // Revive the top 2 inactive player with the most elo
        for (int i = 0; i < 2; i++) ReviveTopNoLeaguePlayer(eliminatedPlayers);

        // Revive 0 inactive players and put them into open league (only ones that haven't just been eliminated)
        Debug.Log("Reviving random inactive players.");
        for (int i = 0; i < 0; i++) ReviveRandomPlayer(excludedPlayers: eliminatedPlayers);

        // Add 8 completely new players to the open league
        Debug.Log("Generating new players for open league.");
        for (int i = 0; i < 8; i++) AddRandomPlayer(league: TournamentType.OpenLeague);

        // Replace retired league players so the leagues keep their size
        Debug.Log($"Generating {numRetiredLeaguePlayers} new players to replace retired league players.");
        for (int i = 0; i < numRetiredLeaguePlayers; i++) AddRandomPlayer(league: TournamentType.OpenLeague);

        /* FOR SEASON 8
        // Just once: Add 14 additional players so we get to exactly 128 players
        Debug.Log("Generating new players for divisibility.");
        for (int i = 0; i < 14; i++) AddRandomPlayer(league: TournamentType.None);

        // OR, force retire 2 worst players so we get to exactly 114 players. like this we could also test retirement system.

        // In the future (season 9+), always add exactly 16 new players per season
        */

        // Clubs: create new clubs, release expiring contracts, transfer window
        Debug.Log("Performing club transitions.");
        ClubManager.OnSeasonTransition();

        // Save
        Save();
    }

    public void AdjustAllSkillsOfAllPlayers_EndOfSeason()
    {
        foreach (Player p in Database.ActivePlayers) SkillDriftManager.ApplyEndOfSeasonDrift(p);
    }

    /// <summary>
    /// Retires all players that reached their retirement age and fills the spots they leave in the Grand and Challenger League with additional promotions.
    /// <br/>Returns how many of the retired players were in a league, since the Open League needs that many new players to keep its size.
    /// </summary>
    private int RetirePlayers(League previousChallengeLeague, League previousOpenLeague)
    {
        List<Player> retiringPlayers = Database.ActivePlayers.Where(p => p.Age >= p.AgeProfile.RetirementAge).ToList();
        int numRetiredLeaguePlayers = retiringPlayers.Count(p => p.LeagueType != TournamentType.None);

        int grandLeagueSize = Database.ActivePlayers.Count(p => p.LeagueType == TournamentType.GrandLeague);
        int challengeLeagueSize = Database.ActivePlayers.Count(p => p.LeagueType == TournamentType.ChallengeLeague);

        foreach (Player p in retiringPlayers) p.Retire();

        // Grand League first, so the promotions out of the Challenger League get refilled as well
        FillLeagueSpots(TournamentType.GrandLeague, grandLeagueSize, previousChallengeLeague);
        FillLeagueSpots(TournamentType.ChallengeLeague, challengeLeagueSize, previousOpenLeague);

        return numRetiredLeaguePlayers;
    }

    /// <summary>
    /// Promotes the best players of the league below (by last season's standings) that are still in it, until the given league has the given size again.
    /// </summary>
    private void FillLeagueSpots(TournamentType league, int size, League previousLowerLeague)
    {
        TournamentType lowerLeague = previousLowerLeague.LeagueType;
        int numOpenSpots = size - Database.ActivePlayers.Count(p => p.LeagueType == league);
        List<Player> promotedPlayers = previousLowerLeague.Ranking.Where(p => p.LeagueType == lowerLeague).Take(numOpenSpots).ToList();

        foreach (Player p in promotedPlayers)
        {
            p.SetLeague(league);
            Debug.Log($"{p} gets promoted to {league} to fill the spot of a retired player.");
        }
        if (promotedPlayers.Count < numOpenSpots) Debug.LogWarning($"Could only fill {promotedPlayers.Count} of {numOpenSpots} open spots in {league}.");
    }

    public void ReviveTopNoLeaguePlayer(List<Player> excludedPlayers)
    {
        Player playerToRevive = Database.AllPlayers.Where(x => x.LeagueType == TournamentType.None && !x.IsRetired && !excludedPlayers.Contains(x)).OrderByDescending(x => x.Elo).First();
        playerToRevive.SetLeague(TournamentType.OpenLeague);
        Debug.Log($"Reviving best inactive player: {playerToRevive.FirstName} {playerToRevive.LastName}");
    }

    public void ReviveRandomPlayer(List<Player> excludedPlayers)
    {
        List<Player> candidates = Database.AllPlayers.Where(x => x.LeagueType == TournamentType.None && !x.IsRetired && !excludedPlayers.Contains(x)).ToList();
        Player playerToRevive = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        playerToRevive.SetLeague(TournamentType.OpenLeague);
        Debug.Log(playerToRevive.ToString() + " has been revived.");
    }

    /// <summary>
    /// Generates a new random player with default rating and adds them to the lowest league with space.
    /// </summary>
    public void AddRandomPlayer(string region = "", string continent = "", TournamentType league = TournamentType.OpenLeague)
    {
        Player newPlayer = PlayerGenerator.GenerateRandomPlayer(region, continent);

        /* Old logic when there were few players
        int league = (Database.AllPlayers.Count / 24);
        if (league > 2) league = 2;
        newPlayer.SetLeague((TournamentType)league);
        */

        newPlayer.SetLeague(league);

        Database.AddPlayer(newPlayer);

        // Add to country team
        Team nationalTeam = Database.GetNationalTeam(newPlayer.Country);
        if (nationalTeam == null) CreateNationalTeam(newPlayer.Country);
        else nationalTeam.AddPlayer(newPlayer);

        Debug.Log($"{newPlayer} from {newPlayer.Country.Name} has been generated.");
    }

    #endregion

    #region Test

    private void StartTestMatch()
    {
        SoloMatch testMatch = new SoloMatch("Test", Database.AllTournaments.Last(), Database.Quarter, Database.Day, new MatchMode_Classic(new List<int>() { 5, 3, 1 }), maxPlayers: 3);
        testMatch.AddPlayerToMatch(Database.GetPlayer(0), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(1), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(2), 0);
        testMatch.StartSimulation(1.5f);
    }

    private void StartBigTestMatch()
    {
        SoloMatch testMatch = new SoloMatch("Test", Database.AllTournaments.Last(), Database.Quarter, Database.Day, new MatchMode_Classic(new List<int>() { 20,19,18,17,16,15,14,13,12,11,10,9,8,7,6,5,4,3,2,1 }), maxPlayers: 20);
        testMatch.AddPlayerToMatch(Database.GetPlayer(0), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(1), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(2), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(3), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(4), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(5), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(6), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(7), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(8), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(9), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(10), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(11), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(12), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(13), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(14), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(15), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(16), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(17), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(18), 0);
        testMatch.AddPlayerToMatch(Database.GetPlayer(19), 0);
        testMatch.StartSimulation(1.5f);
    }

    private void StartKnockoutTestMatch()
    {
        SoloMatch testMatch = new SoloMatch("Test", Database.AllTournaments.Last(), Database.Quarter, Database.Day, new MatchMode_Knockout(startingLives: 3, numLifeGainers: 1, numLifeLosers: 2), maxPlayers: 8);
        testMatch.AddPlayerToMatch(Database.GetPlayer(0));
        testMatch.AddPlayerToMatch(Database.GetPlayer(1));
        testMatch.AddPlayerToMatch(Database.GetPlayer(2));
        testMatch.AddPlayerToMatch(Database.GetPlayer(3));
        testMatch.AddPlayerToMatch(Database.GetPlayer(4));
        testMatch.AddPlayerToMatch(Database.GetPlayer(5));
        testMatch.AddPlayerToMatch(Database.GetPlayer(6));
        testMatch.AddPlayerToMatch(Database.GetPlayer(7));
        testMatch.StartSimulation(1.5f);
    }

    private void StartBattleRoyaleTestMatch()
    {
        SoloMatch testMatch = new SoloMatch("Battle Royale Test", Database.AllTournaments.Last(), Database.Quarter, Database.Day, new MatchMode_BattleRoyale(), maxPlayers: 16);
        foreach (Player p in Database.ActivePlayers.OrderByDescending(p => p.Elo).Take(16)) testMatch.AddPlayerToMatch(p);
        testMatch.StartSimulation(MatchModeDefOf.BattleRoyale.SimulationStepTime);
    }

    private void StartBattleRoyaleTestTeamMatch()
    {
        List<Team> clubs = Database.GetClubs().Where(c => c.ActivePlayers.Count >= 4).Take(4).ToList();
        TeamMatch testMatch = new TeamMatch("Battle Royale Team Test", Database.AllTournaments.Last(), Database.Quarter, Database.Day, new MatchMode_BattleRoyale(), numTeams: clubs.Count, numPlayersPerTeam: 4);
        foreach (Team club in clubs) testMatch.AddTeamToMatch(club);
        testMatch.OnDayStart(); // Selects the players of each team
        testMatch.StartSimulation(MatchModeDefOf.BattleRoyale.SimulationStepTime);
    }

    private void StartTestTeamMatch()
    {
        TeamMatch testMatch = new TeamMatch("Test Match", Database.AllTournaments.Last(), Database.Quarter, Database.Day, new MatchMode_Classic(new List<int>() { 4, 3, 2, 1 }, new List<int>() { 1, 0 }), numTeams: 2, numPlayersPerTeam: 2);
        testMatch.AddTeamToMatch(Database.GetNationalTeam(Database.GetCountry("Pakistan")), 0);
        testMatch.AddTeamToMatch(Database.GetNationalTeam(Database.GetCountry("Guatemala")), 0);
        //Database.Matches.Add(testMatch.Id, testMatch); // only uncomment if you want to save the match
        testMatch.StartSimulation(1.5f);
    }

    #endregion

    #region Save / Load

    /// <summary>
    /// Saves the current simulation state
    /// </summary>
    public void Save()
    {
        JsonUtilities.SaveData<SimulationData>(ToData(), "simulation_data");

        // Save a backup
        int rng = (int)(UnityEngine.Random.value * 15);
        string backupName = "simulation_data_backup_" + rng;
        JsonUtilities.SaveData<SimulationData>(ToData(), backupName);
    }

    public SimulationData ToData()
    {
        SimulationData data = new SimulationData();
        data.CurrentSeason = Database.Season;
        data.CurrentQuarter = Database.Quarter;
        data.CurrentDay = Database.Day;
        data.Players = Database.AllPlayers.Select(x => x.ToData()).ToList();
        data.Teams = Database.AllTeams.Select(x => x.ToData()).ToList();
        data.Leagues = Database.AllLeagues.Select(x => x.ToData()).ToList();
        data.Tournaments = Database.AllTournaments.Select(x => x.ToData()).ToList();
        data.Matches = Database.AllMatches.Select(x => x.ToData()).ToList();
        return data;
    }

    #endregion
}
