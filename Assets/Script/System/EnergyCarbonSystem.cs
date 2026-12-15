using UnityEngine;

public class EnergyCarbonSystem : MonoBehaviour
{
    [Header("แฟ้มข้อมูลส่วนกลาง (ลาก Asset มาใส่)")]
    [SerializeField] private FloatVariable powerLoadData;
    [SerializeField] private FloatVariable carbonData;

    [Header("ค่าตั้งต้นตาม Proposal")]
    [SerializeField] private float solarBuffer = 0f;
    [SerializeField] private float blackoutGracePeriod = 3f;

    [Header("เกณฑ์ปล่อยคาร์บอนจากการใช้ไฟ")]
    [SerializeField] private float carbonPowerThreshold = 50f;
    [SerializeField] private float carbonPerSecond = 1.5f;

    private float rawPowerLoad = 0f;
    private float overloadTimer = 0f;
    private bool isSystemActive = true; // เพิ่มตัวคุมสถานะเพื่อไม่ให้ยิง Game Over ซ้ำ

    private void OnEnable()
    {
        GameEvents.OnPowerLoadChanged += AdjustPowerLoad;
        GameEvents.OnCarbonChanged += AdjustCarbon;
        GameEvents.OnDayEnded += StopSystem;
    }

    private void OnDisable()
    {
        GameEvents.OnPowerLoadChanged -= AdjustPowerLoad;
        GameEvents.OnCarbonChanged -= AdjustCarbon;
        GameEvents.OnDayEnded -= StopSystem;
    }

    private void Start()
    {
        isSystemActive = true;
        powerLoadData.ResetValue(14f);
        rawPowerLoad = 14f;
        carbonData.ResetValue(0f);
    }

    private void Update()
    {
        if (!isSystemActive) return;

        // 1. ใช้ไฟสุทธิเกิน 50 kW ค่อยๆ เพิ่มคาร์บอน
        if (powerLoadData.Value > carbonPowerThreshold)
        {
            AdjustCarbon(carbonPerSecond * Time.deltaTime);
            if (!isSystemActive) return; // ถ้าคาร์บอนเพิ่งเต็มให้หยุดทันที
        }

        // 2. เช็กไฟเกิน 100 kW นาน 3 วินาที -> ไฟดับ (ยิงครั้งเดียวแล้วหยุด)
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
        if (!isSystemActive) return;
        rawPowerLoad += deltaKW;
        powerLoadData.Value = Mathf.Max(0f, rawPowerLoad - solarBuffer);
    }

    private void AdjustCarbon(float deltaCarbon)
    {
        if (!isSystemActive) return;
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