using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public class UI_PlayerTooltip : UI_Tooltip
{
    public static UI_PlayerTooltip Instance;

    [Header("Header")]
    public Image FlagIcon;
    public TextMeshProUGUI FirstNameText;
    public TextMeshProUGUI LastNameText;
    public Image LeagueIcon;
    public Image ClubLogo;

    public GameObject SkillContainer;
    public GameObject MedalContainer;

    [Header("Stats")]
    public TextMeshProUGUI AgeText;
    public TextMeshProUGUI WorldRankText;
    public TextMeshProUGUI LeagueRankText;
    public TextMeshProUGUI CountryRankText;
    public TextMeshProUGUI CountryLabelText;
    public TextMeshProUGUI RegionRankText;
    public TextMeshProUGUI RegionLabelText;
    public TextMeshProUGUI ContinentRankText;
    public TextMeshProUGUI ContinentLabelText;

    public GameObject HistoryContainer;

    [Header("Prefabs")]
    public UI_SkillRow SkillRowPrefab;
    public UI_HistoryRow HistoryRowPrefab;
    public UI_PlayerMedal PlayerMedalPrefab;

    private void Awake()
    {
        gameObject.SetActive(false);
        Instance = this;
    }

    public void Init(Player player)
    {
        ShowTooltip();

        // Header
        FlagIcon.sprite = player.FlagBig;
        FirstNameText.text = player.FirstName;
        LastNameText.text = player.LastName;

        LeagueIcon.sprite = player.LeagueIcon;
        LeagueIcon.color = player.LeagueColor;

        ClubLogo.gameObject.SetActive(player.Club != null);
        if (player.Club != null)
        {
            ClubLogo.sprite = player.Club.Logo;
            ClubLogo.color = Color.white;
        }

        // Skills
        HelperFunctions.DestroyAllChildredImmediately(SkillContainer);
        bool darkBackground = true;
        List<SkillDef> skillsToDisplay = SkillDefs.DefaultTournamentSkills.Concat(DefDatabase<MatchModifierDef>.AllDefs.SelectMany(m => m.Skills)).Distinct().ToList();
        foreach(SkillDef skillDef in skillsToDisplay)
        {
            Skill skill = player.Skills[skillDef];
            UI_SkillRow skillRow = Instantiate(SkillRowPrefab, SkillContainer.transform);
            skillRow.Init(player, skill, darkBackground ? ColorManager.Singleton.TableListDarkColor : ColorManager.Singleton.TableListLightColor);
            darkBackground = !darkBackground;
        }

        // Stats
        AgeText.text = player.Age.ToString();
        WorldRankText.text = player.IsRetired ? "Retired" : player.GetWorldRank() + " / " + Database.ActivePlayers.Count;
        LeagueRankText.text = player.League == null ? "-" : player.CurrentLeaguePoints + " (#" + player.LeagueRank + ")";

        CountryLabelText.text = player.Country.Name;
        Dictionary<Player, int> countryRanking = Database.GetCountryRanking(player.Country.Name);
        CountryRankText.text = GetRankText(player, countryRanking);

        RegionLabelText.text = player.Country.Region;
        Dictionary<Player, int> regionRanking = Database.GetRegionPlayerRanking(player.Country.Region);
        RegionRankText.text = GetRankText(player, regionRanking);

        ContinentLabelText.text = player.Country.Continent;
        Dictionary<Player, int> continentRanking = Database.GetContinentPlayerRanking(player.Country.Continent);
        ContinentRankText.text = GetRankText(player, continentRanking);

        // History
        HelperFunctions.DestroyAllChildredImmediately(HistoryContainer, skipElements: 1);
        foreach(League league in Database.AllLeagues.Where(x => x.Season < Database.Season && x.Players.Contains(player)))
        {
            UI_HistoryRow historyRow = Instantiate(HistoryRowPrefab, HistoryContainer.transform);
            historyRow.Init(player, league);
        }

        // Medals
        HelperFunctions.DestroyAllChildredImmediately(MedalContainer);
        List<MedalInfo> medals = Database.GetPlayerMedals(player);
        foreach (MedalInfo medal in medals)
        {
            UI_PlayerMedal elem = Instantiate(PlayerMedalPrefab, MedalContainer.transform);
            elem.Init(medal);
        }

        if (medals.Count == 0) GetComponent<RectTransform>().sizeDelta = new Vector2(400, 210);
        else GetComponent<RectTransform>().sizeDelta = new Vector2(400, 260);
    }

    /// <summary>
    /// Returns "rank / total" of the player within the given ranking, or "-" if they are not part of it (retired).
    /// </summary>
    private string GetRankText(Player player, Dictionary<Player, int> ranking)
    {
        int index = ranking.Keys.ToList().IndexOf(player);
        return index == -1 ? "-" : (index + 1) + " / " + ranking.Count;
    }
}
