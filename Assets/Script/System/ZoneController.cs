using UnityEngine;

public class ZoneController : MonoBehaviour
{
    [Header("ข้อมูลพื้นฐานของโซน")]
    public string zoneName = "Reading Zone";
    public float basePowerLoad = 16f;        // ค่าไฟพื้นฐานของโซน (kW) ตามตารางที่ 2
    public bool isPowerOn = true;            // สถานะเปิด-ปิดไฟและแอร์ของโซน

    [Header("จุดที่นั่งในโซน (Seat Points)")]
    public Transform[] seatPoints;
    private StudentAI[] seatOccupants;

    [Header("วัตถุแสดงผลในฉาก (ไม่ใส่ก็ได้)")]
    [SerializeField] private GameObject[] zoneLightsOrEffects; // ไฟหรือเอฟเฟกต์แอร์ในโซน

    private void Awake()
    {
        if (seatPoints != null)
        {
            seatOccupants = new StudentAI[seatPoints.Length];
        }
        UpdateVisuals();
    }

    // --- ส่วนจัดการพลังงานไฟฟ้าของโซน ---

    // คืนค่าพลังงานที่ใช้จริง ณ ปัจจุบัน (ถ้าปิดไฟจะเป็น 0 kW)
    public float GetCurrentPowerLoad()
    {
        return isPowerOn ? basePowerLoad : 0f;
    }

    // เช็กว่ากำลังเปิดไฟ/แอร์ทิ้งไว้ในขณะที่ไม่มีนักศึกษานั่งเลยหรือไม่
    public bool IsWastingEnergy()
    {
        return isPowerOn && GetOccupiedCount() == 0;
    }

    // สลับเปิด-ปิดไฟและแอร์ของโซน (เรียกใช้เมื่อผู้เล่นคลิกสวิตช์)
    public void TogglePower()
    {
        SetPower(!isPowerOn);
    }

    public void SetPower(bool state)
    {
        isPowerOn = state;
        UpdateVisuals();
        GameEvents.OnPowerLoadChanged?.Invoke(GetCurrentPowerLoad());
    }

    private void UpdateVisuals()
    {
        if (zoneLightsOrEffects == null) return;
        foreach (GameObject obj in zoneLightsOrEffects)
        {
            if (obj != null) obj.SetActive(isPowerOn);
        }
    }

    // --- ส่วนจัดการเก้าอี้และที่นั่ง (Seat Reservation) ---

    // นับจำนวนนักศึกษาที่กำลังใช้งานอยู่ในโซนนี้
    public int GetOccupiedCount()
    {
        if (seatOccupants == null) return 0;
        int count = 0;
        for (int i = 0; i < seatOccupants.Length; i++)
        {
            if (seatOccupants[i] != null) count++;
        }
        return count;
    }

    // เช็กว่ายังมีเก้าอี้ว่างเหลือไหม
    public bool HasAvailableSeat()
    {
        return GetOccupiedCount() < (seatPoints != null ? seatPoints.Length : 0);
    }

    // จองเก้าอี้ว่าง 1 ตัวให้นักศึกษา (ถ้าเต็มคืนค่า null)
    public Transform TryReserveSeat(StudentAI student)
    {
        if (seatOccupants == null) return null;

        for (int i = 0; i < seatOccupants.Length; i++)
        {
            if (seatOccupants[i] == null)
            {
                seatOccupants[i] = student;
                return seatPoints[i];
            }
        }
        return null;
    }

    // คืนเก้าอี้ให้ว่างเมื่อนักศึกษาลุกออก หรือถูกย้ายไปโซนอื่น
    public void ReleaseSeat(StudentAI student)
    {
        if (seatOccupants == null) return;

        for (int i = 0; i < seatOccupants.Length; i++)
        {
            if (seatOccupants[i] == student)
            {
                seatOccupants[i] = null;
                break;
            }
        }
    }
}