using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Battle Royale Club Championship: the top clubs play a series of battle royale team matches spread across the season.
/// <br/>All clubs take part in every match. The tournament result is the sum of the scores of all matches.
/// </summary>
public class Format_BRCC : Tournament
{
    public const int MAX_PARTICIPANTS = 16;
    public const int MIN_PARTICIPANTS = 3; // Medals need at least 3 ranks
    public const int PLAYERS_PER_TEAM = 4;

    /// <summary>
    /// The days (quarter, day) the matches take place on. Chosen to avoid days of other tournaments where possible.
    /// </summary>
    private static readonly (int quarter, int day)[] MatchDays =
    {
        (1, 4), (1, 8), (1, 12),
        (2, 3), (2, 7), (2, 11), (2, 15),
        (3, 4), (3, 8), (3, 11), (3, 15),
        (4, 1), (4, 12), (4, 13), (4, 15),
    };
    public static int NumMatches => MatchDays.Length;

    // Each match day takes place in a different random country
    private readonly Dictionary<int, Country> MatchDayLocations = new Dictionary<int, Country>();

    public Format_BRCC(TournamentData data) : base(data) { }
    public Format_BRCC(int season) : base(TournamentType.BRCC, season)
    {
        NumPlayersPerTeam = PLAYERS_PER_TEAM;
        Name = "S" + season + " BRCC";

        Teams = GetEligibleClubs().Take(MAX_PARTICIPANTS).ToList();
        if (Teams.Count < MIN_PARTICIPANTS) throw new System.Exception($"Not enough clubs with {PLAYERS_PER_TEAM}+ players for the BRCC ({Teams.Count}/{MIN_PARTICIPANTS}).");

        Groups = new List<TournamentGroup>();
        Matches = new List<Match>();
        for (int i = 0; i < MatchDays.Length; i++)
        {
            TeamMatch match = new TeamMatch("Match " + (i + 1), this, MatchDays[i].quarter, MatchDays[i].day, new MatchMode_BattleRoyale(), numTeams: Teams.Count, numPlayersPerTeam: PLAYERS_PER_TEAM);
            for (int seed = 0; seed < Teams.Count; seed++) match.AddTeamToMatch(Teams[seed], seed);
            Matches.Add(match);
        }
    }

    /// <summary>
    /// Returns all clubs that have enough players to take part, ordered by club elo (average player elo as tiebreaker).
    /// <br/>Rosters only change at the season transition, so clubs eligible at the start of the season stay eligible for all matches.
    /// </summary>
    public static List<Team> GetEligibleClubs() => Database.GetClubEloRanking().Where(c => c.ActivePlayers.Count >= PLAYERS_PER_TEAM).ToList();

    public static bool CanBeHeld() => GetEligibleClubs().Count >= MIN_PARTICIPANTS;

    public override string GetQualificationLabel(Team t) => "Seed " + (Teams.IndexOf(t) + 1);

    protected override Country ChooseLocation() => null; // Location differs per match day

    public override Country GetLocationForMatch(int quarter, int day)
    {
        int absoluteDay = Database.ToAbsoluteDay(Season, quarter, day);
        if (!MatchDayLocations.TryGetValue(absoluteDay, out Country location))
        {
            location = MatchLocation.GetRandomLocation(excluded: MatchDayLocations.Values);
            MatchDayLocations.Add(absoluteDay, location);
        }
        return location;
    }

    public override string GetMatchDayTitle(int index) => $"Match {index + 1}/{Matches.Count}";

    #region Standings

    public class Standing
    {
        public Team Team;
        public int Score;
        public int Eliminations;
        public int MatchWins;
        public int NumMatchesPlayed;
    }

    /// <summary>
    /// Returns the current standings of all clubs, ordered by total score, then eliminations, then match wins, then club elo.
    /// </summary>
    /// <param name="includeRunningMatch">If true, the current score of a match that is being played right now is included.</param>
    public List<Standing> GetStandings(bool includeRunningMatch = false)
    {
        List<TeamMatch> countedMatches = Matches.Where(m => m.IsDone || (includeRunningMatch && m.IsRunning)).Cast<TeamMatch>().ToList();
        List<Standing> standings = new List<Standing>();
        foreach (Team team in Teams)
        {
            Standing s = new Standing() { Team = team };
            foreach (TeamMatch m in countedMatches.Where(m => m.IncludesTeam(team)))
            {
                MatchMode_BattleRoyale mode = (MatchMode_BattleRoyale)m.Mode;
                s.Score += m.GetTeamMatchScore(team);
                s.Eliminations += mode.GetTeamEliminationPoints(team);
                if (!m.IsDone) continue; // The current leader has not won the match yet
                if (m.GetTeamRanking()[0].Team == team) s.MatchWins++;
                s.NumMatchesPlayed++;
            }
            standings.Add(s);
        }
        return standings.OrderByDescending(s => s.Score).ThenByDescending(s => s.Eliminations).ThenByDescending(s => s.MatchWins).ThenByDescending(s => s.Team.Elo).ToList();
    }

    public override Dictionary<int, List<Team>> TeamRanking
    {
        get
        {
            List<Standing> standings = GetStandings();
            Dictionary<int, List<Team>> ranking = new Dictionary<int, List<Team>>();
            for (int i = 0; i < standings.Count; i++) ranking.Add(i, new List<Team>() { standings[i].Team });
            return ranking;
        }
    }

    public override Dictionary<int, List<Player>> PlayerRanking => TeamRanking.ToDictionary(x => x.Key, x => GetTeamPlayers(x.Value.First()));

    #endregion

    #region Display

    private const float ROW_HEIGHT = 34;
    private const float FONT_SIZE = 18;
    private const float RANK_WIDTH = 45;
    private const float LOGO_WIDTH = 50;
    private const float NAME_WIDTH = 260;
    private const float MATCH_WIDTH = 52;
    private const float TOTAL_WIDTH = 80;
    private const float ELIMS_WIDTH = 70;
    private const float WINS_WIDTH = 60;
    private const float CELL_SPACING = 4;

    private static readonly Color HeaderColor = new Color(1f, 1f, 1f, 0.08f);
    private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.03f);
    private static readonly Color TodayColor = new Color(0.4f, 0.8f, 1f); // Header of the match that is played today
    private static readonly Color MatchWinColor = new Color(1f, 0.8f, 0.2f);

    /// <summary>
    /// Shows a standings table with a column per match. The match column headers lead to the match.
    /// </summary>
    public override void DisplayTournament(UI_Base baseUI, GameObject container)
    {
        HelperFunctions.SetRectTransformMargins(container.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f); // Reset container size to fit screen size
        TextMeshProUGUI referenceText = baseUI.Header.GetComponentInChildren<TextMeshProUGUI>(true);
        TMP_FontAsset font = referenceText != null ? referenceText.font : null;

        GameObject table = new GameObject("BRCCStandings", typeof(RectTransform));
        table.transform.SetParent(container.transform, false);
        RectTransform tableRect = table.GetComponent<RectTransform>();
        tableRect.anchorMin = new Vector2(0.5f, 1f);
        tableRect.anchorMax = new Vector2(0.5f, 1f);
        tableRect.pivot = new Vector2(0.5f, 1f);
        tableRect.anchoredPosition = new Vector2(0, -20);
        VerticalLayoutGroup tableLayout = table.AddComponent<VerticalLayoutGroup>();
        tableLayout.spacing = 2;
        tableLayout.childControlWidth = true;
        tableLayout.childControlHeight = true;
        tableLayout.childForceExpandWidth = false;
        tableLayout.childForceExpandHeight = false;
        ContentSizeFitter fitter = table.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Title
        int numCells = 6 + Matches.Count;
        float rowContentWidth = RANK_WIDTH + LOGO_WIDTH + NAME_WIDTH + (Matches.Count * MATCH_WIDTH) + TOTAL_WIDTH + ELIMS_WIDTH + WINS_WIDTH + ((numCells - 1) * CELL_SPACING);
        int numDone = Matches.Count(m => m.IsDone);
        GameObject titleRow = CreateRow(table.transform, ROW_HEIGHT * 1.6f, Color.clear);
        TextMeshProUGUI title = CreateCell(titleRow.transform, font, (rowContentWidth - CELL_SPACING) * 0.65f, $"{Name} - Battle Royale Club Championship", TextAlignmentOptions.Left, FONT_SIZE * 1.5f);
        title.fontStyle = FontStyles.Bold;
        CreateCell(titleRow.transform, font, (rowContentWidth - CELL_SPACING) * 0.35f, IsDone ? "Final standings" : $"Standings after {numDone}/{Matches.Count} matches", TextAlignmentOptions.Right, FONT_SIZE);

        // Header
        GameObject header = CreateRow(table.transform, ROW_HEIGHT * 1.4f, HeaderColor);
        CreateCell(header.transform, font, RANK_WIDTH, "#", TextAlignmentOptions.Right);
        CreateCell(header.transform, font, LOGO_WIDTH, "");
        CreateCell(header.transform, font, NAME_WIDTH, "Club", TextAlignmentOptions.Left);
        for (int i = 0; i < Matches.Count; i++)
        {
            Match match = Matches[i];
            string date = Database.GetQuarterName(match.Quarter).Substring(0, 3) + " " + match.Day;
            TextMeshProUGUI cell = CreateCell(header.transform, font, MATCH_WIDTH, $"M{i + 1}\n<size=60%>{date}</size>");
            if (match.IsToday) cell.color = TodayColor;
            MakeButton(cell, () => baseUI.DisplayMatchOverviewScreen(match));
        }
        CreateCell(header.transform, font, TOTAL_WIDTH, "Score").fontStyle = FontStyles.Bold;
        CreateCell(header.transform, font, ELIMS_WIDTH, "Elims");
        CreateCell(header.transform, font, WINS_WIDTH, "Wins");

        // Club rows
        List<Standing> standings = GetStandings();
        for (int rank = 0; rank < standings.Count; rank++)
        {
            Standing s = standings[rank];
            GameObject row = CreateRow(table.transform, ROW_HEIGHT, RowColor);
            CreateCell(row.transform, font, RANK_WIDTH, (rank + 1) + ".", TextAlignmentOptions.Right);

            Image logo = CreateElement<Image>(row.transform, "Logo", LOGO_WIDTH);
            logo.sprite = s.Team.Logo;
            TeamTooltipTarget.Attach(logo, s.Team);

            TextMeshProUGUI nameText = CreateCell(row.transform, font, NAME_WIDTH, s.Team.Name, TextAlignmentOptions.Left);
            TeamTooltipTarget.Attach(nameText, s.Team);

            foreach (TeamMatch match in Matches.Cast<TeamMatch>())
            {
                string text = "-";
                bool isWin = false;
                if (match.IsDone && match.IncludesTeam(s.Team))
                {
                    text = match.GetTeamMatchScore(s.Team).ToString();
                    isWin = match.GetTeamRanking()[0].Team == s.Team;
                }
                TextMeshProUGUI cell = CreateCell(row.transform, font, MATCH_WIDTH, text);
                if (isWin) cell.color = MatchWinColor;
            }

            CreateCell(row.transform, font, TOTAL_WIDTH, s.Score.ToString()).fontStyle = FontStyles.Bold;
            CreateCell(row.transform, font, ELIMS_WIDTH, s.Eliminations.ToString());
            CreateCell(row.transform, font, WINS_WIDTH, s.MatchWins.ToString());
        }

        // Make the scroll content big enough for the table
        LayoutRebuilder.ForceRebuildLayoutImmediate(tableRect);
        RectTransform containerRect = container.GetComponent<RectTransform>();
        float requiredHeight = tableRect.rect.height + 40;
        if (requiredHeight > containerRect.rect.height) containerRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, requiredHeight);
    }

    private static GameObject CreateRow(Transform parent, float height, Color background)
    {
        GameObject row = new GameObject("Row", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        Image image = row.AddComponent<Image>();
        image.color = background;
        LayoutElement layout = row.AddComponent<LayoutElement>();
        layout.preferredHeight = height;
        HorizontalLayoutGroup group = row.AddComponent<HorizontalLayoutGroup>();
        group.spacing = CELL_SPACING;
        group.padding = new RectOffset(6, 6, 0, 0);
        group.childAlignment = TextAnchor.MiddleLeft;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = false;
        group.childForceExpandHeight = true;
        return row;
    }

    private static T CreateElement<T>(Transform parent, string name, float width) where T : Component => UIBuilder.CreateElement<T>(parent, name, width);

    private static TextMeshProUGUI CreateCell(Transform parent, TMP_FontAsset font, float width, string text, TextAlignmentOptions alignment = TextAlignmentOptions.Center, float fontSize = FONT_SIZE)
    {
        TextMeshProUGUI cell = CreateElement<TextMeshProUGUI>(parent, "Cell", width);
        if (font != null) cell.font = font;
        cell.fontSize = fontSize;
        cell.color = Color.white;
        cell.alignment = alignment;
        cell.textWrappingMode = TextWrappingModes.NoWrap;
        cell.overflowMode = TextOverflowModes.Ellipsis;
        cell.raycastTarget = false;
        cell.text = text;
        return cell;
    }

    private static void MakeButton(TextMeshProUGUI cell, UnityEngine.Events.UnityAction onClick)
    {
        cell.raycastTarget = true;
        Button button = cell.gameObject.AddComponent<Button>();
        button.targetGraphic = cell;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.85f, 0.4f);
        button.colors = colors;
        button.onClick.AddListener(onClick);
    }

    #endregion
}
