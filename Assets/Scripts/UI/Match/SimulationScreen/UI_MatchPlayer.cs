using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_MatchPlayer : MonoBehaviour
{
    private bool IsTeamLayout; // In the team layout, the points column shows the points of the current round instead of the total

    public Image Background;
    public Image FlagIcon;
    public TextMeshProUGUI RankText;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI PlusPointsText;
    public TextMeshProUGUI PointsText;

    public void Init(Player p, int points, bool isTeamLayout, string nameSuffix = "")
    {
        IsTeamLayout = isTeamLayout;
        FlagIcon.enabled = true;

        FlagIcon.sprite = p.FlagBig;
        if (RankText != null) RankText.text = "";
        NameText.text = p.Name + nameSuffix;
        ScoreText.text = "";
        if (PlusPointsText != null) PlusPointsText.text = "";
        PointsText.text = IsTeamLayout ? "" : points.ToString();

        GetComponent<PlayerTooltipTarget>().Init(p);
        TeamTooltipTarget.AttachNationalTeam(FlagIcon, p);
    }

    public void InitEmpty()
    {
        FlagIcon.enabled = false;
        if (RankText != null) RankText.text = "";
        NameText.text = "";
        ScoreText.text = "";
        PlusPointsText.text = "";
        PointsText.text = "";
    }

    public void HideResult()
    {
        ScoreText.text = "";
        if (PlusPointsText != null) PlusPointsText.text = "";

        if (IsTeamLayout) PointsText.text = "";
    }

    public void DisplayResult(PlayerMatchRound round)
    {
        ScoreText.text = round.Score.ToString();
        ScoreText.color = round.Modifiers.Contains(Player.MISTAKE_MODIFIER) ? Color.red : Color.white;

        string sign = round.PointsGained >= 0 ? "+" : "";
        if (IsTeamLayout) PointsText.text = sign + round.PointsGained.ToString();
        else PlusPointsText.text = sign + round.PointsGained.ToString();
    }
}
