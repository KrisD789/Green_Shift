using UnityEngine;

public class DayEvaluationSystem : MonoBehaviour
{
    [Header("แฟ้มข้อมูลส่วนกลาง (ลากไฟล์ .asset มาใส่)")]
    [SerializeField] private FloatVariable carbonData;
    [SerializeField] private FloatVariable satisfactionData;
    [SerializeField] private FloatVariable greenPointsData;

    [Header("เกณฑ์ผ่านด่านประจำวัน (ตอน 20:00 น.)")]
    [SerializeField] private float maxPassingCarbon = 40f;
    [Tooltip("ความพึงพอใจขั้นต่ำตอนจบวัน (ตั้งเป็น 0 หากต้องการใช้เป็นตัวคูณแต้มอย่างเดียว)")]
    [SerializeField] private float minPassingSatisfaction = 50f;
    [SerializeField] private float baseGreenPointsReward = 100f;

    // สถิติประจำวันและสถิติสะสม (อ่านไปแสดงบน UI ได้เลย)
    public int ServedStudentsToday { get; private set; }
    public int ServedGroupsToday { get; private set; }
    public int TotalServedStudents { get; private set; }
    public int TotalServedGroups { get; private set; }
    public int DaysPassed { get; private set; }
    public float LastEarnedGreenPoints { get; private set; }
    public float CurrentGreenPoints => greenPointsData != null ? greenPointsData.Value : 0f;

    private void OnEnable()
    {
        GameEvents.OnStudentServed += HandleStudentServed;
    }

    private void OnDisable()
    {
        GameEvents.OnStudentServed -= HandleStudentServed;
    }

    private void HandleStudentServed(int headCount)
    {
        int count = Mathf.Max(1, headCount);
        ServedGroupsToday++;
        ServedStudentsToday += count;
        TotalServedGroups++;
        TotalServedStudents += count;
    }

    // เรียกทุกเช้าตอนเริ่มวันใหม่ (ไม่ล้างแต้มและสถิติสะสม)
    public void ResetDailyStats()
    {
        ServedStudentsToday = 0;
        ServedGroupsToday = 0;
        LastEarnedGreenPoints = 0f;
    }

    // เรียกเฉพาะตอนกด "เริ่มเกมใหม่ทั้งหมด"
    public void ResetAllProgress(float defaultGreenPoints = 0f)
    {
        ResetDailyStats();
        TotalServedStudents = 0;
        TotalServedGroups = 0;
        DaysPassed = 0;
        ResetGreenPoints(defaultGreenPoints);
    }

    public void ResetGreenPoints(float defaultValue = 0f)
    {
        if (greenPointsData != null)
        {
            greenPointsData.ResetValue(defaultValue);
        }
    }

    // ให้ DayCycleManager เรียกตอน 20:00 น. เพื่อคำนวณแต้มและสร้างข้อความสรุป
    public string EvaluateDay(int dayNumber, out bool isPassed)
    {
        float finalCarbon = carbonData != null ? carbonData.Value : 0f;
        float finalSatisfaction = satisfactionData != null ? satisfactionData.Value : 100f;

        bool isCarbonPassed = finalCarbon < maxPassingCarbon;
        bool isSatisfactionPassed = finalSatisfaction >= minPassingSatisfaction;
        isPassed = isCarbonPassed && isSatisfactionPassed;

        string statsLine = $"ดูแลนักศึกษาสำเร็จวันนี้: {ServedStudentsToday} คน ({ServedGroupsToday} กลุ่ม)";

        if (isPassed)
        {
            DaysPassed++;

            float ecoBonus = (maxPassingCarbon - finalCarbon) * 2f;
            float satisfactionMultiplier = Mathf.Clamp01(finalSatisfaction / 100f);
            float totalEarned = Mathf.Round((baseGreenPointsReward + ecoBonus) * satisfactionMultiplier);
            LastEarnedGreenPoints = totalEarned;

            if (greenPointsData != null)
            {
                greenPointsData.Value += totalEarned;
            }

            string report = $"Day {dayNumber}: ผ่านภารกิจประจำวัน!\n" +
                            $"{statsLine}\n" +
                            $"คาร์บอนสะสม: {finalCarbon:F1} (ต่ำกว่า {maxPassingCarbon:F0}) | ความพึงพอใจ: {finalSatisfaction:F0}%\n" +
                            $"ได้รับ +{totalEarned:F0} Green Points (ตัวคูณบริการ x{satisfactionMultiplier:F2})\n" +
                            $"แต้มสะสมรวม: {CurrentGreenPoints:F0}";
            Debug.Log(report);
            return report;
        }
        else
        {
            LastEarnedGreenPoints = 0f;

            string failReason = "";
            if (!isCarbonPassed) failReason += $"- คาร์บอนสะสม {finalCarbon:F1} (เกินเกณฑ์ {maxPassingCarbon:F0})\n";
            if (!isSatisfactionPassed) failReason += $"- ความพึงพอใจ {finalSatisfaction:F0}% (ต่ำกว่าเกณฑ์ {minPassingSatisfaction:F0}%)\n";

            string report = $"Day {dayNumber}: ไม่ผ่านเกณฑ์ประเมินประจำวัน!\n" +
                            $"{statsLine}\n" +
                            $"{failReason}ไม่ได้รับโบนัส Green Points";
            Debug.Log(report);
            return report;
        }
    }

    public bool TrySpendGreenPoints(float amount)
    {
        if (greenPointsData == null || amount < 0f) return false;
        if (greenPointsData.Value < amount) return false;

        greenPointsData.Value -= amount;
        return true;
    }
}