using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class EndScreenUI : MonoBehaviour
{
    [Header("การอ้างอิงระบบจัดการวัน")]
    [Tooltip("เว้นว่างได้ ระบบจะค้นหา DayCycleManager ในฉากให้อัตโนมัติ")]
    [SerializeField] private DayCycleManager dayCycleManager;

    [Header("องค์ประกอบหน้าต่างสรุปผล")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI detailText;
    [SerializeField] private TextMeshProUGUI actionButtonText;

    [Header("ตั้งค่าฉาก (Scene)")]
    [Tooltip("พิมพ์ชื่อ Scene ของหน้าเมนูหลักให้ตรงกับใน Build Profiles / Build Settings")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("ตั้งค่าสีหัวข้อ")]
    [SerializeField] private Color summaryTitleColor = new Color(0.25f, 0.85f, 0.45f);
    [SerializeField] private Color victoryTitleColor = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color gameOverTitleColor = new Color(0.95f, 0.3f, 0.3f);

    [Header("ตั้งค่าเวลาเมื่อขึ้นหน้าสรุป")]
    [SerializeField] private bool pauseGameOnShow = true;

    private DayState currentScreenMode = DayState.Ready;

    private void Awake()
    {
        if (dayCycleManager == null)
        {
            dayCycleManager = FindFirstObjectByType<DayCycleManager>();
        }

        Time.timeScale = 1f;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void ShowSummaryScreen(string reportText)
    {
        currentScreenMode = DayState.DaySummary;
        OpenScreen("สรุปผลประจำวัน (20:00 น.)", summaryTitleColor, reportText, "เริ่มวันถัดไป");
    }

    public void ShowGameOverScreen(string reasonText)
    {
        currentScreenMode = DayState.GameOver;
        OpenScreen("ภารกิจล้มเหลว (GAME OVER)", gameOverTitleColor, reasonText, "ลองใหม่อีกครั้ง");
    }

    // ผูกกับ On Victory () ของ DayCycleManager ได้เลย (ไม่ต้องรับข้อความ)
    public void ShowVictoryScreen()
    {
        currentScreenMode = DayState.Victory;
        OpenScreen("ยินดีด้วย! ผ่านทุกวันแล้ว", victoryTitleColor, "คุณบริหารห้องสมุดสีเขียวครบตามเป้าหมายแล้ว!", "เล่นใหม่อีกครั้ง");
    }

    // ผูกกับ On Reset Day Systems () ของ DayCycleManager เพื่อปิดหน้าต่างทุกครั้งที่เริ่มวันใหม่
    public void HideScreen()
    {
        currentScreenMode = DayState.Playing;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void OpenScreen(string title, Color titleColor, string detail, string buttonLabel)
    {
        if (panelRoot != null) panelRoot.SetActive(true);

        if (titleText != null)
        {
            titleText.text = title;
            titleText.color = titleColor;
        }

        if (detailText != null) detailText.text = detail;
        if (actionButtonText != null) actionButtonText.text = buttonLabel;

        if (pauseGameOnShow) Time.timeScale = 0f;
    }

    // ปุ่มหลัก (ใช้ปุ่มเดียวได้ทั้ง Continue / Retry / Play Again ตามหน้าจอที่เปิดอยู่)
    public void OnPrimaryActionClicked()
    {
        switch (currentScreenMode)
        {
            case DayState.DaySummary:
                ContinueToNextDay();
                break;
            case DayState.GameOver:
                RetryCurrentDay();
                break;
            case DayState.Victory:
                RestartNewGame();
                break;
            default:
                RestartNewGame();
                break;
        }
    }

    // คงชื่อเมธอดเดิมไว้กันปุ่มที่ผูกไว้หลุด (ทำงานตามสถานะหน้าจอแทนการโหลดฉากกลับ Day 1)
    public void RestartDay()
    {
        OnPrimaryActionClicked();
    }

    // ปุ่มเริ่มวันถัดไป (Continue) — เล่น Day+1 ต่อและเก็บแต้ม Green Points สะสมไว้
    public void ContinueToNextDay()
    {
        EnsureManager();
        HideScreen();
        Time.timeScale = 1f;

        if (dayCycleManager != null)
        {
            dayCycleManager.StartNextDay();
        }
        else
        {
            Debug.LogWarning("ไม่พบ DayCycleManager ในฉาก จึงโหลดฉากใหม่แทน");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    // ปุ่มลองใหม่อีกครั้ง (Retry) — เล่นวันเดิมซ้ำ
    public void RetryCurrentDay()
    {
        EnsureManager();
        HideScreen();
        Time.timeScale = 1f;

        if (dayCycleManager != null)
        {
            dayCycleManager.RetryCurrentDay();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    // ปุ่มเริ่มเกมใหม่ทั้งหมด (Reset / New Game) — กลับ Day 1 และล้างแต้ม/สถิติสะสม
    public void RestartNewGame()
    {
        EnsureManager();
        HideScreen();
        Time.timeScale = 1f;

        if (dayCycleManager != null)
        {
            dayCycleManager.StartNewGame();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    // ปุ่มกลับหน้าเมนูหลัก
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;

        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
        else
        {
            Debug.LogWarning($"ยังไม่พบฉาก '{mainMenuSceneName}' ใน Build Profiles / Build Settings!");
        }
    }

    private void EnsureManager()
    {
        if (dayCycleManager == null)
        {
            dayCycleManager = FindFirstObjectByType<DayCycleManager>();
        }
    }
}