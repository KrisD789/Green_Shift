using System;
using UnityEngine;
using UnityEngine.AI;

// 5 สถานะหลักของวงจรการเล่นแบบรอจัดโซน
public enum StudentState
{
    WalkingToWaiting,     // กำลังเดินจากประตูไปที่จุดรอในโซนพัก
    WaitingForAssignment, // ยืนรอในโซนพัก รอผู้เล่นลากไปใส่โซนที่นั่ง
    WalkingToSeat,        // ผู้เล่นลากลงโซนแล้ว กำลังเดินไปที่เก้าอี้
    Studying,             // กำลังนั่งใช้งานในโซน
    Exiting               // ลุกออกจากเก้าอี้ (หรือรอนานเกินไป) และเดินกลับทางออก
}

[RequireComponent(typeof(NavMeshAgent))]
public class StudentAI : MonoBehaviour
{
    [Header("สถานะปัจจุบัน")]
    public StudentState currentState;

    [Header("ตั้งค่าเวลา (วินาที)")]
    [SerializeField] private float maxWaitTime = 30f;   // ยืนรอในโซนพักได้นานสุดกี่วินาทีก่อนหงุดหงิด
    [SerializeField] private float studyDuration = 20f; // ระยะเวลานั่งอ่านหนังสือเมื่อได้โซนแล้ว

    private NavMeshAgent agent;
    private Transform exitPoint;
    private ZoneController currentZone;
    private Transform assignedSeat;

    private float stateTimer = 0f;
    private Action onReleaseWaitingSpot; // แจ้งคืนจุดยืนรอให้ Spawner เมื่อออกจากโซนพัก

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    // เริ่มทำงานเมื่อ Spawner สร้างตัวละครเข้ามา (เดินไปจุดรอในโซนพักก่อน)
    public void Initialize(Transform waitingSpot, Transform exitLocation, Action releaseWaitingCallback)
    {
        exitPoint = exitLocation;
        onReleaseWaitingSpot = releaseWaitingCallback;

        ChangeState(StudentState.WalkingToWaiting);
        if (waitingSpot != null)
        {
            agent.SetDestination(waitingSpot.position);
        }
    }

    private void Update()
    {
        switch (currentState)
        {
            case StudentState.WalkingToWaiting:
                // เดินถึงจุดพักแล้ว ให้เปลี่ยนเป็นสถานะยืนรอผู้เล่นลาก
                if (!agent.pathPending && agent.remainingDistance <= 0.35f)
                {
                    ChangeState(StudentState.WaitingForAssignment);
                }
                break;

            case StudentState.WaitingForAssignment:
                // นับเวลารอ ถ้ารอนานเกิน maxWaitTime จะหงุดหงิดและเดินกลับ
                stateTimer += Time.deltaTime;
                if (stateTimer >= maxWaitTime)
                {
                    FreeWaitingSpot();
                    GameEvents.OnSatisfactionChanged?.Invoke(-10f);
                    LeaveZoneAndExit();
                }
                break;

            case StudentState.WalkingToSeat:
                // เดินถึงจุดเก้าอี้แล้ว ให้ขยับตัวตรงจุดและหันหน้าเข้าโต๊ะ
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
                // นั่งใช้งานจนครบเวลา แล้วลุกออกจากห้องสมุด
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

    // ฟังก์ชันนี้จะถูกเรียกเมื่อผู้เล่น "ลากนักศึกษาไปวางในโซน"
    public bool AssignToZone(ZoneController targetZone)
    {
        if (targetZone == null || currentState == StudentState.Exiting) return false;

        // ขอจองเก้าอี้ว่างในโซนเป้าหมาย
        Transform newSeat = targetZone.TryReserveSeat(this);
        if (newSeat == null)
        {
            Debug.Log($"โซน {targetZone.name} ที่นั่งเต็มแล้ว!");
            return false;
        }

        // คืนจุดยืนรอในโซนพัก (ถ้าย้ายมาจากโซนพัก)
        FreeWaitingSpot();

        // คืนเก้าอี้ตัวเก่า (กรณีผู้เล่นลากย้ายจากโซนหนึ่งไปอีกโซนเพื่อยุบรวมคน)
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

    public void LeaveZoneAndExit()
    {
        FreeWaitingSpot();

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

    private void FreeWaitingSpot()
    {
        if (onReleaseWaitingSpot != null)
        {
            onReleaseWaitingSpot.Invoke();
            onReleaseWaitingSpot = null; // เรียกคืนสิทธิ์แค่ครั้งเดียว
        }
    }

    private void ChangeState(StudentState newState)
    {
        currentState = newState;
        stateTimer = 0f;
    }

    // ให้ UI ดึงไปแสดงผลหลอดความอดทน (ไม่ยุ่งกับลอจิกนับเวลา)
    public bool IsWaitingForAssignment() => currentState == StudentState.WaitingForAssignment;

    public float GetRemainingWaitRatio()
    {
        if (maxWaitTime <= 0f) return 0f;
        return Mathf.Clamp01(1f - (stateTimer / maxWaitTime));
    }
}