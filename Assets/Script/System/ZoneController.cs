using UnityEngine;

public class ZoneController : MonoBehaviour
{
    [Header("ข้อมูลประจำโซน (ลากไฟล์ ZoneData มาใส่)")]
    [SerializeField] private ZoneData zoneData;

    [Header("การแสดงผลและจุดนั่งในฉาก")]
    [SerializeField] private Renderer floorHighlightRenderer;
    [Tooltip("ลากจุดวางเก้าอี้ในโซนมาใส่ (ถ้ายังไม่วางเก้าอี้ ระบบจะใช้จุดกึ่งกลางโซนแทนอัตโนมัติ)")]
    [SerializeField] private Transform[] seatPoints;

    private bool isZonePoweredOn = false;
    private int currentOccupants = 0;

    public ZoneData Data => zoneData;
    public bool IsPoweredOn => isZonePoweredOn;
    public bool HasAvailableSeat => zoneData != null && currentOccupants < zoneData.maxCapacity;

    private void Start()
    {
        UpdateZoneVisual();
    }

    // 1. เอาฟังก์ชันนี้ไปเสียบในช่อง OnClicked() ของ ClickTrigger
    public void ToggleZonePower()
    {
        if (zoneData == null)
        {
            Debug.LogWarning($"ยังไม่ได้ใส่ไฟล์ ZoneData ให้กับ {gameObject.name}");
            return;
        }

        isZonePoweredOn = !isZonePoweredOn;
        float deltaKW = isZonePoweredOn ? zoneData.baseLoadKW : -zoneData.baseLoadKW;

        GameEvents.OnPowerLoadChanged?.Invoke(deltaKW);
        UpdateZoneVisual();

        Debug.Log($"[{zoneData.zoneName}] {(isZonePoweredOn ? "เปิดไฟ/แอร์" : "ปิดไฟ/แอร์")} ({deltaKW:+#;-#;0} kW)");
    }

    // 2. เช็กว่านักศึกษานั่งโซนนี้ได้ไหม (ถูกกฎระเบียบ + ที่นั่งยังไม่เต็ม)
    public bool CanAcceptStudent(bool isGroup, bool hasOpenDrink)
    {
        if (zoneData == null) return false;
        if (currentOccupants >= zoneData.maxCapacity) return false;
        if (isGroup && !zoneData.allowGroupStudy) return false;
        if (hasOpenDrink && !zoneData.allowOpenDrinks) return false;

        return true;
    }

    // 3. อัปเดตจำนวนคนเข้า-ออกโซน (เตรียมไว้ให้ StudentAI และระบบลากย้ายเรียกใช้)
    public void AddOccupant()
    {
        if (zoneData == null) return;
        currentOccupants = Mathf.Clamp(currentOccupants + 1, 0, zoneData.maxCapacity);
    }

    public void RemoveOccupant()
    {
        if (zoneData == null) return;
        currentOccupants = Mathf.Clamp(currentOccupants - 1, 0, zoneData.maxCapacity);
    }

    // 4. สุ่มตำแหน่งที่นั่งในโซนให้ NPC เดินไปหา
    public Vector3 GetSeatPosition()
    {
        if (seatPoints != null && seatPoints.Length > 0)
        {
            Transform randomSeat = seatPoints[Random.Range(0, seatPoints.Length)];
            if (randomSeat != null) return randomSeat.position;
        }

        return transform.position;
    }

    private void UpdateZoneVisual()
    {
        if (floorHighlightRenderer != null)
        {
            floorHighlightRenderer.material.color = isZonePoweredOn
                ? new Color(0.4f, 0.9f, 0.5f)  // สีเขียวอ่อน = เปิดระบบไฟ/แอร์
                : new Color(0.5f, 0.5f, 0.5f); // สีเทา = ปิดระบบไฟ/แอร์
        }
    }
}