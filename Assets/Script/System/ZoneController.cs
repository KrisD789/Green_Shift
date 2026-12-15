using UnityEngine;

public class ZoneController : MonoBehaviour
{
    [Header("ข้อมูลพื้นฐานของโซน")]
    public string zoneName = "Reading Zone";
    public float basePowerLoad = 16f;        // ค่าไฟพื้นฐานของโซน (kW)
    public bool IsPoweredOn = false;         // สถานะเปิด-ปิดไฟและแอร์ของโซน (ตั้งเริ่มต้นเป็นปิดไว้ก่อน)

    [Header("จุดที่นั่งในโซน (Seat Points)")]
    public Transform[] seatPoints;
    private StudentAI[] seatOccupants;

    [Header("วัตถุแสดงผลในฉาก (ไม่ใส่ก็ได้)")]
    [SerializeField] private GameObject[] zoneLightsOrEffects; // ไฟหรือเอฟเฟกต์แอร์ในโซน

    [Header("การแสดงผลพื้นโซน")]
    [SerializeField] private Renderer floorHighlightRenderer;

    private void Awake()
    {
        if (seatPoints != null)
        {
            seatOccupants = new StudentAI[seatPoints.Length];
        }
        UpdateVisuals();
        UpdateZoneVisual();
    }

    // --- ส่วนจัดการพลังงานไฟฟ้าของโซน ---

    public float GetCurrentPowerLoad()
    {
        return IsPoweredOn ? basePowerLoad : 0f;
    }

    public bool IsWastingEnergy()
    {
        return IsPoweredOn && GetOccupiedCount() == 0;
    }

    public void ToggleZonePower()
    {
        SetPower(!IsPoweredOn);
    }

    public void SetPower(bool state)
    {
        if (IsPoweredOn == state) return;

        IsPoweredOn = state;
        UpdateVisuals();
        UpdateZoneVisual();

        float deltaKW = IsPoweredOn ? basePowerLoad : -basePowerLoad;
        GameEvents.OnPowerLoadChanged?.Invoke(deltaKW);

        // ถ้ากดปิดไฟ/แอร์ทั้งที่ยังมีนักศึกษานั่งอยู่ ให้ลุกหนีกลับและหักความพึงพอใจ
        if (!IsPoweredOn)
        {
            EvictAllStudents();
        }
    }

    private void EvictAllStudents()
    {
        if (seatOccupants == null) return;

        for (int i = 0; i < seatOccupants.Length; i++)
        {
            StudentAI student = seatOccupants[i];
            if (student != null)
            {
                GameEvents.OnSatisfactionChanged?.Invoke(-5f);
                student.LeaveZoneAndExit();
            }
        }
    }
    private void UpdateVisuals()
    {
        if (zoneLightsOrEffects == null) return;
        foreach (GameObject obj in zoneLightsOrEffects)
        {
            if (obj != null) obj.SetActive(IsPoweredOn);
        }
    }

    // --- ส่วนจัดการเก้าอี้และที่นั่ง (Seat Reservation) ---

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

    public bool HasAvailableSeat()
    {
        if (!IsPoweredOn) return false;
        return GetOccupiedCount() < (seatPoints != null ? seatPoints.Length : 0);
    }

    public Transform TryReserveSeat(StudentAI student)
    {
        if (!IsPoweredOn)
        {
            Debug.Log($"โซน {zoneName} ปิดอยู่! ต้องคลิกขวาเปิดไฟ/แอร์ก่อนถึงจะส่งนักศึกษาเข้าได้");
            return null;
        }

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

    private void UpdateZoneVisual()
    {
        if (floorHighlightRenderer == null) return;

        floorHighlightRenderer.material.color = IsPoweredOn
            ? new Color(0.4f, 0.9f, 0.5f)  // สีเขียวอ่อน = เปิดระบบไฟ/แอร์
            : new Color(0.5f, 0.5f, 0.5f); // สีเทา = ปิดระบบไฟ/แอร์
    }

    public void SetHighlight(bool isHighlighted)
    {
        if (floorHighlightRenderer == null) return;

        if (isHighlighted)
        {
            floorHighlightRenderer.material.color = new Color(1f, 0.92f, 0.3f); // สีเหลืองสว่าง
        }
        else
        {
            UpdateZoneVisual();
        }
    }

    // แสดงสีแจ้งเตือนตอนผู้เล่นคลิกลากนักศึกษามาชี้เหนือโซน
    public void SetDragHoverState(bool isHovering)
    {
        if (floorHighlightRenderer == null) return;

        if (isHovering)
        {
            // ถ้าโซนเปิดไฟอยู่และมีเก้าอี้ว่าง -> สีเขียวมิ้นต์สว่าง (พร้อมวาง)
            // ถ้าโซนปิดไฟอยู่หรือเก้าอี้เต็ม -> สีแดง (วางไม่ได้)
            floorHighlightRenderer.material.color = HasAvailableSeat()
                ? new Color(0.2f, 1f, 0.75f)
                : new Color(0.95f, 0.3f, 0.3f);
        }
        else
        {
            UpdateZoneVisual();
        }
    }
}