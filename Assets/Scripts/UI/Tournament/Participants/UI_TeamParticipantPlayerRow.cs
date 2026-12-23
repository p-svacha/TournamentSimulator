using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A player row in a team card of the participants tab: flag, name and how many times the player has won the tournament.
/// </summary>
public class UI_TeamParticipantPlayerRow : MonoBehaviour
{
    [Header("Elements")]
    public Image Background;
    public Image Flag;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI AwardCountText;
    [Tooltip("Award icons, shown from left to right. With more awards than icons, only one icon is shown together with the count (like \"x5\").")]
    public Image[] AwardIcons;

    [Header("Colors")]
    public Color EvenRowColor = new Color(0.2844f, 0.2844f, 0.2844f);
    public Color OddRowColor = new Color(0.2533f, 0.2533f, 0.2533f);

    public void Init(Player player, int index, int numAwards)
    {
        Background.color = index % 2 == 0 ? EvenRowColor : OddRowColor;
        Flag.sprite = player.FlagSmall;
        NameText.text = player.Name;
        GetComponent<PlayerTooltipTarget>().Init(player);
        ClickTarget.Attach(Background, () => UI_Base.Instance.DisplayPlayer(player));

        // Awards
        bool showCount = numAwards > AwardIcons.Length;
        AwardCountText.gameObject.SetActive(showCount);
        AwardCountText.text = "x" + numAwards;
        int numIcons = showCount ? 1 : numAwards;
        for (int i = 0; i < AwardIcons.Length; i++) AwardIcons[i].gameObject.SetActive(i < numIcons);
    }
}
