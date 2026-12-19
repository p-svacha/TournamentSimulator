using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_ClubTooltip : UI_Tooltip
{
    public static UI_ClubTooltip Instance;

    [Header("Header")]
    public Image LogoIcon;
    public TextMeshProUGUI NameText;

    [Header("Rating")]
    public TextMeshProUGUI EloText;
    public TextMeshProUGUI OriginText;
    public TextMeshProUGUI BiasText;

    public Image GoldMedal;
    public TextMeshProUGUI GoldMedalText;
    public Image SilverMedal;
    public TextMeshProUGUI SilverMedalText;
    public Image BronzeMedal;
    public TextMeshProUGUI BronzeMedalText;

    [Header("Containers")]
    public GameObject PlayersContainer;

    [Header("Prefabs")]
    public UI_TeamTooltip_TeamPlayerRow PlayerRowPrefab;

    private void Awake()
    {
        gameObject.SetActive(false);
        Instance = this;
    }

    public void Init(Team club)
    {
        ShowTooltip();

        // Header
        LogoIcon.sprite = club.Logo;
        NameText.text = $"{club.Name} <size=60%>[{club.Acronym}]</size>";

        // Rating
        EloText.text = $"{club.Elo} (#{club.GetWorldRank()})";
        OriginText.text = club.ClubBaseLocationLabel;
        BiasText.text = club.ClubBaseType == ClubBaseType.World ? "-" : $"{Mathf.RoundToInt(club.ClubLocationBias * 100)}%";

        // Medals
        Vector3Int medals = Database.GetTeamMedals(club);

        GoldMedal.enabled = medals.x > 0;
        GoldMedalText.text = medals.x == 0 ? "" : medals.x.ToString();

        SilverMedal.enabled = medals.y > 0;
        SilverMedalText.text = medals.y == 0 ? "" : medals.y.ToString();

        BronzeMedal.enabled = medals.z > 0;
        BronzeMedalText.text = medals.z == 0 ? "" : medals.z.ToString();

        // Current players with the last season of their contract
        HelperFunctions.DestroyAllChildredImmediately(PlayersContainer, skipElements: 1);
        foreach (Player p in club.Players.OrderByDescending(p => p.Elo))
        {
            UI_TeamTooltip_TeamPlayerRow row = GameObject.Instantiate(PlayerRowPrefab, PlayersContainer.transform);
            row.Init(p.LastName, "S" + p.ClubContractEndSeason);
        }
    }
}
