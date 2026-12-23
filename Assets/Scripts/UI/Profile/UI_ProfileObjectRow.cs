using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row on a profile page that represents another player or team, with two values about it. Clicking it opens the page of that object.
/// </summary>
public class UI_ProfileObjectRow : MonoBehaviour
{
    [Header("Elements")]
    public Image Background;
    public Image Icon;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI ValueText1;
    public TextMeshProUGUI ValueText2;

    public void Init(Player player, string value1, string value2)
    {
        Init(player.FlagBig, player.Name, value1, value2);
        gameObject.AddComponent<PlayerTooltipTarget>().Init(player);
        ClickTarget.Attach(Background, () => UI_Base.Instance.DisplayPlayer(player));
    }

    public void Init(Team team, string value1, string value2)
    {
        Init(team.FlagBig, team.Name, value1, value2);
        TeamTooltipTarget.Attach(Background, team);
        ClickTarget.Attach(Background, () => UI_Base.Instance.DisplayTeam(team));
    }

    private void Init(Sprite icon, string name, string value1, string value2)
    {
        Icon.sprite = icon;
        NameText.text = name;
        ValueText1.text = value1;
        ValueText2.text = value2;
    }
}
