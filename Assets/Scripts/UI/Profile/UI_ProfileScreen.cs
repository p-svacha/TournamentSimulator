using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Base for the pages showing everything about a single object (player, nation or club), with a tab for the current state and a tab for the history.
/// <br/>Accessible from the dashboard, tournament participants, match overviews and other profile pages, but never from a running match.
/// </summary>
public abstract class UI_ProfileScreen : UI_Screen
{
    [Header("Elements")]
    public Button BackButton;
    public UI_ProfileHeader Header;
    public UI_TabManager TabManager;
    public UI_TabPanel OverviewPanel;
    public UI_TabPanel HistoryPanel;

    [Header("Overview")]
    public GameObject StatContainer;
    public GameObject MedalContainer;
    public TextMeshProUGUI NoMedalsText;

    [Header("History")]
    public UI_EloGraph EloGraph;
    public GameObject MatchContainer;

    [Header("Prefabs")]
    public UI_ProfileStatRow StatRowPrefab;
    public UI_PlayerMedal MedalPrefab;
    public UI_ProfileHistoryRow HistoryRowPrefab;
    public UI_ProfileMatchRow MatchRowPrefab;

    protected const int NUM_RECENT_MATCHES = 20;

    public bool IsShowingHistory => TabManager.ActivePanel == HistoryPanel;

    public override void Init(UI_Base baseUI)
    {
        base.Init(baseUI);

        BackButton.onClick.AddListener(BaseUI.GoBackFromProfile);
        TabManager.Init(BaseUI.Header.TabNavigationBar);
    }

    /// <summary>
    /// Shows and refreshes the page with the overview or history tab opened. The object to display needs to be set before.
    /// </summary>
    protected void Show(bool showHistory)
    {
        TabManager.ShowNavigation();
        TabManager.ShowPanel(showHistory ? HistoryPanel : OverviewPanel);
        Refresh();
        foreach (ScrollRect scrollRect in GetComponentsInChildren<ScrollRect>(true)) scrollRect.verticalNormalizedPosition = 1f;
    }

    protected abstract void Refresh();

    protected UI_ProfileStatRow AddStat(string label, string value, Sprite icon = null, Color? iconColor = null)
    {
        UI_ProfileStatRow row = Instantiate(StatRowPrefab, StatContainer.transform);
        row.Init(label, value, icon);
        row.Icon.color = iconColor ?? Color.white;
        return row;
    }

    /// <summary>
    /// Adds a stat that is a team. Clicking it opens the page of that team.
    /// </summary>
    protected void AddTeamStat(string label, string value, Team team)
    {
        UI_ProfileStatRow row = AddStat(label, value, team.FlagBig);
        Image background = row.GetComponent<Image>();
        ClickTarget.Attach(background, () => BaseUI.DisplayTeam(team));
        if (team.IsClub || team.GetMatches().Count > 0) TeamTooltipTarget.Attach(background, team); // Nations without matches have no rating yet
    }

    /// <summary>
    /// Returns "rank / total" of the object within the given ranking, or "-" if it is not part of it (like retired players).
    /// </summary>
    protected static string GetRankText<T>(List<T> ranking, T obj)
    {
        int index = ranking.IndexOf(obj);
        return index == -1 ? "-" : $"{index + 1} / {ranking.Count}";
    }

    protected static int GetPeakElo(List<EloGraphPoint> eloHistory, int currentElo) => eloHistory.Select(p => p.Elo).Append(currentElo).Max();

    /// <summary>
    /// Returns a graph point for the elo before the given match.
    /// </summary>
    protected static EloGraphPoint CreateEloPoint(int elo, Match match) => new EloGraphPoint(elo, match.Season, $"Before {match.Tournament.Name} | {match.Name}\n{match.DateString}");

    protected void RefreshMedals(List<MedalInfo> medals)
    {
        HelperFunctions.DestroyAllChildredImmediately(MedalContainer);
        foreach (MedalInfo medal in medals) Instantiate(MedalPrefab, MedalContainer.transform).Init(medal);
        NoMedalsText.gameObject.SetActive(medals.Count == 0);
    }

    /// <summary>
    /// Merges the given contracts, which need to be in chronological order, into uninterrupted stays of the same player at the same club.
    /// </summary>
    protected static List<(Player player, Team club, int start, int end)> GetClubStays(List<Contract> contracts)
    {
        List<(Player player, Team club, int start, int end)> stays = new List<(Player player, Team club, int start, int end)>();
        foreach (Contract contract in contracts)
        {
            int previous = stays.FindLastIndex(s => s.player == contract.Player && s.club == contract.Club);
            if (previous != -1 && contract.StartSeason <= stays[previous].end + 1) stays[previous] = (contract.Player, contract.Club, stays[previous].start, contract.EndSeason);
            else stays.Add((contract.Player, contract.Club, contract.StartSeason, contract.EndSeason));
        }
        return stays;
    }
}
