using UnityEngine;

public class SatisfactionSystem : MonoBehaviour
{
    [Header("แฟ้มข้อมูลส่วนกลาง (ลาก Asset มาใส่)")]
    [SerializeField] private FloatVariable satisfactionData;

    [Header("ตั้งค่าความพึงพอใจเริ่มต้นและเกณฑ์แพ้")]
    [SerializeField] private float startingSatisfaction = 80f;
    [Tooltip("ความพึงพอใจต่ำกว่าค่านี้ = แพ้ทันที (หากใช้ DayCycleManager ค่านี้จะถูกอัปเดตรายวันให้อัตโนมัติ)")]
    [SerializeField] private float gameOverThreshold = 20f;

    private float currentGameOverThreshold = 20f;
    private bool isSystemActive = true;
    private bool hasInitialized = false;

    public float CurrentGameOverThreshold => currentGameOverThreshold;

    private void Awake()
    {
        currentGameOverThreshold = Mathf.Max(0f, gameOverThreshold);
    }

    private void OnEnable()
    {
        GameEvents.OnSatisfactionChanged += AdjustSatisfaction;
        GameEvents.OnDayEnded += StopSystem;
        GameEvents.OnBlackoutTriggered += StopSystem;
        GameEvents.OnCarbonGameOver += StopSystem;
        GameEvents.OnSatisfactionGameOver += StopSystem;
    }

    private void OnDisable()
    {
        GameEvents.OnSatisfactionChanged -= AdjustSatisfaction;
        GameEvents.OnDayEnded -= StopSystem;
        GameEvents.OnBlackoutTriggered -= StopSystem;
        GameEvents.OnCarbonGameOver -= StopSystem;
        GameEvents.OnSatisfactionGameOver -= StopSystem;
    }

    private void Start()
    {
        if (!hasInitialized)
        {
            ResetForNewDay();
        }
    }

    public void ResetForNewDay()
    {
        ResetForNewDay(startingSatisfaction, gameOverThreshold);
    }

    public void ResetForNewDay(float startValue, float minThreshold)
    {
        hasInitialized = true;
        isSystemActive = true;
        currentGameOverThreshold = Mathf.Max(0f, minThreshold);

        if (satisfactionData != null)
        {
            satisfactionData.ResetValue(Mathf.Clamp(startValue, 0f, satisfactionData.MaxValue));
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

        if (satisfactionData.Value < currentGameOverThreshold)
        {
            isSystemActive = false;
            GameEvents.OnSatisfactionGameOver?.Invoke();
        }
    }

    private void StopSystem()
    {
        isSystemActive = false;
    }
}