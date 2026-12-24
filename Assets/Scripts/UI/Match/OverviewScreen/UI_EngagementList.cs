using UnityEngine;

/// <summary>
/// The list of all engagements of a battle royale match, shown below the results in the match overview.
/// </summary>
public class UI_EngagementList : MonoBehaviour
{
    [Header("Elements")]
    public GameObject RowContainer;

    [Header("Prefabs")]
    public UI_EngagementRow RowPrefab;

    public void Init(MatchMode_BattleRoyale battleRoyale)
    {
        HelperFunctions.DestroyAllChildredImmediately(RowContainer);
        foreach (TeamMatch engagement in battleRoyale.Engagements) Instantiate(RowPrefab, RowContainer.transform).Init(engagement);
    }
}
