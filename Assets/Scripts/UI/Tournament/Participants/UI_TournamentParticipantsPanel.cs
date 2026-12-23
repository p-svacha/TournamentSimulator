using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tab of the tournament screen showing all participants and how they qualified.
/// <br/>Solo tournaments show a simple player list, team tournaments show one card per team with its players.
/// </summary>
public class UI_TournamentParticipantsPanel : UI_TabPanel
{
    [HideInInspector] public UI_Tournament Screen;
    [HideInInspector] public RectTransform Content;

    private Tournament Tournament => Screen.Tournament;

    // General
    private const float CONTENT_PADDING = 20;
    private const float TITLE_FONT_SIZE = 26;
    private const float SUBTITLE_FONT_SIZE = 15;
    private const float FONT_SIZE = 16;
    private const float SMALL_FONT_SIZE = 12;
    private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.04f);
    private static readonly Color RowColorAlt = new Color(1f, 1f, 1f, 0.08f);
    private static readonly Color RowColorHover = new Color(1f, 1f, 1f, 0.16f);
    private static readonly Color SubtitleColor = new Color(1f, 1f, 1f, 0.6f);
    private static readonly Color PreviewColor = new Color(1f, 0.8f, 0.3f);

    // Solo list
    private const float SOLO_ROW_HEIGHT = 32;
    private const float SOLO_RANK_WIDTH = 45;
    private const float SOLO_FLAG_WIDTH = 36;
    private const float SOLO_NAME_WIDTH = 300;
    private const float SOLO_QUALIFICATION_WIDTH = 280;
    private const float SOLO_AWARDS_WIDTH = 80;
    private const float SOLO_CELL_SPACING = 10;

    // Team cards (layout of the cards themselves is in the TeamParticipantCard prefab)
    private const float CARD_SPACING = 12;

    // Awards
    private const float AWARD_ICON_SIZE = 16;
    private const int MAX_AWARD_ICONS = 2; // More awards are shown as "x5" + 1 icon
    private Sprite AwardSprite;

    public override void Init()
    {
        AwardSprite = Resources.Load<Sprite>("Icons/Award");

        // Content grows downwards with its elements and is as wide as the view
        Content.anchorMin = new Vector2(0f, 1f);
        Content.anchorMax = new Vector2(1f, 1f);
        Content.pivot = new Vector2(0.5f, 1f);
        Content.offsetMin = Vector2.zero;
        Content.offsetMax = Vector2.zero;

        int padding = (int)CONTENT_PADDING;
        UIBuilder.AddVerticalLayout(Content.gameObject, CONTENT_PADDING, new RectOffset(padding, padding, padding, padding), TextAnchor.UpperCenter);
        ContentSizeFitter fitter = Content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    public override void OnShow()
    {
        HelperFunctions.DestroyAllChildredImmediately(Content.gameObject);
        Content.anchoredPosition = Vector2.zero; // Scroll to top
        Database.RefreshMedals(); // Medals are needed for the awards

        CreateTitle();
        if (Tournament.IsTeamTournament) CreateTeamCards();
        else CreatePlayerList();
    }

    private void CreateTitle()
    {
        GameObject title = UIBuilder.CreateObject(Content, "Title");
        UIBuilder.AddVerticalLayout(title, 2, alignment: TextAnchor.UpperCenter);

        int numParticipants = Tournament.IsTeamTournament ? Tournament.GetParticipantTeams().Count : Tournament.GetParticipantPlayers().Count;
        TextMeshProUGUI titleText = UIBuilder.CreateText(title.transform, Tournament.Name, TITLE_FONT_SIZE, alignment: TextAlignmentOptions.Center);
        titleText.fontStyle = FontStyles.Bold;
        UIBuilder.CreateText(title.transform, $"{numParticipants} {(Tournament.IsTeamTournament ? "teams" : "players")}", SUBTITLE_FONT_SIZE, alignment: TextAlignmentOptions.Center).color = SubtitleColor;

        if (Tournament.IsParticipantListPreview)
        {
            UIBuilder.CreateText(title.transform, "Preview: participants are determined by elo when the tournament starts", SUBTITLE_FONT_SIZE, alignment: TextAlignmentOptions.Center).color = PreviewColor;
        }
    }

    #region Solo

    private void CreatePlayerList()
    {
        GameObject list = UIBuilder.CreateObject(Content, "PlayerList");
        UIBuilder.AddVerticalLayout(list, 2);

        List<Player> players = Tournament.GetParticipantPlayers();
        for (int i = 0; i < players.Count; i++) CreatePlayerListRow(list.transform, players[i], i);
    }

    private void CreatePlayerListRow(Transform parent, Player player, int index)
    {
        GameObject row = UIBuilder.CreateObject(parent, "PlayerRow");
        Image background = UIBuilder.AddBackground(row, index % 2 == 0 ? RowColor : RowColorAlt);
        UIBuilder.AddHorizontalLayout(row, SOLO_CELL_SPACING, new RectOffset(8, 8, 0, 0)).childForceExpandHeight = true;
        row.AddComponent<LayoutElement>().preferredHeight = SOLO_ROW_HEIGHT;
        row.AddComponent<PlayerTooltipTarget>().Init(player);
        ClickTarget.Attach(background, () => Screen.BaseUI.DisplayPlayer(player), RowColorHover);

        UIBuilder.CreateText(row.transform, (index + 1) + ".", FONT_SIZE, SOLO_RANK_WIDTH, alignment: TextAlignmentOptions.Right);
        UIBuilder.CreateImage(row.transform, "Flag", player.FlagSmall, SOLO_FLAG_WIDTH, SOLO_ROW_HEIGHT * 0.6f);
        UIBuilder.CreateText(row.transform, player.Name, FONT_SIZE, SOLO_NAME_WIDTH);
        UIBuilder.CreateText(row.transform, Tournament.GetQualificationLabel(player) ?? "", FONT_SIZE, SOLO_QUALIFICATION_WIDTH).color = SubtitleColor;

        GameObject awards = UIBuilder.CreateElement<RectTransform>(row.transform, "Awards", SOLO_AWARDS_WIDTH).gameObject;
        CreateAwards(awards, player);
    }

    #endregion

    #region Teams

    private void CreateTeamCards()
    {
        UI_TeamParticipantCard cardPrefab = ResourceManager.Instance.TeamParticipantCardPrefab;
        List<Team> teams = Tournament.GetParticipantTeams();

        // As many columns as fit the view width (card width comes from the prefab)
        float cardWidth = cardPrefab.GetComponent<RectTransform>().sizeDelta.x;
        float availableWidth = Content.rect.width - 2 * CONTENT_PADDING;
        int numColumns = Mathf.Clamp(Mathf.FloorToInt((availableWidth + CARD_SPACING) / (cardWidth + CARD_SPACING)), 1, Mathf.Max(1, teams.Count));

        GameObject grid = UIBuilder.CreateObject(Content, "TeamCards");
        GridLayoutGroup gridLayout = grid.AddComponent<GridLayoutGroup>();
        gridLayout.spacing = new Vector2(CARD_SPACING, CARD_SPACING);
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = numColumns;
        gridLayout.childAlignment = TextAnchor.UpperCenter;

        // All cards get the height of the tallest one so the rows line up
        float cardHeight = 0;
        foreach (Team team in teams)
        {
            UI_TeamParticipantCard card = Instantiate(cardPrefab, grid.transform);
            card.Init(team, Tournament.GetQualificationLabel(team), GetDisplayedPlayers(team), GetNumWins);

            RectTransform cardRect = card.GetComponent<RectTransform>();
            LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
            cardHeight = Mathf.Max(cardHeight, LayoutUtility.GetPreferredHeight(cardRect));
        }
        gridLayout.cellSize = new Vector2(cardWidth, cardHeight);
    }

    /// <summary>
    /// Before a team has played, its whole roster is shown (best elo first). Afterwards only the players that played at least one match for it in this tournament.
    /// </summary>
    private List<Player> GetDisplayedPlayers(Team team)
    {
        List<Player> playedPlayers = Tournament.GetPlayersThatPlayedFor(team);
        List<Player> players = playedPlayers.Count > 0 ? playedPlayers : team.ActivePlayers;
        return players.OrderByDescending(p => p.Elo).ToList();
    }

    #endregion

    #region Awards

    /// <summary>
    /// Shows how many times the player has won this tournament (only for medal-worthy tournaments): up to 2 icons, or "x5" with 1 icon for more.
    /// </summary>
    private void CreateAwards(GameObject container, Player player)
    {
        UIBuilder.AddHorizontalLayout(container, 2, alignment: TextAnchor.MiddleRight);

        int numWins = GetNumWins(player);
        if (numWins == 0) return;

        if (numWins > MAX_AWARD_ICONS)
        {
            TextMeshProUGUI countText = UIBuilder.CreateText(container.transform, "x" + numWins, SMALL_FONT_SIZE, alignment: TextAlignmentOptions.Right);
            countText.color = SubtitleColor;
        }
        int numIcons = Mathf.Min(numWins, MAX_AWARD_ICONS);
        if (numWins > MAX_AWARD_ICONS) numIcons = 1;
        for (int i = 0; i < numIcons; i++) UIBuilder.CreateImage(container.transform, "Award", AwardSprite, AWARD_ICON_SIZE, AWARD_ICON_SIZE);
    }

    private int GetNumWins(Player player)
    {
        if (!Tournament.IsMedalTournament) return 0;
        return Database.GetPlayerMedals(player).Count(m => m.Medal == Medal.Gold && m.TournamentType == Tournament.Format);
    }

    #endregion
}
