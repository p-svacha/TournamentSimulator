using UnityEngine;

/// <summary>
/// Represents a single content panel in the tab view of a UI_TabManager.
/// <br/>Usually UI_TabPanel is not used directly but inherited, overriding OnShow and OnHide to implement custom behavior.
/// </summary>
[DisallowMultipleComponent]
public class UI_TabPanel : MonoBehaviour
{
    [Header("Tab Manager")]
    [Tooltip("The label of the tab button in the navigation bar that shows this panel.")]
    public string TabName;

    /// <summary>
    /// The tab button that is active when this panel is shown. Set by the navigation bar when it creates the buttons.
    /// </summary>
    [HideInInspector]
    public UI_TabButton LinkedTabButton;

    /// <summary>
    /// Called once by this panel's TabManager when the UI is initialized.
    /// </summary>
    public virtual void Init() { }

    /// <summary>
    /// Called when this tab panel gets shown. When this is called, UI_TabManager's ActivePanel has already been set to this panel.
    /// </summary>
    public virtual void OnShow() { }

    /// <summary>
    /// Called after this panel gets hidden. When this is called, UI_TabManager's ActivePanel has already been set to null.
    /// </summary>
    public virtual void OnHide() { }
}
