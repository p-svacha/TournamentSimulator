using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_MatchOverviewHeader : MonoBehaviour
{
    [Header("Elements")]
    public TextMeshProUGUI TitleText;
    public TextMeshProUGUI TournamentText;
    public TextMeshProUGUI DateText;

    public Button BackButton;
    public Button StartMatchButton;

    public void DisplayMatch(UI_Base baseUI, Match match)
    {
        // Reset button listeners
        BackButton.onClick.RemoveAllListeners();
        StartMatchButton.onClick.RemoveAllListeners();

        // Headers
        TitleText.text = match.Name;
        TournamentText.text = match.Tournament.Name;
        DateText.text = match.Location == null ? match.DateString : $"{match.DateString} | {match.Location.Name}";

        BackButton.onClick.AddListener(() => baseUI.DisplayTournament(match.Tournament));

        StartMatchButton.gameObject.SetActive(match.CanStartMatch());
        StartMatchButton.onClick.AddListener(() => match.StartSimulation());
    }
}
