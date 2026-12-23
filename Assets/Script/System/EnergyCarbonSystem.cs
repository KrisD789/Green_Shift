using UnityEngine;

public class EnergyCarbonSystem : MonoBehaviour
{
    [Header("แฟ้มข้อมูลส่วนกลาง (ลาก Asset มาใส่)")]
    [SerializeField] private FloatVariable powerLoadData;
    [SerializeField] private FloatVariable carbonData;

    [Header("ค่าตั้งต้นตาม Proposal")]
    [Tooltip("โหลดไฟพื้นฐานของอาคารตอนยังไม่เปิดโซน (คงค่าเดิมไว้ที่ 14 kW)")]
    [SerializeField] private float baseBuildingPowerLoad = 14f;
    [SerializeField] private float solarBuffer = 0f;
    [SerializeField] private float blackoutGracePeriod = 3f;

    [Header("เกณฑ์ปล่อยคาร์บอนจากการใช้ไฟ")]
    [SerializeField] private float carbonPowerThreshold = 50f;
    [SerializeField] private float carbonPerSecond = 1.5f;

    private float rawPowerLoad = 0f;
    private float overloadTimer = 0f;
    private bool isSystemActive = true;
    private bool hasInitialized = false;

    private void OnEnable()
    {
        GameEvents.OnPowerLoadChanged += AdjustPowerLoad;
        GameEvents.OnCarbonChanged += AdjustCarbon;
        GameEvents.OnDayEnded += StopSystem;
        GameEvents.OnBlackoutTriggered += StopSystem;
        GameEvents.OnCarbonGameOver += StopSystem;
        GameEvents.OnSatisfactionGameOver += StopSystem;
    }

    private void OnDisable()
    {
        GameEvents.OnPowerLoadChanged -= AdjustPowerLoad;
        GameEvents.OnCarbonChanged -= AdjustCarbon;
        GameEvents.OnDayEnded -= StopSystem;
        GameEvents.OnBlackoutTriggered -= StopSystem;
        GameEvents.OnCarbonGameOver -= StopSystem;
        GameEvents.OnSatisfactionGameOver -= StopSystem;
    }

    private void Start()
    {
        if (!hasInitialized)
        {
            ResetForNewDay();
        }
    }

    public void ResetForNewDay()
    {
        hasInitialized = true;
        isSystemActive = true;
        overloadTimer = 0f;
        rawPowerLoad = baseBuildingPowerLoad;

        if (powerLoadData != null)
        {
            powerLoadData.ResetValue(Mathf.Max(0f, rawPowerLoad - solarBuffer));
        }

        if (carbonData != null)
        {
            carbonData.ResetValue(0f);
        }
    }

    private void Update()
    {
        if (!isSystemActive || powerLoadData == null) return;

        // 1. ใช้ไฟสุทธิเกิน 50 kW ค่อยๆ เพิ่มคาร์บอน
        if (powerLoadData.Value > carbonPowerThreshold)
        {
            AdjustCarbon(carbonPerSecond * Time.deltaTime);
            if (!isSystemActive) return;
        }

        // 2. เช็กไฟเกิน MaxValue (100 kW) นาน 3 วินาที -> ไฟดับ
        if (powerLoadData.Value > powerLoadData.MaxValue)
        {
            overloadTimer += Time.deltaTime;
            if (overloadTimer >= blackoutGracePeriod)
            {
                isSystemActive = false;
                overloadTimer = 0f;
                GameEvents.OnBlackoutTriggered?.Invoke();
            }
        }
        else
        {
            overloadTimer = 0f;
        }
    }

    private void AdjustPowerLoad(float deltaKW)
    {
        if (!isSystemActive || powerLoadData == null) return;

        rawPowerLoad = Mathf.Max(0f, rawPowerLoad + deltaKW);
        powerLoadData.Value = Mathf.Max(0f, rawPowerLoad - solarBuffer);
    }

    private void AdjustCarbon(float deltaCarbon)
    {
        if (!isSystemActive || carbonData == null) return;

        carbonData.Value = Mathf.Clamp(carbonData.Value + deltaCarbon, 0f, carbonData.MaxValue);

        if (carbonData.Value >= carbonData.MaxValue)
        {
            isSystemActive = false;
            GameEvents.OnCarbonGameOver?.Invoke();
        }
    }

    private void StopSystem()
    {
        isSystemActive = false;
    }
}