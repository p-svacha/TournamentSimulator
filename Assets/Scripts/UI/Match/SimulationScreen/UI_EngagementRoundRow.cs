using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
/// A row in the round list of a battle royale engagement. Shows the skill of the round on the left and a cell for each team, placed below its team card.
/// </summary>
public class UI_EngagementRoundRow : MonoBehaviour
{
    [Header("Elements")]
    public TextMeshProUGUI SkillText;
    public GameObject CellContainer;

    [Header("Prefabs")]
    public UI_EngagementRoundCell CellPrefab;

    [Header("Colors")]
    public Color UpcomingColor = new Color(0.45f, 0.45f, 0.45f);
    public Color CurrentColor = Color.white;
    public Color PlayedColor = new Color(0.75f, 0.75f, 0.75f);

    private Dictionary<Team, UI_EngagementRoundCell> Cells;

    public void Init(SkillDef skill, List<Team> teams)
    {
        SkillText.text = skill.LabelCap;
        SkillText.color = UpcomingColor;

        HelperFunctions.DestroyAllChildredImmediately(CellContainer);
        Cells = new Dictionary<Team, UI_EngagementRoundCell>();
        foreach (Team team in teams)
        {
            UI_EngagementRoundCell cell = Instantiate(CellPrefab, CellContainer.transform);
            cell.Init();
            Cells.Add(team, cell);
        }
    }

    /// <summary>
    /// Highlights this row as the round that is currently being played.
    /// </summary>
    public void SetAsCurrent() => SkillText.color = CurrentColor;

    public void AddResult(Team team, PlayerMatchRound result) => Cells[team].AddResult(result);

    /// <summary>
    /// Marks the round as played, shows the points of each team and highlights the winner.
    /// </summary>
    public void Conclude(Dictionary<Team, int> teamPoints)
    {
        SkillText.color = PlayedColor;
        int bestPoints = teamPoints.Values.Max();
        foreach (KeyValuePair<Team, int> kvp in teamPoints) Cells[kvp.Key].Conclude(kvp.Value, isWinner: kvp.Value > 0 && kvp.Value == bestPoints);
    }
}
