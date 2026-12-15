using UnityEngine;

public class TimeSystem : MonoBehaviour
{
    [Header("ตั้งค่าเวลา (ตามกติกา 08:00 - 20:00 น.)")]
    [SerializeField] private float startHour = 8f;
    [SerializeField] private float endHour = 20f;
    [Tooltip("เวลาจริงกี่วินาที = 1 ชั่วโมงในเกม (เช่น 10 วิ = 1 ชม. เล่นจบวันใน 2 นาที)")]
    [SerializeField] private float realSecondsPerGameHour = 10f;

    private float currentHour;
    private bool isDayRunning = false;

    private void Start()
    {
        StartNewDay();
    }

    private void OnEnable()
    {
        GameEvents.OnBlackoutTriggered += StopDay;
        GameEvents.OnCarbonGameOver += StopDay;
    }

    private void OnDisable()
    {
        GameEvents.OnBlackoutTriggered -= StopDay;
        GameEvents.OnCarbonGameOver -= StopDay;
    }

    private void StopDay() => isDayRunning = false;

    public void StartNewDay()
    {
        currentHour = startHour;
        isDayRunning = true;
        GameEvents.OnTimeUpdated?.Invoke(currentHour);
    }

    private void Update()
    {
        if (!isDayRunning) return;

        // เดินเวลาตามสัดส่วนวินาทีจริง
        currentHour += Time.deltaTime / realSecondsPerGameHour;

        if (currentHour >= endHour)
        {
            currentHour = endHour;
            isDayRunning = false;
            GameEvents.OnTimeUpdated?.Invoke(currentHour);

            Debug.Log("หมดเวลา 20:00 น. จบวันแล้ว!");
            GameEvents.OnDayEnded?.Invoke(); // ตะโกนบอกทุกระบบว่าจบวัน
        }
        else
        {
            GameEvents.OnTimeUpdated?.Invoke(currentHour);
        }
    }
}
