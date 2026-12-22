using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Component that manages a tab view in the UI, where multiple panels can be switched between.
/// <br/>The tab buttons are not part of the screen: they are shown in a shared UI_TabNavigationBar (in the header) while the screen is active, so any screen can have tabs.
/// <br/>This component is usually attached to the screen that contains the tab view.
/// </summary>
public class UI_TabManager : MonoBehaviour
{
    [Header("Elements")]
    [Tooltip("All UI_TabPanels that are immediate children of this object will be registered in this TabManager")]
    public GameObject TabView;

    [Header("Settings")]
    [Tooltip("If true, one panel is always selected and cannot be deselected by clicking the active button")]
    public bool ForceSelection = true;

    public List<UI_TabPanel> TabPanels { get; private set; }

    /// <summary>
    /// Panel that is currently shown.
    /// </summary>
    public UI_TabPanel ActivePanel { get; private set; }

    private UI_TabNavigationBar NavigationBar;

    /// <summary>
    /// Needs to be called once when the UI is initialized, after all panels have been added to the tab view.
    /// </summary>
    public virtual void Init(UI_TabNavigationBar navigationBar)
    {
        NavigationBar = navigationBar;

        // Register all tab panels
        TabPanels = new List<UI_TabPanel>();
        foreach (Transform panelTransform in TabView.transform) // Take only immediate children so nested TabManagers work
        {
            UI_TabPanel tabPanel = panelTransform.GetComponent<UI_TabPanel>();
            if (tabPanel != null) TabPanels.Add(tabPanel);
        }

        // Initialize all panels and hide them initially
        foreach (UI_TabPanel panel in TabPanels) panel.Init();
        foreach (UI_TabPanel panel in TabPanels) panel.gameObject.SetActive(false);
    }

    /// <summary>
    /// Shows the tabs of this manager in the navigation bar. Needs to be called each time the screen is displayed, since switching screens hides the navigation bar.
    /// </summary>
    public void ShowNavigation()
    {
        NavigationBar.Show(this);
    }

    /// <summary>
    /// Called whenever a tab button of this manager is clicked by the user.
    /// </summary>
    public void OnTabButtonClicked(UI_TabButton button)
    {
        // If force selection is enabled and the active panel is clicked, do nothing
        if (ForceSelection && ActivePanel != null && ActivePanel == button.TabPanel) return;

        // If active panel is clicked and force selection is disabled, hide it
        if (ActivePanel != null && ActivePanel == button.TabPanel)
        {
            DeselectActivePanel();
            return;
        }

        ShowPanel(button.TabPanel);
    }

    /// <summary>
    /// Shows the given panel, hiding any previously active panel. Showing the already active panel shows it again (calls OnShow again).
    /// </summary>
    public void ShowPanel(UI_TabPanel panel)
    {
        // Deselect previously active panel
        DeselectActivePanel();

        // Show new panel
        panel.gameObject.SetActive(true);
        ActivePanel = panel;

        // Toggle the linked button if it exists
        if (ActivePanel.LinkedTabButton != null) ActivePanel.LinkedTabButton.SetToggled(true);

        ActivePanel.OnShow();
    }

    /// <summary>
    /// Deselects the currently active panel, hiding it.
    /// </summary>
    public void DeselectActivePanel()
    {
        if (ActivePanel == null) return;

        ActivePanel.gameObject.SetActive(false);
        if (ActivePanel.LinkedTabButton != null) ActivePanel.LinkedTabButton.SetToggled(false);

        UI_TabPanel activePanel = ActivePanel;
        ActivePanel = null;
        activePanel.OnHide();
    }
}
