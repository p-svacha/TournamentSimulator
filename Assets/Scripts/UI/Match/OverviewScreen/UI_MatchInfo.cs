using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Two rows of general information about a match: tournament and step on top, date and location below.
/// </summary>
public class UI_MatchInfo : MonoBehaviour
{
    [Header("Elements")]
    public TextMeshProUGUI TournamentText;
    public TextMeshProUGUI DateText;
    public Image LocationFlag;
    public SimpleTooltipTarget LocationTooltip;

    public void DisplayMatch(Match match)
    {
        // Row 1: Tournament | Step
        string step = match.Tournament.GetMatchDayTitle(match);
        TournamentText.text = string.IsNullOrEmpty(step) ? match.Tournament.Name : $"{match.Tournament.Name} | {step}";

        // Row 2: Date | Location
        bool hasLocation = match.Location != null;
        DateText.text = hasLocation ? $"{match.DateString} |" : match.DateString;
        LocationFlag.gameObject.SetActive(hasLocation);
        if (hasLocation)
        {
            LocationFlag.sprite = match.Location.FlagSmall;
            LocationTooltip.Init(() => $"Match location: {match.Location.Name}", DateText.font);
        }
    }
}
