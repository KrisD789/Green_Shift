using UnityEngine;
using UnityEngine.Events;

public class DayEvaluationSystem : MonoBehaviour
{
    [Header("แฟ้มข้อมูลส่วนกลาง (ลากไฟล์ .asset มาใส่)")]
    [SerializeField] private FloatVariable carbonData;
    [SerializeField] private FloatVariable satisfactionData; // [เพิ่มใหม่]
    [SerializeField] private FloatVariable greenPointsData;

    [Header("เกณฑ์ผ่านด่านประจำวัน (ตอน 20:00 น.)")]
    [SerializeField] private float maxPassingCarbon = 40f;
    [Tooltip("ความพึงพอใจขั้นต่ำตอนจบวัน (ตั้งเป็น 0 หากต้องการใช้เป็นตัวคูณแต้มอย่างเดียว)")]
    [SerializeField] private float minPassingSatisfaction = 50f;
    [SerializeField] private float baseGreenPointsReward = 100f;

    [Header("เชื่อม UI หน้าสรุปผล (ลากใส่ใน Inspector)")]
    public UnityEvent<string> OnSummaryReady;
    public UnityEvent<string> OnGameOverTriggered;

    private void OnEnable()
    {
        GameEvents.OnDayEnded += EvaluateEndOfDay;
        GameEvents.OnBlackoutTriggered += HandleBlackout;
        GameEvents.OnCarbonGameOver += HandleCarbonOverload;
    }

    private void OnDisable()
    {
        GameEvents.OnDayEnded -= EvaluateEndOfDay;
        GameEvents.OnBlackoutTriggered -= HandleBlackout;
        GameEvents.OnCarbonGameOver -= HandleCarbonOverload;
    }

    private void EvaluateEndOfDay()
    {
        float finalCarbon = carbonData != null ? carbonData.Value : 0f;
        float finalSatisfaction = satisfactionData != null ? satisfactionData.Value : 100f;

        bool isCarbonPassed = finalCarbon < maxPassingCarbon;
        bool isSatisfactionPassed = finalSatisfaction >= minPassingSatisfaction;

        if (isCarbonPassed && isSatisfactionPassed)
        {
            // คำนวณแต้มพื้นฐาน + โบนัสประหยัดคาร์บอน แล้วคูณด้วย % ความพึงพอใจ
            float ecoBonus = (maxPassingCarbon - finalCarbon) * 2f;
            float satisfactionMultiplier = Mathf.Clamp01(finalSatisfaction / 100f);
            float totalEarned = (baseGreenPointsReward + ecoBonus) * satisfactionMultiplier;

            if (greenPointsData != null)
            {
                greenPointsData.Value += totalEarned;
            }

            string report = $"ผ่านภารกิจประจำวัน!\n" +
                            $"คาร์บอนสะสม: {finalCarbon:F1} (ต่ำกว่า {maxPassingCarbon:F0}) | ความพึงพอใจ: {finalSatisfaction:F0}%\n" +
                            $"ได้รับ +{totalEarned:F0} Green Points (ตัวคูณบริการ x{satisfactionMultiplier:F2})";
            Debug.Log(report);
            OnSummaryReady?.Invoke(report);
        }
        else
        {
            string failReason = "";
            if (!isCarbonPassed) failReason += $"- คาร์บอนสะสม {finalCarbon:F1} (เกินเกณฑ์ {maxPassingCarbon:F0})\n";
            if (!isSatisfactionPassed) failReason += $"- ความพึงพอใจ {finalSatisfaction:F0}% (ต่ำกว่าเกณฑ์ {minPassingSatisfaction:F0}%)\n";

            string report = $"ไม่ผ่านเกณฑ์ประเมินประจำวัน!\n{failReason}ไม่ได้รับโบนัส Green Points";
            Debug.Log(report);
            OnSummaryReady?.Invoke(report);
        }
    }

    private void HandleBlackout()
    {
        string reason = "GAME OVER: ภาระไฟฟ้าเกิน 100 kW เกิน 3 วินาที ระบบไฟทั้งอาคารตัดการทำงาน!";
        Debug.LogWarning(reason);
        OnGameOverTriggered?.Invoke(reason);
    }

    private void HandleCarbonOverload()
    {
        string reason = "GAME OVER: ระดับคาร์บอนพุ่งเต็ม 100 หน่วย เกินขีดจำกัดมาตรฐานห้องสมุดสีเขียว!";
        Debug.LogWarning(reason);
        OnGameOverTriggered?.Invoke(reason);
    }
}