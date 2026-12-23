using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UI_Base : MonoBehaviour
{
    public static UI_Base Instance;

    [HideInInspector]
    public TournamentSimulator Simulator;

    public UI_Header Header;

    [Header("Screens")]
    public UI_DashboardScreen DashboardScreen;
    public UI_Tournament TournamentScreen;
    public UI_SoloFfaGameSimulationScreen GameSimulationScreen_SoloFreeForAll;
    public UI_1v1TeamGameSimulationScreen GameSimulationScreen_Team1v1;
    public UI_BattleRoyaleSimulationScreen BattleRoyaleSimulationScreen;

    public UI_MatchOverviewScreen MatchOverviewScreen;
    public UI_1v1TeamMatchOverviewScreen Team1v1MatchOverviewScreen;

    public UI_PlayerScreen PlayerScreen;
    public UI_NationScreen NationScreen;
    public UI_ClubScreen ClubScreen;

    private UI_Screen ActiveScreen;

    [Header("Popup")]
    public UI_Popup Popup;

    private void Awake()
    {
        Instance = this;
    }

    // Start is called before the first frame update
    public void Init(TournamentSimulator sim)
    {
        Simulator = sim;
        Popup.BaseUI = this;

        Header.Init(this);
        DashboardScreen.Init(this);
        TournamentScreen.Init(this);
        GameSimulationScreen_SoloFreeForAll.Init(this);
        GameSimulationScreen_Team1v1.Init(this);
        BattleRoyaleSimulationScreen.Init(this);
        MatchOverviewScreen.Init(this);
        Team1v1MatchOverviewScreen.Init(this);
        PlayerScreen.Init(this);
        NationScreen.Init(this);
        ClubScreen.Init(this);

        Popup.gameObject.SetActive(false);

        ActiveScreen = DashboardScreen;
    }

    public void UpdateTime()
    {
        Header.UpdateTime(Database.Season, Database.Quarter, Database.Day);
    }

    public void DisplayTournament(Tournament t)
    {
        DisplayScreen(TournamentScreen);
        TournamentScreen.DisplayTournament(t);
    }

    public void DisplayDashboard()
    {
        DisplayScreen(DashboardScreen);
        Simulator.UpdateUI();
    }

    #region Profile pages

    /// <summary>
    /// The profile pages that lead to the current one (which is the last entry), so the back button can return to them. Obj is a Player or Team.
    /// </summary>
    private List<(object obj, bool showHistory)> ProfileHistory = new List<(object obj, bool showHistory)>();

    public void DisplayPlayer(Player player) => OpenProfile(player);

    /// <summary>
    /// Displays the page of the given nation or club.
    /// </summary>
    public void DisplayTeam(Team team) => OpenProfile(team);

    private void OpenProfile(object obj)
    {
        if (ActiveScreen is UI_ProfileScreen current) ProfileHistory[ProfileHistory.Count - 1] = (ProfileHistory[ProfileHistory.Count - 1].obj, current.IsShowingHistory); // Remember the tab for when returning
        else ProfileHistory.Clear();

        ProfileHistory.Add((obj, false));
        DisplayCurrentProfile();
    }

    /// <summary>
    /// Returns to the previous profile page, or to the dashboard if there is none.
    /// </summary>
    public void GoBackFromProfile()
    {
        ProfileHistory.RemoveAt(ProfileHistory.Count - 1);
        if (ProfileHistory.Count == 0) DisplayDashboard();
        else DisplayCurrentProfile();
    }

    private void DisplayCurrentProfile()
    {
        (object obj, bool showHistory) = ProfileHistory[ProfileHistory.Count - 1];
        if (obj is Player player)
        {
            DisplayScreen(PlayerScreen);
            PlayerScreen.DisplayPlayer(player, showHistory);
        }
        else if (obj is Team team)
        {
            UI_TeamScreen screen = team.IsClub ? ClubScreen : NationScreen;
            DisplayScreen(screen);
            screen.DisplayTeam(team, showHistory);
        }
    }

    #endregion

    public void DisplayMatchOverviewScreen(Match match)
    {
        if (match.IsTeamMatch && ((TeamMatch)match).NumTeams == 2 && match.Mode is MatchMode_Classic)
        {
            DisplayScreen(Team1v1MatchOverviewScreen);
            Team1v1MatchOverviewScreen.DisplayMatch((TeamMatch)match);
        }
        else
        {
            DisplayScreen(MatchOverviewScreen);
            MatchOverviewScreen.DisplayMatch(match);
        }
    }

    public void StartMatchSimulation(Match match)
    {
        if (match.Mode is MatchMode_BattleRoyale)
        {
            DisplayScreen(BattleRoyaleSimulationScreen);
            BattleRoyaleSimulationScreen.DisplayAndSimulateMatch(match);
        }
        else if (match.IsTeamMatch)
        {
            DisplayScreen(GameSimulationScreen_Team1v1);
            GameSimulationScreen_Team1v1.DisplayAndSimulateMatch((TeamMatch)match);
        }
        else
        {
            DisplayScreen(GameSimulationScreen_SoloFreeForAll);
            GameSimulationScreen_SoloFreeForAll.DisplayAndSimulateMatch((SoloMatch)match);
        }

        Header.SimulationSpeedControl.Show();
    }



    private void DisplayScreen(UI_Screen screen)
    {
        // Hide tooltip
        UI_PlayerTooltip.Instance.Hide();
        UI_TeamTooltip.Instance.Hide();
        UI_ClubTooltip.Instance.Hide();
        UI_SimpleTooltip.HideTooltip();

        // Hide tabs of the previous screen, a screen with tabs shows its own when displayed
        Header.TabNavigationBar.Hide();

        // Hide simulation speed control, it is only shown again when a match simulation starts
        Header.SimulationSpeedControl.Hide();

        // Switch screen
        ActiveScreen.gameObject.SetActive(false);
        ActiveScreen = screen;
        ActiveScreen.gameObject.SetActive(true);
    }
}
