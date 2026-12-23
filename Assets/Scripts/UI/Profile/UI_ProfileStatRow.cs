using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row on a profile page showing a single stat, with an optional icon in front of the value.
/// </summary>
public class UI_ProfileStatRow : MonoBehaviour
{
    [Header("Elements")]
    public TextMeshProUGUI LabelText;
    public Image Icon;
    public TextMeshProUGUI ValueText;

    public void Init(string label, string value, Sprite icon = null)
    {
        LabelText.text = label;
        ValueText.text = value;
        Icon.gameObject.SetActive(icon != null);
        Icon.sprite = icon;
    }
}
