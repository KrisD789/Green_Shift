using UnityEngine;
using TMPro;

public class ClockUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI clockText;

    private void OnEnable()
    {
        GameEvents.OnTimeUpdated += UpdateClockDisplay;
    }

    private void OnDisable()
    {
        GameEvents.OnTimeUpdated -= UpdateClockDisplay;
    }

    private void UpdateClockDisplay(float hourFloat)
    {
        if (clockText == null) return;

        int hours = Mathf.FloorToInt(hourFloat);
        int minutes = Mathf.FloorToInt((hourFloat - hours) * 60f);

        clockText.text = $"{hours:00}:{minutes:00}";
    }
}