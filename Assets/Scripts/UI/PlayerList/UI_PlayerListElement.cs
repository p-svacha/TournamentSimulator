using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_PlayerListElement : MonoBehaviour
{
    [Header("Elements")]
    public Image Background;
    public TextMeshProUGUI RankText;
    public Image FlagIcon;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI AgeText;
    public Image LeagueIcon;
    public TextMeshProUGUI MainValueText;
    public TextMeshProUGUI SecondaryValueText;
    public TextMeshProUGUI NumMatchesText;
    public TextMeshProUGUI NumWinsText;
    public TextMeshProUGUI NumLossesText;

    public GameObject WinRateContainer;
    public TextMeshProUGUI WinRateText;
    public GameObject WinRateBar;

    public Image GoldMedalIcon;
    public TextMeshProUGUI GoldMedalText;
    public Image SilverMedalIcon;
    public TextMeshProUGUI SilverMedalText;
    public Image BronzeMedalIcon;
    public TextMeshProUGUI BronzeMedalText;

    private void HideAllFields()
    {
        AgeText.gameObject.SetActive(false);
        MainValueText.gameObject.SetActive(false);
        SecondaryValueText.gameObject.SetActive(false);

        LeagueIcon.gameObject.SetActive(false);

        NumMatchesText.gameObject.SetActive(false);
        NumWinsText.gameObject.SetActive(false);
        NumLossesText.gameObject.SetActive(false);
        WinRateContainer.SetActive(false);

        GoldMedalIcon.gameObject.SetActive(false);
        SilverMedalIcon.gameObject.SetActive(false);
        BronzeMedalIcon.gameObject.SetActive(false);
    }

    private void ShowMainValue(string value)
    {
        MainValueText.gameObject.SetActive(true);
        MainValueText.text = value;
    }

    private void ShowAge(Player player)
    {
        AgeText.gameObject.SetActive(true);
        AgeText.text = player.Age.ToString();
    }

    private void ShowSecondaryValue(string value)
    {
        SecondaryValueText.gameObject.SetActive(true);
        SecondaryValueText.text = value;
    }

    private void ShowMedals(Vector3 medalValues)
    {
        GoldMedalIcon.gameObject.SetActive(true);
        SilverMedalIcon.gameObject.SetActive(true);
        BronzeMedalIcon.gameObject.SetActive(true);
        GoldMedalText.text = medalValues.x.ToString();
        SilverMedalText.text = medalValues.y.ToString();
        BronzeMedalText.text = medalValues.z.ToString();
    }

    #region Player

    public void InitEloList_Player_Short(int rank, Player player)
    {
        HideAllFields();

        SetBasicFields(rank, player);
        ShowMainValue(player.Elo.ToString());
        ShowAge(player);
        ShowLeagueInfo(player);
    }
    public void InitEloList_Player_Full(int rank, Player player)
    {
        HideAllFields();

        SetBasicFields(rank, player);
        ShowMainValue(player.Elo.ToString());
        ShowAge(player);
        ShowMatchStatistics(player);
    }
    public void InitMedalList_Player(int rank, Player player, Vector3 medals)
    {
        HideAllFields();

        SetBasicFields(rank, player);
        ShowMedals(medals);
    }
    public void InitLeagueList_Player(int rank, League league, Player player, Color bgColor, bool showTiebreaker)
    {
        HideAllFields();

        SetBasicFields(rank, player);
        Background.color = bgColor;
        ShowMainValue(league.Standings[player].ToString());
        if(showTiebreaker) ShowSecondaryValue(league.GetAverageMatchScore(player).ToString("0.0"));
    }

    private void SetBasicFields(int rank, Player player)
    {
        Background.color = ColorManager.Singleton.DefaultColor;
        RankText.text = rank.ToString();
        FlagIcon.sprite = player.FlagSmall;
        FlagIcon.preserveAspect = false;
        NameText.text = player.Name;
        GetComponent<PlayerTooltipTarget>().Init(player);
        TeamTooltipTarget.AttachNationalTeam(FlagIcon, player);
    }
    private void ShowLeagueInfo(Player player)
    {
        LeagueIcon.gameObject.SetActive(true);
        LeagueIcon.sprite = player.LeagueIcon;
        LeagueIcon.color = player.LeagueColor;
    }
    private void ShowMatchStatistics(Player player)
    {
        NumMatchesText.gameObject.SetActive(true);

        NumMatchesText.text = $"{player.NumCompletedMatches} Matches";
    }

    #endregion

    #region Team

    public void InitEloList_Team_Short(int rank, Team team)
    {
        HideAllFields();

        SetBasicFields(rank, team);
        ShowMainValue(team.Elo.ToString());
    }
    public void InitEloList_Team_Full(int rank, Team team)
    {
        HideAllFields();

        SetBasicFields(rank, team);
        ShowMainValue(team.Elo.ToString());
    }
    public void InitMedalList_Team(int rank, Team team, Vector3 medals)
    {
        HideAllFields();

        SetBasicFields(rank, team);
        ShowMedals(medals);
    }


    private void SetBasicFields(int rank, Team t)
    {
        Background.color = ColorManager.Singleton.DefaultColor;
        RankText.text = rank.ToString();
        FlagIcon.sprite = t.FlagSmall;
        FlagIcon.preserveAspect = t.IsClub; // Club logos are square
        NameText.text = t.Name;
        GetComponent<TeamTooltipTarget>().Init(t);
    }

    #endregion

}
