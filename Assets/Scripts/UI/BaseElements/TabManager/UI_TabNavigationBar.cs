using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A screen-independent bar of tab buttons. It doesn't own any panels itself: a UI_TabManager shows its tabs here while its screen is active.
/// <br/>Supports any amount of tabs and is hidden by default.
/// <br/>The first UI_TabButton child is used as template for all buttons, any other children (like example buttons in the scene) get removed on Init.
/// </summary>
public class UI_TabNavigationBar : MonoBehaviour
{
    /// <summary>
    /// The tab manager whose tabs are currently shown, or null if the bar is hidden.
    /// </summary>
    public UI_TabManager ActiveManager { get; private set; }

    private UI_TabButton ButtonTemplate;
    private List<UI_TabButton> TabButtons = new List<UI_TabButton>();

    /// <summary>
    /// Needs to be called once when the UI is initialized. Hides the bar.
    /// </summary>
    public void Init()
    {
        ButtonTemplate = GetComponentInChildren<UI_TabButton>(true);
        if (ButtonTemplate == null) throw new System.Exception("The tab navigation bar needs a UI_TabButton child as template.");
        ButtonTemplate.gameObject.SetActive(false);

        foreach (Transform child in transform)
        {
            if (child != ButtonTemplate.transform) Destroy(child.gameObject);
        }

        Hide();
    }

    /// <summary>
    /// Shows one button per panel of the given tab manager, replacing any tabs shown before.
    /// </summary>
    public void Show(UI_TabManager manager)
    {
        Clear();
        ActiveManager = manager;

        foreach (UI_TabPanel panel in manager.TabPanels)
        {
            UI_TabButton button = Instantiate(ButtonTemplate, transform);
            button.gameObject.SetActive(true);
            button.Init(panel);
            panel.LinkedTabButton = button;
            button.OnClick += () => manager.OnTabButtonClicked(button);
            button.SetToggled(manager.ActivePanel == panel);
            TabButtons.Add(button);
        }

        gameObject.SetActive(true);
    }

    /// <summary>
    /// Removes all tabs and hides the bar.
    /// </summary>
    public void Hide()
    {
        Clear();
        ActiveManager = null;
        gameObject.SetActive(false);
    }

    private void Clear()
    {
        if (ActiveManager != null)
        {
            foreach (UI_TabPanel panel in ActiveManager.TabPanels) panel.LinkedTabButton = null;
        }
        foreach (UI_TabButton button in TabButtons) Destroy(button.gameObject);
        TabButtons.Clear();
    }
}
