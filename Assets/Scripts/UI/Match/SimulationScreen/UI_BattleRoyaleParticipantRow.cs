using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row in the participant list of the battle royale simulation screen. Represents a player in solo matches or a team in team matches.
/// <br/>The row builds its own UI, so it needs no prefab.
/// </summary>
public class UI_BattleRoyaleParticipantRow : MonoBehaviour
{
    private MatchMode_BattleRoyale Mode;
    private Match Match => Mode.Match;
    public Player Player { get; private set; } // Set in solo matches
    public Team Team { get; private set; } // Set in team matches

    private CanvasGroup CanvasGroup;
    private TextMeshProUGUI RankText;
    private Image Icon;
    private TextMeshProUGUI NameText;
    private GameObject AliveContainer;
    private Dictionary<Player, Image> AliveSquares;
    private TextMeshProUGUI EliminationsText;
    private TextMeshProUGUI ScoreText;

    private const float ELIMINATIONS_WIDTH = 2f;
    private const float SCORE_WIDTH = 2f;
    private const float FADED_ALPHA = 0.35f;

    private static readonly Color AliveColor = new Color(0.9f, 0.9f, 0.9f);
    private static readonly Color DuelingColor = new Color(1f, 0.8f, 0.2f);
    private static readonly Color EliminatedColor = new Color(1f, 1f, 1f, 0.15f);

    #region Init

    public static UI_BattleRoyaleParticipantRow CreatePlayerRow(Transform parent, MatchMode_BattleRoyale mode, Player player, float height, TMP_FontAsset font)
    {
        UI_BattleRoyaleParticipantRow row = CreateBase(parent, mode, height, font, hasAliveSquares: false);
        row.Player = player;
        row.Icon.sprite = player.FlagBig;
        row.Icon.preserveAspect = false;
        row.NameText.text = player.Name + MatchLocation.GetBonusSuffix(mode.Match, player);
        row.gameObject.AddComponent<PlayerTooltipTarget>().Init(player);
        TeamTooltipTarget.AttachNationalTeam(row.Icon, player);
        return row;
    }

    public static UI_BattleRoyaleParticipantRow CreateTeamRow(Transform parent, MatchMode_BattleRoyale mode, Team team, float height, TMP_FontAsset font)
    {
        UI_BattleRoyaleParticipantRow row = CreateBase(parent, mode, height, font, hasAliveSquares: true);
        row.Team = team;
        row.Icon.sprite = team.FlagBig;
        row.Icon.preserveAspect = team.IsClub;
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
    public static UI_BattleRoyaleParticipantRow CreateTitleRow(Transform parent, MatchMode_BattleRoyale mode, float height, TMP_FontAsset font)
    {
        UI_BattleRoyaleParticipantRow row = CreateBase(parent, mode, height, font, hasAliveSquares: mode.Match.IsTeamMatch);
        row.Icon.enabled = false;
        row.RankText.text = "";
        row.NameText.text = mode.Match.IsTeamMatch ? "Team" : "Player";
        row.EliminationsText.text = "Elims";
        row.ScoreText.text = "Score";
        foreach (TextMeshProUGUI text in new[] { row.NameText, row.EliminationsText, row.ScoreText }) text.fontStyle = FontStyles.Bold;
        if (row.AliveContainer != null)
        {
            TextMeshProUGUI aliveTitle = CreateText(row.AliveContainer.transform, "AliveTitle", font, height, TextAlignmentOptions.Center);
            aliveTitle.text = "Alive";
            aliveTitle.fontStyle = FontStyles.Bold;
            aliveTitle.GetComponent<LayoutElement>().flexibleWidth = 1;
        }
        return row;
    }

    private static UI_BattleRoyaleParticipantRow CreateBase(Transform parent, MatchMode_BattleRoyale mode, float height, TMP_FontAsset font, bool hasAliveSquares)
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

        if (hasAliveSquares)
        {
            row.AliveContainer = new GameObject("Alive", typeof(RectTransform));
            row.AliveContainer.transform.SetParent(obj.transform, false);
            LayoutElement aliveLayout = row.AliveContainer.AddComponent<LayoutElement>();
            aliveLayout.preferredWidth = height * 0.6f * mode.Match.PlayerParticipants.GroupBy(p => p.Team).Max(g => g.Count());
            aliveLayout.preferredHeight = height;
            HorizontalLayoutGroup aliveGroup = row.AliveContainer.AddComponent<HorizontalLayoutGroup>();
            aliveGroup.spacing = height * 0.15f;
            aliveGroup.childAlignment = TextAnchor.MiddleCenter;
            aliveGroup.childControlWidth = true;
            aliveGroup.childControlHeight = true;
            aliveGroup.childForceExpandWidth = false;
            aliveGroup.childForceExpandHeight = false;
        }

        row.EliminationsText = CreateText(obj.transform, "Eliminations", font, height, TextAlignmentOptions.Center);
        row.EliminationsText.GetComponent<LayoutElement>().preferredWidth = height * ELIMINATIONS_WIDTH;

        row.ScoreText = CreateText(obj.transform, "Score", font, height, TextAlignmentOptions.Center);
        row.ScoreText.GetComponent<LayoutElement>().preferredWidth = height * SCORE_WIDTH;
        row.ScoreText.fontStyle = FontStyles.Bold;

        return row;
    }

    private static T CreateElement<T>(Transform parent, string name, float width) where T : Component
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        T component = obj.AddComponent<T>();
        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredWidth = width;
        return component;
    }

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

    public bool IsAlive => Player != null ? Mode.IsAlive(Player) : Mode.IsAlive(Team);

    public void Refresh(int rank, BattleRoyaleDuel currentDuel)
    {
        RankText.text = (rank + 1) + ".";

        if (Player != null)
        {
            EliminationsText.text = Mode.GetEliminationPoints(Player).ToString();
            ScoreText.text = Match.GetPlayerMatchScore(Match.GetParticipant(Player)).ToString();
        }
        else
        {
            EliminationsText.text = Mode.GetTeamEliminationPoints(Team).ToString();
            ScoreText.text = ((TeamMatch)Match).GetTeamMatchScore(Team).ToString();

            foreach (KeyValuePair<Player, Image> kvp in AliveSquares)
            {
                if (!Mode.IsAlive(kvp.Key)) kvp.Value.color = EliminatedColor;
                else if (currentDuel != null && currentDuel.IsParticipant(kvp.Key)) kvp.Value.color = DuelingColor;
                else kvp.Value.color = AliveColor;
            }
        }

        bool isDueling = currentDuel != null && Player != null && currentDuel.IsParticipant(Player);
        NameText.color = isDueling ? DuelingColor : Color.white;
        CanvasGroup.alpha = IsAlive ? 1f : FADED_ALPHA;
    }

    private string GetPlayerTooltipText(Player player)
    {
        string status = Mode.IsAlive(player) ? "alive" : "eliminated";
        return $"<b>{player.Name}</b>{MatchLocation.GetBonusSuffix(Match, player)} ({status})\nEliminations: {Mode.GetEliminationPoints(player)}";
    }

    #endregion
}
