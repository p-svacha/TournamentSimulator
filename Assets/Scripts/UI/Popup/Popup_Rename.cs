using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup to change a name that consists of two parts, like the first and last name of a player.
/// </summary>
public class Popup_Rename : PopupContent
{
    [Header("Elements")]
    public Text Label1;
    public InputField Input1;
    public Text Label2;
    public InputField Input2;
    public Text ErrorText;

    private string Title;
    private Func<string, string, string> TryRename;

    public override string PopupTitle => Title;

    /// <summary>
    /// Needs to be called before showing the popup.
    /// <br/>TryRename gets both (trimmed, non-empty) values when confirming and applies them. If they are not valid, it returns an error message and the popup stays open, null otherwise.
    /// </summary>
    public void Init(string title, string label1, string value1, string label2, string value2, Func<string, string, string> tryRename)
    {
        Title = title;
        Label1.text = label1;
        Input1.text = value1;
        Label2.text = label2;
        Input2.text = value2;
        TryRename = tryRename;
    }

    public override void OnInitShow()
    {
        ErrorText.text = "";
    }

    public override bool TryConfirm()
    {
        string value1 = Input1.text.Trim();
        string value2 = Input2.text.Trim();

        string error = value1 == "" || value2 == "" ? "Names can't be empty." : TryRename(value1, value2);
        ErrorText.text = error ?? "";
        return error == null;
    }

    public override void OnOkClick(TournamentSimulator simulator) { } // Already applied when confirming
}
