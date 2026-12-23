using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Slider in the main header that controls how fast the currently running match is simulated.
/// <br/>Only visible during a match simulation. The speed can be changed at any time and applies immediately.
/// </summary>
public class UI_SimulationSpeedControl : MonoBehaviour
{
    /// <summary>
    /// Time in seconds between simulation steps for each speed, from slowest (speed 1) to fastest.
    /// </summary>
    private static readonly float[] STEP_TIMES = { 3f, 1.5f, 1f, 0.5f, 0.1f, 0.03f };

    /// <summary>
    /// The speed (starting at 1) that every match simulation starts with.
    /// </summary>
    private const int DEFAULT_SPEED = 2;

    [Header("Elements")]
    public Slider Slider;
    public TextMeshProUGUI LabelText;

    /// <summary>
    /// Time in seconds between simulation steps at the currently selected speed.
    /// </summary>
    public float StepTime => STEP_TIMES[Speed - 1];

    private int Speed => Mathf.RoundToInt(Slider.value);

    /// <summary>
    /// Needs to be called once when the UI is initialized. Hides the control.
    /// </summary>
    public void Init()
    {
        Slider.wholeNumbers = true;
        Slider.minValue = 1;
        Slider.maxValue = STEP_TIMES.Length;
        Slider.onValueChanged.AddListener(_ => UpdateLabel());
        Hide();
    }

    /// <summary>
    /// Shows the control and resets it to the default speed.
    /// </summary>
    public void Show()
    {
        Slider.value = DEFAULT_SPEED;
        UpdateLabel();
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void UpdateLabel()
    {
        LabelText.text = $"Speed {Speed}";
    }
}
