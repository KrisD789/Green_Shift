using UnityEngine;

public class SatisfactionSystem : MonoBehaviour
{
    [Header("แฟ้มข้อมูลส่วนกลาง (ลาก Asset มาใส่)")]
    [SerializeField] private FloatVariable satisfactionData;

    [Header("ตั้งค่าความพึงพอใจเริ่มต้น")]
    [SerializeField] private float startingSatisfaction = 80f;

    private bool isSystemActive = true;

    private void OnEnable()
    {
        GameEvents.OnSatisfactionChanged += AdjustSatisfaction;
        GameEvents.OnDayEnded += StopSystem;
        GameEvents.OnBlackoutTriggered += StopSystem;
        GameEvents.OnCarbonGameOver += StopSystem;
    }

    private void OnDisable()
    {
        GameEvents.OnSatisfactionChanged -= AdjustSatisfaction;
        GameEvents.OnDayEnded -= StopSystem;
        GameEvents.OnBlackoutTriggered -= StopSystem;
        GameEvents.OnCarbonGameOver -= StopSystem;
    }

    private void Start()
    {
        isSystemActive = true;
        if (satisfactionData != null)
        {
            satisfactionData.ResetValue(startingSatisfaction);
        }
    }

    private void AdjustSatisfaction(float delta)
    {
        if (!isSystemActive || satisfactionData == null) return;

        satisfactionData.Value = Mathf.Clamp(
            satisfactionData.Value + delta,
            0f,
            satisfactionData.MaxValue
        );
    }

    private void StopSystem()
    {
        isSystemActive = false;
    }
}