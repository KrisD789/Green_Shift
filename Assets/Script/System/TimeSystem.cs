using UnityEngine;

public class TimeSystem : MonoBehaviour
{
    [Header("ตั้งค่าเวลา (ตามกติกา 08:00 - 20:00 น.)")]
    [SerializeField] private float startHour = 8f;
    [SerializeField] private float endHour = 20f;
    [Tooltip("เวลาจริงกี่วินาที = 1 ชั่วโมงในเกม (เช่น 10 วิ = 1 ชม. เล่นจบวันใน 2 นาที)")]
    [SerializeField] private float realSecondsPerGameHour = 10f;
    [Tooltip("ปิดไว้เมื่อให้ DayCycleManager เป็นคนสั่งเริ่มวัน (เปิดเฉพาะฉากเทสเดี่ยว)")]
    [SerializeField] private bool autoStartOnStart = true;

    private float currentHour;
    private bool isDayRunning = false;

    public float CurrentHour => currentHour;
    public float StartHour => startHour;
    public float EndHour => endHour;
    public bool IsDayRunning => isDayRunning;

    private void Start()
    {
        if (autoStartOnStart)
        {
            StartNewDay();
        }
    }

    private void OnEnable()
    {
        GameEvents.OnBlackoutTriggered += StopDay;
        GameEvents.OnCarbonGameOver += StopDay;
        GameEvents.OnSatisfactionGameOver += StopDay;
    }

    private void OnDisable()
    {
        GameEvents.OnBlackoutTriggered -= StopDay;
        GameEvents.OnCarbonGameOver -= StopDay;
        GameEvents.OnSatisfactionGameOver -= StopDay;
    }

    public void StopDay() => isDayRunning = false;

    public void SetDaySpeed(float secondsPerGameHour)
    {
        realSecondsPerGameHour = Mathf.Max(0.1f, secondsPerGameHour);
    }

    public void StartNewDay()
    {
        currentHour = startHour;
        isDayRunning = true;
        GameEvents.OnTimeUpdated?.Invoke(currentHour);
    }

    private void Update()
    {
        if (!isDayRunning) return;

        float safeSecondsPerHour = Mathf.Max(0.1f, realSecondsPerGameHour);
        currentHour += Time.deltaTime / safeSecondsPerHour;

        if (currentHour >= endHour)
        {
            currentHour = endHour;
            isDayRunning = false;
            GameEvents.OnTimeUpdated?.Invoke(currentHour);

            Debug.Log("หมดเวลา 20:00 น. จบวันแล้ว!");
            GameEvents.OnDayEnded?.Invoke();
        }
        else
        {
            GameEvents.OnTimeUpdated?.Invoke(currentHour);
        }
    }
}