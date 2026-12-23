using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UI_Popup : MonoBehaviour
{
    public UI_Base BaseUI;

    [Header("Elements")]
    public Text TitleText;
    public Button CloseButton;
    public Button OkButton;
    public Button AbortButton;
    public GameObject ContentContainer;

    [Header("Popups")]
    public Popup_AddPlayer Popup_AddPlayer;
    public Popup_ScheduleTournament Popup_ScheduleTournament;
    public Popup_Rename Popup_Rename;

    public PopupContent ActivePopupContent;

    void Start()
    {
        CloseButton.onClick.AddListener(ClosePopup);
        AbortButton.onClick.AddListener(ClosePopup);
    }

    public PopupContent GetContent(PopupType type)
    {
        if (type == PopupType.AddPlayer) return Popup_AddPlayer;
        if (type == PopupType.ScheduleTournament) return Popup_ScheduleTournament;
        if (type == PopupType.Rename) return Popup_Rename;
        throw new System.Exception("no popup content defined for type " + type.ToString());
    }

    public void ShowPopup(PopupType type)
    {
        gameObject.SetActive(true);
        if (ActivePopupContent != null) ActivePopupContent.gameObject.SetActive(false);
        ActivePopupContent = GetContent(type);
        ActivePopupContent.gameObject.SetActive(true);

        TitleText.text = ActivePopupContent.PopupTitle;
        OkButton.onClick.RemoveAllListeners();
        OkButton.onClick.AddListener(OnOkButtonClick);

        ActivePopupContent.OnInitShow();
    }

    /// <summary>
    /// Shows the popup to change a name with two parts. See Popup_Rename.Init.
    /// </summary>
    public void ShowRenamePopup(string title, string label1, string value1, string label2, string value2, System.Func<string, string, string> tryRename)
    {
        Popup_Rename.Init(title, label1, value1, label2, value2, tryRename);
        ShowPopup(PopupType.Rename);
    }

    private void OnOkButtonClick()
    {
        if (!ActivePopupContent.TryConfirm()) return;
        ActivePopupContent.OnOkClick(BaseUI.Simulator);
        ClosePopup();
    }

    public void ClosePopup()
    {
        gameObject.SetActive(false);
    }

}
