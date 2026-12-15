using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(StudentAI))]
public class StudentPatienceUI : MonoBehaviour
{
    [Header("ส่วนประกอบ UI บนหัวตัวละคร")]
    [SerializeField] private GameObject patienceCanvasObj; // ตัว Canvas บนหัว
    [SerializeField] private Image fillBarImage;           // ตัวหลอดสี (Image Type: Filled)

    [Header("สีของหลอดตามเวลาที่เหลือ")]
    [SerializeField] private Color highPatienceColor = new Color(0.25f, 0.85f, 0.4f); // เขียว
    [SerializeField] private Color midPatienceColor = new Color(0.95f, 0.8f, 0.2f);  // เหลือง
    [SerializeField] private Color lowPatienceColor = new Color(0.9f, 0.25f, 0.25f); // แดง

    private StudentAI studentAI;
    private Camera mainCam;

    private void Awake()
    {
        studentAI = GetComponent<StudentAI>();
        mainCam = Camera.main;

        if (patienceCanvasObj != null)
        {
            patienceCanvasObj.SetActive(false);
        }
    }

    private void Update()
    {
        if (studentAI == null || patienceCanvasObj == null) return;

        bool shouldShow = studentAI.IsWaitingForAssignment();

        // เปิด-ปิดหลอดอัตโนมัติตามสถานะ WaitingForAssignment ของ StudentAI
        if (patienceCanvasObj.activeSelf != shouldShow)
        {
            patienceCanvasObj.SetActive(shouldShow);
        }

        if (shouldShow)
        {
            UpdateBarVisual(studentAI.GetRemainingWaitRatio());
        }
    }

    private void LateUpdate()
    {
        // หันหลอด UI เข้าหากล้องตลอดเวลา
        if (patienceCanvasObj != null && patienceCanvasObj.activeSelf && mainCam != null)
        {
            patienceCanvasObj.transform.rotation = mainCam.transform.rotation;
        }
    }

    private void UpdateBarVisual(float ratio)
    {
        if (fillBarImage == null) return;

        fillBarImage.fillAmount = ratio;

        if (ratio > 0.5f)
            fillBarImage.color = highPatienceColor;
        else if (ratio > 0.25f)
            fillBarImage.color = midPatienceColor;
        else
            fillBarImage.color = lowPatienceColor;
    }
}