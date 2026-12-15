using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class EndScreenUI : MonoBehaviour
{
    [Header("องค์ประกอบหน้าต่างสรุปผล")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI detailText;
    [SerializeField] private TextMeshProUGUI actionButtonText;

    [Header("ตั้งค่าฉาก (Scene)")]
    [Tooltip("พิมพ์ชื่อ Scene ของหน้าเมนูหลักให้ตรงกับใน Build Settings")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("ตั้งค่าสีหัวข้อ")]
    [SerializeField] private Color summaryTitleColor = new Color(0.25f, 0.85f, 0.45f);
    [SerializeField] private Color gameOverTitleColor = new Color(0.95f, 0.3f, 0.3f);

    [Header("ตั้งค่าเวลาเมื่อขึ้นหน้าสรุป")]
    [SerializeField] private bool pauseGameOnShow = true;

    private void Awake()
    {
        Time.timeScale = 1f;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void ShowSummaryScreen(string reportText)
    {
        OpenScreen("สรุปผลประจำวัน (20:00 น.)", summaryTitleColor, reportText, "เริ่มวันถัดไป");
    }

    public void ShowGameOverScreen(string reasonText)
    {
        OpenScreen("ภารกิจล้มเหลว (GAME OVER)", gameOverTitleColor, reasonText, "ลองใหม่อีกครั้ง");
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

    // ปุ่มที่ 1: เริ่มวันถัดไป / ลองใหม่อีกครั้ง
    public void RestartDay()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ปุ่มที่ 2: กลับหน้าเมนูหลัก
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
}