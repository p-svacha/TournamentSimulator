using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_Header : MonoBehaviour
{
    [HideInInspector]
    public UI_Base BaseUI;

    [Header("Elements")]
    public TextMeshProUGUI TimeText;
    public Button NextDayButton;
    public Button SettingsButton;
    public GameObject SettingsSubmenu;
    public Button SaveButton;
    [Tooltip("Shared tab navigation bar in the middle of the header. Screens with tabs show their tabs here, hidden otherwise.")]
    public UI_TabNavigationBar TabNavigationBar;
    [Tooltip("Simulation speed slider on the right side of the header. Only visible during match simulations.")]
    public UI_SimulationSpeedControl SimulationSpeedControl;

    [Header("Prefabs")]
    public GameObject SubmenuOption;

    [Header("State")]
    public GameObject ActiveSubmenu;

    public void Init(UI_Base baseUI)
    {
        BaseUI = baseUI;
        InitSettingsSubmenu();
        TabNavigationBar.Init();
        SimulationSpeedControl.Init();
        NextDayButton.onClick.AddListener(() => baseUI.Simulator.GoToNextDay());
        SaveButton.onClick.AddListener(() => BaseUI.Simulator.Save());
    }

    public void UpdateTime(int season, int quarter, int day)
    {
        TimeText.text = Database.GetDateString(season, quarter, day);
        NextDayButton.gameObject.SetActive(BaseUI.Simulator.CanGoToNextDay());
    }

    /// <summary>
    /// Debug / test options. None of them save: the save button, the next day and finished matches are the only things that persist.
    /// </summary>
    private void InitSettingsSubmenu()
    {
        SettingsButton.onClick.AddListener(() => ToggleSubmenu(SettingsSubmenu));
        AddSubmenuOption(SettingsSubmenu, "Add Random Player", () => OpenPopupThroughSubmenu(PopupType.AddPlayer));
        AddSubmenuOption(SettingsSubmenu, "Shuffle Skills", ShuffleSkills);
        AddSubmenuOption(SettingsSubmenu, "Schedule Tournament", () => OpenPopupThroughSubmenu(PopupType.ScheduleTournament));
        AddSubmenuOption(SettingsSubmenu, "Print Club Names", PrintClubNames);
        SettingsSubmenu.SetActive(false);
    }

    private void ToggleSubmenu(GameObject submenu)
    {
        if(submenu == ActiveSubmenu)
        {
            CloseSubmenu();
        }
        else
        {
            ActiveSubmenu = submenu;
            submenu.SetActive(true);
        }
    }

    private void CloseSubmenu()
    {
        if(ActiveSubmenu != null) ActiveSubmenu.SetActive(false);
        ActiveSubmenu = null;
    }

    private void ShuffleSkills()
    {
        SeasonTransitionManager.ApplyEndOfSeasonSkillDrift();
        CloseSubmenu();
    }

    private void PrintClubNames()
    {
        List<string> names = new List<string>();
        for (int i = 0; i < 10; i++) names.Add(ClubNameGenerator.GenerateName(names));
        Debug.Log("Generated club names:\n" + string.Join("\n", names));
        CloseSubmenu();
    }

    private void AddSubmenuOption(GameObject submenu, string text, Action action)
    {
        GameObject option = Instantiate(SubmenuOption, submenu.transform);
        option.GetComponentInChildren<Text>().text = text;
        option.GetComponent<Button>().onClick.AddListener(delegate { action(); });
    }

    private void OpenPopupThroughSubmenu(PopupType type)
    {
        CloseSubmenu();
        BaseUI.Popup.ShowPopup(type);
    }
}
