using System;
using UnityEngine;
using UnityEngine.AI;

public enum StudentState
{
    WalkingToWaiting,
    WaitingForAssignment,
    WalkingToSeat,
    Studying,
    Exiting
}

[RequireComponent(typeof(NavMeshAgent))]
public class StudentAI : MonoBehaviour
{
    [Header("ประเภทนักศึกษา (ลากไฟล์ .asset มาใส่)")]
    [SerializeField] private StudentArchetypeData archetype;

    [Header("สถานะปัจจุบัน")]
    public StudentState currentState;

    [Header("ค่าสำรองกรณีไม่ได้ใส่ไฟล์ Archetype")]
    [SerializeField] private StudentType fallbackStudentType = StudentType.General;
    [Min(1)]
    [SerializeField] private int fallbackSeatsRequired = 1;
    [SerializeField] private float maxWaitTime = 30f;
    [SerializeField] private float studyDuration = 20f;

    private NavMeshAgent agent;
    private Transform exitPoint;
    private ZoneController currentZone;
    private Transform assignedSeat;
    private Transform[] assignedSeats;
    private ZoneFitResult currentZoneFit = ZoneFitResult.Perfect;

    private float stateTimer = 0f;
    private float studyTimer = 0f;
    private Action onReleaseWaitingSpot;
    private bool isFrozen = false;

    public StudentArchetypeData Archetype => archetype;
    public ZoneController CurrentZone => currentZone;
    public ZoneFitResult CurrentZoneFit => currentZoneFit;
    public bool IsInUnsuitableZone => currentZone != null && currentZoneFit == ZoneFitResult.Rejected;
    public int SeatsRequired => archetype != null ? Mathf.Max(1, archetype.seatsRequired) : Mathf.Max(1, fallbackSeatsRequired);

    private float MaxWaitTime => archetype != null ? archetype.maxWaitTime : maxWaitTime;
    private float StudyDuration => archetype != null ? archetype.studyDuration : studyDuration;
    private float SatisfactionOnComplete => archetype != null ? archetype.satisfactionOnComplete : 5f;
    private float WaitTimeoutPenalty => archetype != null ? archetype.waitTimeoutPenalty : -10f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void OnEnable()
    {
        GameEvents.OnDayEnded += FreezeForDayEnd;
        GameEvents.OnBlackoutTriggered += FreezeForDayEnd;
        GameEvents.OnCarbonGameOver += FreezeForDayEnd;
        GameEvents.OnSatisfactionGameOver += FreezeForDayEnd;
    }

    private void OnDisable()
    {
        GameEvents.OnDayEnded -= FreezeForDayEnd;
        GameEvents.OnBlackoutTriggered -= FreezeForDayEnd;
        GameEvents.OnCarbonGameOver -= FreezeForDayEnd;
        GameEvents.OnSatisfactionGameOver -= FreezeForDayEnd;
    }

    private void FreezeForDayEnd()
    {
        isFrozen = true;
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
    }

    public void Initialize(Transform waitingSpot, Transform exitLocation, Action releaseWaitingCallback)
    {
        exitPoint = exitLocation;
        onReleaseWaitingSpot = releaseWaitingCallback;
        studyTimer = 0f;
        currentZoneFit = ZoneFitResult.Perfect;
        isFrozen = false;

        ChangeState(StudentState.WalkingToWaiting);
        if (waitingSpot != null && agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(waitingSpot.position);
        }
    }

    private void Update()
    {
        if (isFrozen) return;

        switch (currentState)
        {
            case StudentState.WalkingToWaiting:
                if (!agent.pathPending && agent.remainingDistance <= 0.35f)
                {
                    ChangeState(StudentState.WaitingForAssignment);
                }
                break;

            case StudentState.WaitingForAssignment:
                stateTimer += Time.deltaTime;
                if (stateTimer >= MaxWaitTime)
                {
                    FreeWaitingSpot();
                    GameEvents.OnSatisfactionChanged?.Invoke(-Mathf.Abs(WaitTimeoutPenalty));
                    LeaveZoneAndExit();
                }
                break;

            case StudentState.WalkingToSeat:
                if (!agent.pathPending && agent.remainingDistance <= 0.35f)
                {
                    if (assignedSeats != null && assignedSeats.Length > 0)
                    {
                        Vector3 anchor = GetSeatAnchorPosition(assignedSeats);
                        transform.position = new Vector3(anchor.x, transform.position.y, anchor.z);
                        if (assignedSeat != null) transform.rotation = assignedSeat.rotation;
                    }
                    ChangeState(StudentState.Studying);
                    OnStartStudying();
                }
                break;

            case StudentState.Studying:
                float speedMult = currentZone != null
                    ? currentZone.GetStudySpeedMultiplier(GetStudentType())
                    : 1f;

                studyTimer += Time.deltaTime * speedMult;
                if (studyTimer >= StudyDuration)
                {
                    if (SatisfactionOnComplete != 0f)
                    {
                        GameEvents.OnSatisfactionChanged?.Invoke(SatisfactionOnComplete);
                    }
                    GameEvents.OnStudentServed?.Invoke(SeatsRequired);
                    LeaveZoneAndExit();
                }
                break;

            case StudentState.Exiting:
                if (!agent.pathPending && agent.remainingDistance <= 0.6f)
                {
                    Destroy(gameObject);
                }
                break;
        }
    }

    private void OnStartStudying()
    {
        if (currentZone == null) return;

        if (IsSlowedByNoOutlet())
        {
            Debug.Log($"{GetArchetypeName()} ไม่มีปลั๊กไฟในโซน {currentZone.zoneName} -> อ่านช้าลง");
        }

        if (currentZoneFit == ZoneFitResult.Rejected)
        {
            Debug.Log($"{GetArchetypeName()} นั่งโซน {currentZone.zoneName} ({currentZone.zoneType}) ได้ แต่ไม่ตรงสาย");
        }
    }

    public StudentType GetStudentType()
    {
        return archetype != null ? archetype.studentType : fallbackStudentType;
    }

    public ZoneFitResult EvaluateZoneFit(ZoneType targetZone)
    {
        return archetype != null ? archetype.EvaluateZoneFit(targetZone) : ZoneFitResult.Perfect;
    }

    public string GetArchetypeName()
    {
        return archetype != null ? archetype.archetypeName : "นักศึกษาทั่วไป";
    }

    /// <summary>
    /// รองรับทั้งการวางครั้งแรก และการลากย้ายข้ามห้อง/ข้ามโต๊ะในห้องเดิม (คงค่า studyTimer เดิมไว้)
    /// </summary>
    public bool AssignToZone(ZoneController targetZone, int preferredTableIndex = -1)
    {
        if (targetZone == null || currentState == StudentState.Exiting || isFrozen)
            return false;

        if (targetZone == currentZone && currentZone != null)
        {
            int currentTableIdx = currentZone.GetTableIndexOfStudent(this);
            if (preferredTableIndex >= 0 && preferredTableIndex == currentTableIdx)
                return false;
        }

        ZoneFitResult targetFit = EvaluateZoneFit(targetZone.zoneType);

        Transform[] newSeats;
        bool reserved;
        StudentType myType = GetStudentType();
        int neededSeats = SeatsRequired;

        if (currentZone != null)
        {
            reserved = ZoneController.TryMoveStudent(
                currentZone,
                this,
                neededSeats,
                targetZone,
                out newSeats,
                preferredTableIndex,
                myType
            );
        }
        else
        {
            reserved = targetZone.TryReserveSeats(
                this,
                neededSeats,
                out newSeats,
                preferredTableIndex,
                -1,
                myType
            );
        }

        if (!reserved || newSeats == null || newSeats.Length == 0)
        {
            Debug.Log($"โซน {targetZone.zoneName} ไม่มีโต๊ะว่างพอสำหรับ {neededSeats} คนหรือปิดอยู่!");
            return false;
        }

        FreeWaitingSpot();

        currentZone = targetZone;
        assignedSeats = newSeats;
        assignedSeat = newSeats[0];
        currentZoneFit = targetFit;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.SetDestination(GetSeatAnchorPosition(newSeats));
        }
        else
        {
            Debug.LogWarning($"StudentAI: '{name}' ไม่อยู่บน NavMesh ตอนสั่งเดินไปโต๊ะในโซน {targetZone.zoneName}");
        }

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
        assignedSeats = null;
        currentZoneFit = ZoneFitResult.Perfect;

        ChangeState(StudentState.Exiting);
        if (exitPoint != null && agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(exitPoint.position);
        }
    }

    private Vector3 GetSeatAnchorPosition(Transform[] seats)
    {
        if (seats == null || seats.Length == 0) return transform.position;
        if (seats.Length == 1 && seats[0] != null) return seats[0].position;

        Vector3 sum = Vector3.zero;
        int valid = 0;
        for (int i = 0; i < seats.Length; i++)
        {
            if (seats[i] == null) continue;
            sum += seats[i].position;
            valid++;
        }
        return valid > 0 ? sum / valid : transform.position;
    }

    private void FreeWaitingSpot()
    {
        if (onReleaseWaitingSpot != null)
        {
            onReleaseWaitingSpot.Invoke();
            onReleaseWaitingSpot = null;
        }
    }

    private void ChangeState(StudentState newState)
    {
        currentState = newState;
        stateTimer = 0f;
    }

    public bool IsWaitingForAssignment() => currentState == StudentState.WaitingForAssignment;

    public float GetRemainingWaitRatio()
    {
        float waitLimit = MaxWaitTime;
        if (waitLimit <= 0f) return 0f;
        return Mathf.Clamp01(1f - (stateTimer / waitLimit));
    }

    public bool IsStudying() => currentState == StudentState.Studying;

    public bool IsSlowedByNoOutlet()
    {
        return currentState == StudentState.Studying
            && currentZone != null
            && currentZone.GetStudySpeedMultiplier(GetStudentType()) < 1f;
    }

    public float GetStudyProgressRatio()
    {
        if (currentState != StudentState.Studying) return 0f;
        float duration = StudyDuration;
        if (duration <= 0f) return 1f;
        return Mathf.Clamp01(studyTimer / duration);
    }
}