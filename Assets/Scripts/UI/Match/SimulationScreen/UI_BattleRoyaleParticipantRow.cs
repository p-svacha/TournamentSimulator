using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row in the participant list of the battle royale simulation screen, representing a team.
/// <br/>The row builds its own UI, so it needs no prefab.
/// </summary>
public class UI_BattleRoyaleParticipantRow : MonoBehaviour
{
    private MatchMode_BattleRoyale Mode;
    private Match Match => Mode.Match;
    public Team Team { get; private set; }

    private CanvasGroup CanvasGroup;
    private TextMeshProUGUI RankText;
    private Image Icon;
    private TextMeshProUGUI NameText;
    private GameObject AliveContainer;
    private Dictionary<Player, Image> AliveSquares;
    private TextMeshProUGUI EliminationsText; // Only in matches that don't count towards tournament standings
    private TextMeshProUGUI ScoreText;
    private TextMeshProUGUI TotalScoreText; // Only in matches that count towards tournament standings

    private const float ELIMINATIONS_WIDTH = 2f;
    private const float SCORE_WIDTH = 2f;
    private const float TOTAL_SCORE_WIDTH = 2f;
    private const float FADED_ALPHA = 0.35f;

    private static readonly Color AliveColor = new Color(0.9f, 0.9f, 0.9f);
    private static readonly Color FightingColor = new Color(1f, 0.8f, 0.2f);
    private static readonly Color EliminatedColor = new Color(1f, 1f, 1f, 0.15f);

    #region Init

    public static UI_BattleRoyaleParticipantRow CreateTeamRow(Transform parent, MatchMode_BattleRoyale mode, Team team, float height, TMP_FontAsset font, bool showTotalScore)
    {
        UI_BattleRoyaleParticipantRow row = CreateBase(parent, mode, height, font, showTotalScore);
        row.Team = team;
        row.Icon.sprite = team.FlagBig;
        row.NameText.text = team.Name;
        TeamTooltipTarget.Attach(row.Icon, team);
        TeamTooltipTarget.Attach(row.NameText, team);

        // One square per player, showing if they are still alive
        row.AliveSquares = new Dictionary<Player, Image>();
        foreach (MatchParticipant_Player p in mode.Match.PlayerParticipants.Where(p => p.Team == team).OrderByDescending(p => p.Player.Elo))
        {
            Player player = p.Player;
            Image square = CreateElement<Image>(row.AliveContainer.transform, "AliveSquare", height * 0.45f);
            square.GetComponent<LayoutElement>().preferredHeight = height * 0.45f;
            square.raycastTarget = true;
            square.gameObject.AddComponent<SimpleTooltipTarget>().Init(() => row.GetPlayerTooltipText(player), font);
            row.AliveSquares.Add(player, square);
        }
        return row;
    }

    /// <summary>
    /// Creates the row with the column titles.
    /// </summary>
    public static UI_BattleRoyaleParticipantRow CreateTitleRow(Transform parent, MatchMode_BattleRoyale mode, float height, TMP_FontAsset font, bool showTotalScore)
    {
        UI_BattleRoyaleParticipantRow row = CreateBase(parent, mode, height, font, showTotalScore);
        row.Icon.enabled = false;
        row.RankText.text = "";
        row.NameText.text = "Team";
        row.ScoreText.text = "Score";
        if (row.EliminationsText != null) row.EliminationsText.text = "Elims";
        if (row.TotalScoreText != null) row.TotalScoreText.text = "Total";
        foreach (TextMeshProUGUI text in new[] { row.NameText, row.EliminationsText, row.ScoreText, row.TotalScoreText })
        {
            if (text != null) text.fontStyle = FontStyles.Bold;
        }
        TextMeshProUGUI aliveTitle = CreateText(row.AliveContainer.transform, "AliveTitle", font, height, TextAlignmentOptions.Center);
        aliveTitle.text = "Alive";
        aliveTitle.fontStyle = FontStyles.Bold;
        aliveTitle.GetComponent<LayoutElement>().flexibleWidth = 1;
        return row;
    }

    private static UI_BattleRoyaleParticipantRow CreateBase(Transform parent, MatchMode_BattleRoyale mode, float height, TMP_FontAsset font, bool showTotalScore)
    {
        GameObject obj = new GameObject("ParticipantRow", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        // Transparent background so the whole row can be hovered
        Image background = obj.AddComponent<Image>();
        background.color = new Color(1f, 1f, 1f, 0.03f);

        LayoutElement rowLayout = obj.AddComponent<LayoutElement>();
        rowLayout.preferredHeight = height;
        rowLayout.minHeight = height;

        HorizontalLayoutGroup layout = obj.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = height * 0.25f;
        layout.padding = new RectOffset((int)(height * 0.2f), (int)(height * 0.2f), 0, 0);
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        UI_BattleRoyaleParticipantRow row = obj.AddComponent<UI_BattleRoyaleParticipantRow>();
        row.Mode = mode;
        row.CanvasGroup = obj.AddComponent<CanvasGroup>();

        row.RankText = CreateText(obj.transform, "Rank", font, height, TextAlignmentOptions.Right);
        row.RankText.GetComponent<LayoutElement>().preferredWidth = height * 1.3f;

        row.Icon = CreateElement<Image>(obj.transform, "Icon", height * 1.5f);
        row.Icon.GetComponent<LayoutElement>().preferredHeight = height * 0.8f;

        row.NameText = CreateText(obj.transform, "Name", font, height, TextAlignmentOptions.Left);
        LayoutElement nameLayout = row.NameText.GetComponent<LayoutElement>();
        nameLayout.preferredWidth = 0;
        nameLayout.flexibleWidth = 1;

        row.AliveContainer = new GameObject("Alive", typeof(RectTransform));
        row.AliveContainer.transform.SetParent(obj.transform, false);
        LayoutElement aliveLayout = row.AliveContainer.AddComponent<LayoutElement>();
        aliveLayout.preferredWidth = height * 0.6f * mode.Match.PlayerParticipants.GroupBy(p => p.Team).Max(g => g.Count());
        aliveLayout.preferredHeight = height;
        aliveLayout.flexibleWidth = 0; // Keeps the column title aligned with the squares
        HorizontalLayoutGroup aliveGroup = row.AliveContainer.AddComponent<HorizontalLayoutGroup>();
        aliveGroup.spacing = height * 0.15f;
        aliveGroup.childAlignment = TextAnchor.MiddleCenter;
        aliveGroup.childControlWidth = true;
        aliveGroup.childControlHeight = true;
        aliveGroup.childForceExpandWidth = false;
        aliveGroup.childForceExpandHeight = false;

        if (!showTotalScore)
        {
            row.EliminationsText = CreateText(obj.transform, "Eliminations", font, height, TextAlignmentOptions.Center);
            row.EliminationsText.GetComponent<LayoutElement>().preferredWidth = height * ELIMINATIONS_WIDTH;
        }

        row.ScoreText = CreateText(obj.transform, "Score", font, height, TextAlignmentOptions.Center);
        row.ScoreText.GetComponent<LayoutElement>().preferredWidth = height * SCORE_WIDTH;

        if (showTotalScore)
        {
            row.TotalScoreText = CreateText(obj.transform, "TotalScore", font, height, TextAlignmentOptions.Center);
            row.TotalScoreText.GetComponent<LayoutElement>().preferredWidth = height * TOTAL_SCORE_WIDTH;
        }

        // The score that decides the order of the rows is bold
        (showTotalScore ? row.TotalScoreText : row.ScoreText).fontStyle = FontStyles.Bold;

        return row;
    }

    private static T CreateElement<T>(Transform parent, string name, float width) where T : Component => UIBuilder.CreateElement<T>(parent, name, width);

    private static TextMeshProUGUI CreateText(Transform parent, string name, TMP_FontAsset font, float rowHeight, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = CreateElement<TextMeshProUGUI>(parent, name, 0);
        if (font != null) text.font = font;
        text.fontSize = rowHeight * 0.6f;
        text.color = Color.white;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        text.text = "";
        text.GetComponent<LayoutElement>().preferredHeight = rowHeight;
        return text;
    }

    #endregion

    #region Update

    /// <param name="currentEngagement">The engagement that is currently running, or null.</param>
    /// <param name="totalScore">Score over all matches of the tournament, only used if the row shows it.</param>
    public void Refresh(int rank, TeamMatch currentEngagement, int totalScore = 0)
    {
        RankText.text = (rank + 1) + ".";

        if (EliminationsText != null) EliminationsText.text = Mode.GetTeamEliminationPoints(Team).ToString();
        if (TotalScoreText != null) TotalScoreText.text = totalScore.ToString();
        ScoreText.text = ((TeamMatch)Match).GetTeamMatchScore(Team).ToString();

        foreach (KeyValuePair<Player, Image> kvp in AliveSquares)
        {
            if (!Mode.IsAlive(kvp.Key)) kvp.Value.color = EliminatedColor;
            else if (currentEngagement != null && currentEngagement.IsParticipant(kvp.Key)) kvp.Value.color = FightingColor;
            else kvp.Value.color = AliveColor;
        }

        NameText.color = currentEngagement != null && currentEngagement.IncludesTeam(Team) ? FightingColor : Color.white;
        CanvasGroup.alpha = Mode.IsAlive(Team) ? 1f : FADED_ALPHA;
    }

    private string GetPlayerTooltipText(Player player)
    {
        string status = Mode.IsAlive(player) ? "alive" : "eliminated";
        return $"<b>{player.Name}</b>{MatchLocation.GetBonusSuffix(Match, player)} ({status})";
    }

    #endregion
}
