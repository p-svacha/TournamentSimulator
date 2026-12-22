using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Represents a single toggle in the tab navigation bar. Shows its linked panel when pressed.
/// </summary>
public class UI_TabButton : MonoBehaviour
{
    [Header("Elements")]
    public Image Background;
    public TextMeshProUGUI LabelText;
    public Button Button;

    [Header("Colors")]
    public Color DefaultColor = new Color(0.06f, 0.06f, 0.06f);
    public Color ToggledColor = new Color(0.22f, 0.22f, 0.22f);
    public Color DefaultTextColor = new Color(0.65f, 0.65f, 0.65f);
    public Color ToggledTextColor = Color.white;

    [Header("Tab Manager")]
    [Tooltip("The tab panel that is shown when this button is pressed. Set by the navigation bar.")]
    public UI_TabPanel TabPanel;

    public bool IsToggled { get; private set; }

    public event System.Action OnClick;

    /// <summary>
    /// Called by the navigation bar when it creates this button for the given panel.
    /// </summary>
    public void Init(UI_TabPanel panel)
    {
        TabPanel = panel;
        name = "TabButton_" + panel.TabName;
        LabelText.text = panel.TabName;

        Button.onClick.RemoveAllListeners();
        Button.onClick.AddListener(() => OnClick?.Invoke());

        SetToggled(false);
    }

    public void SetToggled(bool value)
    {
        IsToggled = value;
        Background.color = value ? ToggledColor : DefaultColor;
        LabelText.color = value ? ToggledTextColor : DefaultTextColor;
        LabelText.fontStyle = value ? FontStyles.Bold : FontStyles.Normal;
    }
}
