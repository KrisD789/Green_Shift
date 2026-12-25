using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(StudentAI))]
public class StudentArchetypeUI : MonoBehaviour
{
    [Header("ลากมาแค่ 2 ช่องพอ (ที่เหลือโค้ดหาเอง)")]
    [SerializeField] private GameObject typeBadge;   // ลาก St-Type, icon
    [SerializeField] private GameObject progressBar; // ลาก St-Progess

    [Header("สีหลอดความคืบหน้า")]
    [SerializeField] private Color startColor = new Color(0.25f, 0.75f, 1f);
    [SerializeField] private Color doneColor = new Color(0.25f, 0.9f, 0.45f);
    [Tooltip("สีหลอดเมื่อสายโน้ตบุ๊ก (L) นั่งนอก Tech Zone และเรียนช้าลง")]
    [SerializeField] private Color slowedColor = new Color(1f, 0.65f, 0.15f);
    [Tooltip("ข้อความต่อท้าย % ตอนช้าลง (เช่น ' !' — ปล่อยว่างได้กันล้นกรอบ)")]
    [SerializeField] private string slowedTextSuffix = "";



    private StudentAI studentAI;
    private Camera mainCam;
    private GameObject canvasObj;

    private Image badgeBg;
    private TextMeshProUGUI badgeText;
    private Image progressFill;
    private TextMeshProUGUI progressText;

    private void Awake()
    {
        studentAI = GetComponent<StudentAI>();
        mainCam = Camera.main;

        if (typeBadge != null)
            canvasObj = typeBadge.GetComponentInParent<Canvas>(true)?.gameObject;
        else if (progressBar != null)
            canvasObj = progressBar.GetComponentInParent<Canvas>(true)?.gameObject;

        if (typeBadge != null)
        {
            badgeBg = typeBadge.GetComponent<Image>();
            badgeText = typeBadge.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (progressBar != null)
        {
            foreach (Image img in progressBar.GetComponentsInChildren<Image>(true))
            {
                if (img.type == Image.Type.Filled)
                {
                    progressFill = img;
                    break;
                }
            }
            progressText = progressBar.GetComponentInChildren<TextMeshProUGUI>(true);
            progressBar.SetActive(false);
        }
    }

    private void Start()
    {
        ApplyArchetypeVisual();
        UpdateProgressVisual();
    }

    private void ApplyArchetypeVisual()
    {
        StudentArchetypeData data = studentAI != null ? studentAI.Archetype : null;
        if (typeBadge == null) return;

        if (data == null)
        {
            typeBadge.SetActive(false);
            return;
        }

        typeBadge.SetActive(true);
        if (badgeBg != null) badgeBg.color = data.badgeColor;
        if (badgeText != null) badgeText.text = data.shortLabel;
    }

    private void Update()
    {
        if (studentAI == null || canvasObj == null) return;

        bool shouldShowCanvas = studentAI.currentState != StudentState.Exiting;
        if (canvasObj.activeSelf != shouldShowCanvas)
            canvasObj.SetActive(shouldShowCanvas);

        if (shouldShowCanvas)
            UpdateProgressVisual();
    }

    private void LateUpdate()
    {
        if (canvasObj != null && canvasObj.activeSelf && mainCam != null)
            canvasObj.transform.rotation = mainCam.transform.rotation;
    }

    private void UpdateProgressVisual()
    {
        if (progressBar == null) return;

        bool isStudying = studentAI != null && studentAI.IsStudying();
        if (progressBar.activeSelf != isStudying)
            progressBar.SetActive(isStudying);

        if (!isStudying) return;

        float progress = studentAI.GetStudyProgressRatio();
        bool isSlowed = studentAI.IsSlowedByNoOutlet();

        if (progressFill != null)
        {
            progressFill.fillAmount = progress;
            progressFill.color = isSlowed
                ? slowedColor
                : Color.Lerp(startColor, doneColor, progress);
        }

        if (progressText != null)
        {
            string percent = $"{Mathf.RoundToInt(progress * 100f)}%";
            progressText.text = isSlowed ? percent + slowedTextSuffix : percent;
        }
    }
}