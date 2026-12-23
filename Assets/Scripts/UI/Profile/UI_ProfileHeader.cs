using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Header of a profile page (player, nation or club) with the flag or logo, the name and a button to rename the object.
/// </summary>
public class UI_ProfileHeader : MonoBehaviour
{
    [Header("Elements")]
    public Image Icon;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI SubtitleText;
    public Button RenameButton;

    /// <summary>
    /// Shows the given object. Passing null as rename action hides the rename button.
    /// </summary>
    public void Init(Sprite icon, string name, string subtitle, System.Action onRename)
    {
        Icon.sprite = icon;
        NameText.text = name;
        SubtitleText.text = subtitle;

        RenameButton.gameObject.SetActive(onRename != null);
        RenameButton.onClick.RemoveAllListeners();
        if (onRename != null) RenameButton.onClick.AddListener(() => onRename());
    }
}
