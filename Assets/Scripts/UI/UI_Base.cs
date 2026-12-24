using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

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

    public void DisplayTournament(Tournament t, bool showParticipants = false)
    {
        ReturnActions.Clear();
        DisplayScreen(TournamentScreen);
        TournamentScreen.DisplayTournament(t, showParticipants);
    }

    public void DisplayDashboard()
    {
        ReturnActions.Clear();
        DisplayScreen(DashboardScreen);
        Simulator.UpdateUI();
    }

    #region Navigation

    /// <summary>
    /// Actions that display the screens again that lead to the current profile page or match overview, so their back button can return step by step. The last one leads to the previous screen.
    /// <br/>Empty as long as neither a profile page nor a match has been opened from another page since the dashboard or a tournament was shown.
    /// </summary>
    private Stack<System.Action> ReturnActions = new Stack<System.Action>();

    public void DisplayPlayer(Player player)
    {
        ReturnActions.Push(GetReturnAction());
        ShowPlayer(player, showHistory: false);
    }

    /// <summary>
    /// Displays the page of the given nation or club.
    /// </summary>
    public void DisplayTeam(Team team)
    {
        ReturnActions.Push(GetReturnAction());
        ShowTeam(team, showHistory: false);
    }

    /// <summary>
    /// Displays the overview of a match from a profile page or the overview of its parent match. Its back button returns to that page instead of the tournament.
    /// </summary>
    public void DisplayMatchFromPage(Match match)
    {
        ReturnActions.Push(GetReturnAction());
        DisplayMatchOverviewScreen(match);
    }

    /// <summary>
    /// Returns from a profile page to the screen from which it was opened.
    /// </summary>
    public void GoBackFromProfile() => ReturnActions.Pop()();

    /// <summary>
    /// Returns from a match overview to the page from which it was opened, which is the tournament of the match unless it was opened from a profile page.
    /// </summary>
    public void GoBackFromMatch(Match match)
    {
        if (ReturnActions.Count > 0) ReturnActions.Pop()();
        else DisplayTournament(match.Tournament);
    }

    /// <summary>
    /// Returns an action that displays the current screen again, showing the same content at the same scroll position. Everything is refreshed since names can be changed on the profile pages.
    /// </summary>
    private System.Action GetReturnAction()
    {
        System.Action display;
        if (ActiveScreen == TournamentScreen)
        {
            Tournament tournament = TournamentScreen.Tournament;
            bool showParticipants = TournamentScreen.IsShowingParticipants;
            display = () => DisplayTournament(tournament, showParticipants);
        }
        else if (ActiveScreen == MatchOverviewScreen || ActiveScreen == Team1v1MatchOverviewScreen)
        {
            Match match = ActiveScreen == MatchOverviewScreen ? MatchOverviewScreen.Match : Team1v1MatchOverviewScreen.Match;
            display = () => DisplayMatchOverviewScreen(match);
        }
        else if (ActiveScreen == PlayerScreen)
        {
            Player player = PlayerScreen.Player;
            bool showHistory = PlayerScreen.IsShowingHistory;
            display = () => ShowPlayer(player, showHistory);
        }
        else if (ActiveScreen is UI_TeamScreen teamScreen)
        {
            Team team = teamScreen.Team;
            bool showHistory = teamScreen.IsShowingHistory;
            display = () => ShowTeam(team, showHistory);
        }
        else return DisplayDashboard;

        List<(ScrollRect scrollRect, Vector2 position)> scrollPositions = ActiveScreen.GetComponentsInChildren<ScrollRect>().Select(s => (s, s.content.anchoredPosition)).ToList();
        return () =>
        {
            display();
            Canvas.ForceUpdateCanvases(); // The content needs its final size before it can be scrolled
            foreach ((ScrollRect scrollRect, Vector2 position) in scrollPositions)
            {
                scrollRect.StopMovement();
                scrollRect.content.anchoredPosition = position;
            }
        };
    }

    private void ShowPlayer(Player player, bool showHistory)
    {
        DisplayScreen(PlayerScreen);
        PlayerScreen.DisplayPlayer(player, showHistory);
    }

    private void ShowTeam(Team team, bool showHistory)
    {
        UI_TeamScreen screen = team.IsClub ? ClubScreen : NationScreen;
        DisplayScreen(screen);
        screen.DisplayTeam(team, showHistory);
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
            BattleRoyaleSimulationScreen.DisplayAndSimulateMatch((TeamMatch)match);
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
