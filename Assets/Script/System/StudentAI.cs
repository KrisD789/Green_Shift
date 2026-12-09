using UnityEngine;
using UnityEngine.AI;

// เหลือแค่ 3 สถานะพื้นฐานเพื่อทดสอบระบบเดินและหาที่นั่งให้แม่นยำก่อน
public enum StudentState
{
    WalkingToSeat,  // กำลังเดินไปที่เก้าอี้
    Studying,       // กำลังนั่งใช้งานในโซน
    Exiting         // ลุกออกจากเก้าอี้และเดินกลับทางออก
}

[RequireComponent(typeof(NavMeshAgent))]
public class StudentAI : MonoBehaviour
{
    [Header("สถานะปัจจุบัน (ดูใน Inspector ตอนรันได้)")]
    public StudentState currentState;

    [Header("ตั้งค่าเวลาใช้งาน")]
    [SerializeField] private float studyDuration = 20f; // ระยะเวลานั่งอ่านหนังสือ (วินาที)

    private NavMeshAgent agent;
    private Transform exitPoint;
    private ZoneController currentZone;
    private Transform assignedSeat;
    private float stateTimer = 0f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    // เริ่มทำงานเมื่อ Spawner สร้างตัวละครเข้ามา
    public void Initialize(ZoneController[] zones, Transform exitLocation)
    {
        exitPoint = exitLocation;

        // ค้นหาโซนที่ยังมีเก้าอี้ว่าง
        ZoneController chosenZone = PickAvailableZone(zones);
        if (chosenZone != null)
        {
            AssignToZone(chosenZone);
        }
        else
        {
            // ถ้าเก้าอี้เต็มทุกโซน ให้เดินกลับออกทันที
            LeaveZoneAndExit();
        }
    }

    private void Update()
    {
        switch (currentState)
        {
            case StudentState.WalkingToSeat:
                // เมื่อเดินถึงจุดเก้าอี้ ให้ขยับตัวให้ตรงจุดและหันหน้าเข้าโต๊ะ
                if (!agent.pathPending && agent.remainingDistance <= 0.35f)
                {
                    if (assignedSeat != null)
                    {
                        transform.position = new Vector3(assignedSeat.position.x, transform.position.y, assignedSeat.position.z);
                        transform.rotation = assignedSeat.rotation;
                    }
                    ChangeState(StudentState.Studying);
                }
                break;

            case StudentState.Studying:
                // นับเวลาใช้งานจนครบ แล้วลุกออกจากโซน
                stateTimer += Time.deltaTime;
                if (stateTimer >= studyDuration)
                {
                    LeaveZoneAndExit();
                }
                break;

            case StudentState.Exiting:
                // เดินถึงทางออกแล้วลบตัวละครทิ้ง
                if (!agent.pathPending && agent.remainingDistance <= 0.6f)
                {
                    Destroy(gameObject);
                }
                break;
        }
    }

    // จองเก้าอี้ในโซนเป้าหมาย (ใช้ทั้งตอนเดินเข้าเอง และตอนผู้เล่นลากย้ายโซน)
    public bool AssignToZone(ZoneController targetZone)
    {
        if (targetZone == null) return false;

        // ขอจองเก้าอี้ว่างจาก ZoneController
        Transform newSeat = targetZone.TryReserveSeat(this);
        if (newSeat == null)
        {
            return false; // โซนนี้เต็มแล้ว
        }

        // คืนเก้าอี้ตัวเก่า (กรณีถูกย้ายมาจากโซนอื่น)
        if (currentZone != null)
        {
            currentZone.ReleaseSeat(this);
        }

        currentZone = targetZone;
        assignedSeat = newSeat;

        agent.SetDestination(assignedSeat.position);
        ChangeState(StudentState.WalkingToSeat);
        return true;
    }

    // คืนเก้าอี้และเดินไปประตูทางออก
    public void LeaveZoneAndExit()
    {
        if (currentZone != null)
        {
            currentZone.ReleaseSeat(this);
            currentZone = null;
        }
        assignedSeat = null;

        ChangeState(StudentState.Exiting);
        if (exitPoint != null)
        {
            agent.SetDestination(exitPoint.position);
        }
    }

    private void ChangeState(StudentState newState)
    {
        currentState = newState;
        stateTimer = 0f;
    }

    // สุ่มเลือกโซนที่ยังมีเก้าอี้ว่างเหลืออยู่
    private ZoneController PickAvailableZone(ZoneController[] zones)
    {
        if (zones == null || zones.Length == 0) return null;

        // ลองสุ่มหาโซนที่ว่างก่อน
        for (int i = 0; i < 15; i++)
        {
            ZoneController candidate = zones[Random.Range(0, zones.Length)];
            if (candidate != null && !candidate.gameObject.name.ToLower().Contains("seminar") && candidate.HasAvailableSeat())
            {
                return candidate;
            }
        }

        // ถ้าสุ่มไม่เจอ ให้ไล่หาโซนแรกที่ว่าง
        foreach (ZoneController z in zones)
        {
            if (z != null && !z.gameObject.name.ToLower().Contains("seminar") && z.HasAvailableSeat())
            {
                return z;
            }
        }
        return null;
    }
}