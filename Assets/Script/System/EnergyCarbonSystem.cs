using UnityEngine;

public class EnergyCarbonSystem : MonoBehaviour
{
    [Header("แฟ้มข้อมูลส่วนกลาง (ลาก Asset มาใส่)")]
    [SerializeField] private FloatVariable powerLoadData;
    [SerializeField] private FloatVariable carbonData;

    [Header("ค่าตั้งต้นตาม Proposal")]
    [SerializeField] private float solarBuffer = 0f;
    [SerializeField] private float blackoutGracePeriod = 3f;

    [Header("เกณฑ์ปล่อยคาร์บอนจากการใช้ไฟ")] // [เพิ่มใหม่]
    [SerializeField] private float carbonPowerThreshold = 50f; // เกิน 50 kW เริ่มปล่อยคาร์บอน
    [SerializeField] private float carbonPerSecond = 1.5f;     // อัตราเพิ่มคาร์บอนต่อวินาที

    private float rawPowerLoad = 0f;
    private float overloadTimer = 0f;

    private void OnEnable()
    {
        GameEvents.OnPowerLoadChanged += AdjustPowerLoad;
        GameEvents.OnCarbonChanged += AdjustCarbon;
    }

    private void OnDisable()
    {
        GameEvents.OnPowerLoadChanged -= AdjustPowerLoad;
        GameEvents.OnCarbonChanged -= AdjustCarbon;
    }

    private void Start()
    {
        // เริ่มวันใหม่ รีเซ็ตค่า
        powerLoadData.ResetValue(14f); // 14 kW คือไฟพื้นฐานพื้นที่ส่วนกลางตามตารางที่ 2
        rawPowerLoad = 14f;
        carbonData.ResetValue(0f);
    }

    private void Update()
    {
        // [เพิ่มใหม่] 1. ถ้าใช้ไฟสุทธิเกิน 50 kW ให้ค่อยๆ เพิ่มคาร์บอนสะสมทุกวินาที
        if (powerLoadData.Value > carbonPowerThreshold)
        {
            AdjustCarbon(carbonPerSecond * Time.deltaTime);
        }

        // เช็กเงื่อนไขไฟเกิน 100 kW นับถอยหลัง 3 วินาทีก่อนไฟดับ (Blackout)
        if (powerLoadData.Value > powerLoadData.MaxValue)
        {
            overloadTimer += Time.deltaTime;
            if (overloadTimer >= blackoutGracePeriod)
            {
                GameEvents.OnBlackoutTriggered?.Invoke();
                overloadTimer = 0f;
            }
        }
        else
        {
            overloadTimer = 0f;
        }
    }

    private void AdjustPowerLoad(float deltaKW)
    {
        rawPowerLoad += deltaKW;
        // สมการตามเอกสาร: Net Power Load = โหลดรวม - Solar Buffer (ไม่ต่ำกว่า 0)
        powerLoadData.Value = Mathf.Max(0f, rawPowerLoad - solarBuffer);
    }

    private void AdjustCarbon(float deltaCarbon)
    {
        carbonData.Value = Mathf.Clamp(carbonData.Value + deltaCarbon, 0f, carbonData.MaxValue);

        if (carbonData.Value >= carbonData.MaxValue)
        {
            GameEvents.OnCarbonGameOver?.Invoke();
        }
    }
}