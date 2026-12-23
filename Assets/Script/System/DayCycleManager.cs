using System;
using UnityEngine;
using UnityEngine.Events;

public enum DayState
{
    Ready,
    Playing,
    DaySummary,
    Victory,
    GameOver
}

public enum GameOverReason
{
    None,
    PowerOutage,
    LowSatisfaction,
    CarbonLimit
}

[Serializable]
public class DayPrefabUnlock
{
    [Min(1)]
    [Tooltip("เริ่มใช้ชุด Prefab นี้ตั้งแต่ Day ที่เท่าไหร่เป็นต้นไป (เช่น 1, 2, 3)")]
    public int unlockDay = 1;
    public GameObject[] studentPrefabs;
}

[Serializable]
public class DayConfig
{
    public string dayLabel = "Day 1";
    [Min(0.1f)] public float realSecondsPerGameHour = 10f;
    [Min(0.5f)] public float spawnInterval = 6f;
    [Min(0f)] public float firstSpawnDelay = 1f;
    public GameObject[] allowedStudentPrefabs;
    [Range(0f, 100f)] public float startingSatisfaction = 80f;
    [Range(0f, 100f)] public float minSatisfactionThreshold = 20f;
}

public class DayCycleManager : MonoBehaviour
{
    [Header("การอ้างอิงระบบ")]
    [SerializeField] private TimeSystem timeSystem;
    [SerializeField] private StudentSpawner spawner;
    [SerializeField] private EnergyCarbonSystem energyCarbonSystem;
    [SerializeField] private SatisfactionSystem satisfactionSystem;
    [SerializeField] private DayEvaluationSystem evaluationSystem;

    [Tooltip("เว้นว่างได้ ระบบจะค้นหา ZoneController ทั้งหมดในฉากให้อัตโนมัติ")]
    [SerializeField] private ZoneController[] zones;
    [SerializeField] private bool autoStartFirstDay = true;
    [SerializeField] private bool resetProgressOnNewGame = true;
    [SerializeField] private bool pauseTimeOnEndScreens = true;

    [Header("โหมดจำนวนวัน")]
    [Min(0)]
    [Tooltip("0 = เล่นไปเรื่อยๆ ไม่มีจบ (Endless) | มากกว่า 0 = เปิดหน้า Victory เมื่อผ่านครบจำนวนวันนั้น")]
    [SerializeField] private int totalDays = 0;

    [Header("ค่าเริ่มต้น (Day 1) และความเร็วในการเกิดคน")]
    [Min(0.1f)][SerializeField] private float baseSecondsPerGameHour = 10f;
    [Min(0.5f)][SerializeField] private float baseSpawnInterval = 6f;
    [Min(0f)][SerializeField] private float spawnIntervalDecreasePerDay = 0.4f;
    [Min(0.5f)][SerializeField] private float minSpawnInterval = 2f;
    [Min(0f)][SerializeField] private float firstSpawnDelay = 1f;

    [Header("ความพึงพอใจประจำวัน (รีเซ็ตทุกเช้า)")]
    [Range(0f, 100f)][SerializeField] private float startingSatisfaction = 80f;
    [Range(0f, 100f)][SerializeField] private float baseMinSatisfaction = 20f;
    [Min(0f)][SerializeField] private float satisfactionThresholdIncreasePerDay = 3f;
    [Range(0f, 95f)][SerializeField] private float maxMinSatisfaction = 50f;

    [Header("ทยอยปลดล็อกสายนักศึกษา (ไม่บังคับ — ปล่อยว่าง = ใช้ชุดจาก StudentSpawner)")]
    [SerializeField] private DayPrefabUnlock[] prefabUnlocks;

    [Header("UI Events (ผูกเปิด-ปิด Panel และข้อความทั้งหมดที่สคริปต์นี้ที่เดียว)")]
    public UnityEvent onResetDaySystems;
    public UnityEvent onDaySummary;
    public UnityEvent<string> onSummaryText;
    public UnityEvent onVictory;
    public UnityEvent onGameOver;
    public UnityEvent<string> onGameOverText;

    public DayState CurrentState { get; private set; } = DayState.Ready;
    public GameOverReason LastGameOverReason { get; private set; } = GameOverReason.None;
    public int CurrentDayIndex => currentDayIndex;
    public int CurrentDayNumber => currentDayIndex + 1;
    public string CurrentDayLabel => $"Day {CurrentDayNumber}";
    public bool IsEndless => totalDays <= 0;
    public bool IsFinalDay => !IsEndless && CurrentDayNumber >= totalDays;
    public DayConfig CurrentConfig => currentConfig;

    private int currentDayIndex;
    private DayConfig currentConfig;

    private void Awake()
    {
        if (zones == null || zones.Length == 0)
        {
            zones = FindObjectsByType<ZoneController>(FindObjectsSortMode.None);
        }

        if (energyCarbonSystem == null) energyCarbonSystem = FindFirstObjectByType<EnergyCarbonSystem>();
        if (satisfactionSystem == null) satisfactionSystem = FindFirstObjectByType<SatisfactionSystem>();
        if (evaluationSystem == null) evaluationSystem = FindFirstObjectByType<DayEvaluationSystem>();
    }

    private void OnEnable()
    {
        GameEvents.OnDayEnded += HandleDayEnded;
        GameEvents.OnBlackoutTriggered += HandleBlackoutTriggered;
        GameEvents.OnCarbonGameOver += HandleCarbonGameOver;
        GameEvents.OnSatisfactionGameOver += HandleSatisfactionGameOver;
    }

    private void OnDisable()
    {
        GameEvents.OnDayEnded -= HandleDayEnded;
        GameEvents.OnBlackoutTriggered -= HandleBlackoutTriggered;
        GameEvents.OnCarbonGameOver -= HandleCarbonGameOver;
        GameEvents.OnSatisfactionGameOver -= HandleSatisfactionGameOver;
    }

    private void Start()
    {
        if (autoStartFirstDay)
        {
            StartNewGame();
        }
    }

    private void OnDestroy()
    {
        if (pauseTimeOnEndScreens && CurrentState != DayState.Playing)
        {
            Time.timeScale = 1f;
        }
    }

    public void StartNewGame()
    {
        if (resetProgressOnNewGame && evaluationSystem != null)
        {
            evaluationSystem.ResetAllProgress();
        }

        StartDay(0);
    }

    public void RetryCurrentDay() => StartDay(currentDayIndex);

    public void StartNextDay()
    {
        if (IsFinalDay)
        {
            EnterVictory();
            return;
        }

        StartDay(currentDayIndex + 1);
    }

    public void StartDay(int dayIndex)
    {
        currentDayIndex = totalDays > 0
            ? Mathf.Clamp(dayIndex, 0, totalDays - 1)
            : Mathf.Max(0, dayIndex);

        currentConfig = BuildConfigForDay(currentDayIndex);

        LastGameOverReason = GameOverReason.None;
        Time.timeScale = 1f;

        if (spawner != null) spawner.ResetForNewDay();
        if (timeSystem != null) timeSystem.StopDay();

        // ล้างที่นั่งและปิดไฟทุกห้องก่อนรีเซ็ตตัวเลขกลาง
        if (zones != null)
        {
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] != null) zones[i].ResetZoneForNewDay(false);
            }
        }

        if (energyCarbonSystem != null) energyCarbonSystem.ResetForNewDay();
        if (satisfactionSystem != null)
        {
            satisfactionSystem.ResetForNewDay(
                currentConfig.startingSatisfaction,
                currentConfig.minSatisfactionThreshold
            );
        }
        if (evaluationSystem != null) evaluationSystem.ResetDailyStats();

        // ปิดหน้าต่างสรุป / Winner / Game Over
        onResetDaySystems?.Invoke();

        CurrentState = DayState.Playing;

        if (timeSystem != null)
        {
            timeSystem.SetDaySpeed(currentConfig.realSecondsPerGameHour);
            timeSystem.StartNewDay();
        }

        if (spawner != null)
        {
            spawner.BeginDay(
                currentConfig.allowedStudentPrefabs,
                currentConfig.spawnInterval,
                currentConfig.firstSpawnDelay
            );
        }
    }

    public DayConfig BuildConfigForDay(int dayIndex)
    {
        int safeIndex = Mathf.Max(0, dayIndex);
        int dayNumber = safeIndex + 1;

        float computedSpawnInterval = Mathf.Max(
            minSpawnInterval,
            baseSpawnInterval - (spawnIntervalDecreasePerDay * safeIndex)
        );

        float safeCap = Mathf.Min(maxMinSatisfaction, Mathf.Max(0f, startingSatisfaction - 5f));
        float computedMinSatisfaction = Mathf.Min(
            safeCap,
            baseMinSatisfaction + (satisfactionThresholdIncreasePerDay * safeIndex)
        );

        return new DayConfig
        {
            dayLabel = $"Day {dayNumber}",
            realSecondsPerGameHour = Mathf.Max(0.1f, baseSecondsPerGameHour),
            spawnInterval = computedSpawnInterval,
            firstSpawnDelay = Mathf.Max(0f, firstSpawnDelay),
            allowedStudentPrefabs = GetAllowedPrefabsForDay(dayNumber),
            startingSatisfaction = startingSatisfaction,
            minSatisfactionThreshold = computedMinSatisfaction
        };
    }

    private GameObject[] GetAllowedPrefabsForDay(int dayNumber)
    {
        if (prefabUnlocks == null || prefabUnlocks.Length == 0)
            return null;

        int bestUnlockDay = -1;
        GameObject[] chosen = null;

        for (int i = 0; i < prefabUnlocks.Length; i++)
        {
            DayPrefabUnlock entry = prefabUnlocks[i];
            if (entry == null || entry.studentPrefabs == null || entry.studentPrefabs.Length == 0)
                continue;

            if (entry.unlockDay <= dayNumber && entry.unlockDay > bestUnlockDay)
            {
                bestUnlockDay = entry.unlockDay;
                chosen = entry.studentPrefabs;
            }
        }

        return chosen;
    }

    private void HandleDayEnded()
    {
        if (CurrentState != DayState.Playing) return;

        StopDaySystems();
        CurrentState = DayState.DaySummary;
        if (pauseTimeOnEndScreens) Time.timeScale = 0f;

        string summary = evaluationSystem != null
            ? evaluationSystem.EvaluateDay(CurrentDayNumber, out _)
            : $"Day {CurrentDayNumber}: จบวันแล้ว!";

        onSummaryText?.Invoke(summary);
        onDaySummary?.Invoke();
    }

    private void HandleBlackoutTriggered() => TriggerGameOver(GameOverReason.PowerOutage);
    private void HandleCarbonGameOver() => TriggerGameOver(GameOverReason.CarbonLimit);
    private void HandleSatisfactionGameOver() => TriggerGameOver(GameOverReason.LowSatisfaction);

    private void EnterVictory()
    {
        StopDaySystems();
        CurrentState = DayState.Victory;
        if (pauseTimeOnEndScreens) Time.timeScale = 0f;

        onVictory?.Invoke();
    }

    private void TriggerGameOver(GameOverReason reason)
    {
        if (CurrentState != DayState.Playing) return;

        StopDaySystems();
        LastGameOverReason = reason;
        CurrentState = DayState.GameOver;
        if (pauseTimeOnEndScreens) Time.timeScale = 0f;

        string reasonText = GetGameOverMessage(reason);
        Debug.LogWarning(reasonText);

        onGameOverText?.Invoke(reasonText);
        onGameOver?.Invoke();
    }

    private string GetGameOverMessage(GameOverReason reason)
    {
        string headline = reason switch
        {
            GameOverReason.PowerOutage => "GAME OVER: ภาระไฟฟ้าเกิน 100 kW เกิน 3 วินาที ระบบไฟทั้งอาคารตัดการทำงาน!",
            GameOverReason.CarbonLimit => "GAME OVER: ระดับคาร์บอนพุ่งเต็ม 100 หน่วย เกินขีดจำกัดมาตรฐานห้องสมุดสีเขียว!",
            GameOverReason.LowSatisfaction => "GAME OVER: ความพึงพอใจของนักศึกษาต่ำกว่าเกณฑ์ที่กำหนด!",
            _ => "GAME OVER"
        };

        if (evaluationSystem != null)
        {
            return $"{headline}\nจบที่ Day {CurrentDayNumber} | ดูแลสำเร็จวันนี้ {evaluationSystem.ServedStudentsToday} คน (สะสม {evaluationSystem.TotalServedStudents} คน)";
        }

        return $"{headline}\nจบที่ Day {CurrentDayNumber}";
    }

    private void StopDaySystems()
    {
        if (spawner != null) spawner.StopSpawning();
        if (timeSystem != null) timeSystem.StopDay();
    }
}