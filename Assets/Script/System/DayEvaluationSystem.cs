using UnityEngine;
using UnityEngine.Events;

public class DayEvaluationSystem : MonoBehaviour
{
    [Header("แฟ้มข้อมูลส่วนกลาง (ลากไฟล์ .asset มาใส่)")]
    [SerializeField] private FloatVariable carbonData;
    [SerializeField] private FloatVariable greenPointsData;

    [Header("เกณฑ์ผ่านด่านประจำวัน")]
    [SerializeField] private float maxPassingCarbon = 40f;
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

        if (finalCarbon < maxPassingCarbon)
        {
            // ยิ่งคาร์บอนต่ำกว่า 40 มากเท่าไหร่ ยิ่งได้โบนัส Green Points เยอะขึ้น
            float ecoBonus = (maxPassingCarbon - finalCarbon) * 2f;
            float totalEarned = baseGreenPointsReward + ecoBonus;

            if (greenPointsData != null)
            {
                greenPointsData.Value += totalEarned;
            }

            string report = $"ผ่านภารกิจประจำวัน! คาร์บอนสะสม {finalCarbon:F1} (ต่ำกว่าเกณฑ์ 40)\nได้รับ +{totalEarned:F0} Green Points";
            Debug.Log(report);
            OnSummaryReady?.Invoke(report);
        }
        else
        {
            string report = $"ไม่ผ่านเกณฑ์สิ่งแวดล้อม! คาร์บอนสะสม {finalCarbon:F1} (เกินเกณฑ์ 40)\nไม่ได้รับโบนัส Green Points";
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