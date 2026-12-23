using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Card of a team in the participants tab (Liquipedia style): logo, name, how the team qualified and its players.
/// </summary>
public class UI_TeamParticipantCard : MonoBehaviour
{
    [Header("Elements")]
    public Image Logo;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI QualificationText;
    public GameObject PlayerContainer;

    [Header("Prefabs")]
    public UI_TeamParticipantPlayerRow PlayerRowPrefab;

    /// <summary>
    /// Shows the given team with the given players. numAwards returns how many times a player has won this tournament.
    /// </summary>
    public void Init(Team team, string qualificationLabel, List<Player> players, System.Func<Player, int> numAwards)
    {
        name = "TeamCard_" + team.Name;

        Logo.sprite = team.FlagBig;
        TeamTooltipTarget.Attach(Logo, team);

        NameText.text = team.Name;
        TeamTooltipTarget.Attach(NameText, team);
        ClickTarget.AttachToName(NameText, Logo, () => UI_Base.Instance.DisplayTeam(team));

        QualificationText.text = qualificationLabel ?? "";

        HelperFunctions.DestroyAllChildredImmediately(PlayerContainer);
        for (int i = 0; i < players.Count; i++)
        {
            UI_TeamParticipantPlayerRow row = Instantiate(PlayerRowPrefab, PlayerContainer.transform);
            row.Init(players[i], i, numAwards(players[i]));
        }
    }
}
