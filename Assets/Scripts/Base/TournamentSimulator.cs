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

            Database.AddTeam(new Team(c));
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
            OnSeasonStart();
        }

        else if (Database.Quarter == Database.QUARTERS_PER_SEASON && Database.Day == Database.DAYS_PER_QUARTER)
        {
            Database.Season++;
            Database.Quarter = 1;
            Database.Day = 1;
            SeasonTransitionManager.EndSeason();
            OnSeasonStart();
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

    private void OnSeasonStart()
    {
        SeasonTransitionManager.StartSeason();

        // Switch season view
        UI.DashboardScreen.RefreshDropdownOptions();
        UI.DashboardScreen.SelectSeason(Database.Season);
    }

    /// <summary>
    /// Gets executed whenever a new day has started.
    /// </summary>
    private void OnDayStart()
    {
        foreach (Tournament t in Database.AllTournaments.Where(t => t.StartsToday())) t.OnTournamentStart();
        foreach (Match m in Database.AllMatches.Where(x => x.IsToday)) m.OnDayStart();
    }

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
    /// Saves the current simulation state (a backup copy is rotated automatically).
    /// </summary>
    public void Save()
    {
        System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
        SimulationData data = ToData();
        Debug.Log($"Collected save data in {stopwatch.ElapsedMilliseconds} ms.");

        JsonUtilities.SaveData(data, "simulation_data");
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
