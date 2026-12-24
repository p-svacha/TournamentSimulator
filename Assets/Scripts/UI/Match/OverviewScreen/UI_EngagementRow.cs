using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row in the engagement list of a battle royale match. Clicking it opens the overview of the engagement.
/// </summary>
public class UI_EngagementRow : MonoBehaviour
{
    [Header("Elements")]
    public Image Background;
    public TextMeshProUGUI IndexText;
    public TextMeshProUGUI FormatText;
    public GameObject TeamContainer;

    [Header("Prefabs")]
    public UI_EngagementRowTeam TeamPrefab;

    public void Init(TeamMatch engagement)
    {
        IndexText.text = (engagement.OrderIndex + 1) + ".";
        FormatText.text = GetFormatLabel(engagement);

        HelperFunctions.DestroyAllChildredImmediately(TeamContainer);
        MatchMode_BattleRoyale.FightResult result = MatchMode_BattleRoyale.GetEngagementResult(engagement);
        foreach (MatchParticipant_Team team in engagement.GetTeamRanking())
        {
            bool hasSurvived = result.Survivors.Contains(team.Team);
            Instantiate(TeamPrefab, TeamContainer.transform).Init(team.Team, engagement.GetTeamMatchScore(team), hasSurvived, hasSurvived ? result.PointsPerSurvivor : 0);
        }

        ClickTarget.Attach(Background, () => UI_Base.Instance.DisplayMatchFromPage(engagement));
        GetComponent<SimpleTooltipTarget>().Init(() => GetTooltipText(engagement), IndexText.font);
    }

    /// <summary>
    /// Returns the team sizes of an engagement, like "2v2v1".
    /// </summary>
    public static string GetFormatLabel(TeamMatch engagement)
    {
        IEnumerable<int> teamSizes = engagement.GetTeamRanking().Select(t => engagement.GetTeamMembersOf(t.Team).Count);
        return string.Join("v", teamSizes);
    }

    private static string GetTooltipText(TeamMatch engagement)
    {
        IEnumerable<string> lines = engagement.GetTeamRanking().Select(t => $"<b>{t.Team.Name}:</b> {string.Join(", ", engagement.GetTeamMembersOf(t.Team).Select(p => p.Name))}");
        return string.Join("\n", lines);
    }
}
