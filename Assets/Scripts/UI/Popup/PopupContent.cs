using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class PopupContent : MonoBehaviour
{
    public abstract string PopupTitle { get; }

    public abstract void OnInitShow();

    /// <summary>
    /// Called when clicking ok. If this returns false, the popup stays open and OnOkClick is not called.
    /// </summary>
    public virtual bool TryConfirm() => true;

    public abstract void OnOkClick(TournamentSimulator simulator);
}
