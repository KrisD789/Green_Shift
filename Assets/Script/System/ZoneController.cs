using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TableSlot
{
    public string tableName;
    public Transform tableTransform;
    public List<int> seatIndices = new List<int>();
}

[Serializable]
public struct ZoneUpgradeModifiers
{
    public float powerAdd;
    public float powerMultiplier;
    public float noiseAmountAdd;
    public float noiseAmountMultiplier;
    public float noiseIntervalAdd;
    public float noiseIntervalMultiplier;
    public float laptopSpeedAdd;
    public float laptopSpeedMultiplier;
    public bool unlockPowerOutlets;

    public static ZoneUpgradeModifiers CreateDefault()
    {
        return new ZoneUpgradeModifiers
        {
            powerAdd = 0f,
            powerMultiplier = 1f,
            noiseAmountAdd = 0f,
            noiseAmountMultiplier = 1f,
            noiseIntervalAdd = 0f,
            noiseIntervalMultiplier = 1f,
            laptopSpeedAdd = 0f,
            laptopSpeedMultiplier = 1f,
            unlockPowerOutlets = false
        };
    }
}

public class ZoneController : MonoBehaviour
{
    [Header("ข้อมูลพื้นฐานของโซน")]
    public string zoneName = "Reading Zone";
    public ZoneType zoneType = ZoneType.General;
    public float basePowerLoad = 16f;
    public bool IsPoweredOn = false;

    [Header("กติกาโซน (Room-Based MVP)")]
    [Tooltip("เก็บไว้เพื่อความเข้ากันได้กับค่าเดิมใน Inspector")]
    public float wrongZonePenaltyMultiplier = 1f;

    [Tooltip("คงไว้เพื่อความเข้ากันได้กับ Inspector/สคริปต์อื่น (ตอนนี้ระบบอนุญาตให้นั่งได้ทุกโซนเสมอ)")]
    public bool allowAnyStudentType = true;

    [Tooltip("ติ๊กเฉพาะ Tech Zone ที่มีปลั๊กไฟให้สายโน้ตบุ๊ก (L) ทำงานความเร็วปกติ")]
    public bool hasPowerOutlets = false;

    [Range(0.1f, 1f)]
    [Tooltip("ตัวคูณความเร็วอ่านของสาย L เมื่อนั่งนอก Tech Zone (ค่าตั้งต้นไว้เทส 0.5x)")]
    public float laptopSlowSpeedMultiplier = 0.5f;

    [Header("บทลงโทษเสียงดัง (G + N ในห้องเดียวกัน)")]
    public bool enableNoisePenaltyTick = true;
    public float noisePenaltyAmount = 2f;
    public float noisePenaltyInterval = 2f;

    [Header("จุดที่นั่งในโซน (Seat Points)")]
    [Tooltip("ใช้ array เดิมได้ทันที (จัดกลุ่มโต๊ะจาก parent ใน Hierarchy) หรือเว้นว่างเพื่อให้หาลูกชื่อขึ้นต้น Table เอง")]
    public Transform[] seatPoints;
    private StudentAI[] seatOccupants;
    private StudentType[] seatRoles;

    [Header("โต๊ะที่ตรวจจับได้ (ดูสถานะได้ใน Inspector)")]
    [SerializeField] private List<TableSlot> tables = new List<TableSlot>();
    [SerializeField] private bool hasNoiseConflict = false;

    [Header("วัตถุแสดงผลในฉาก (ไม่ใส่ก็ได้)")]
    [SerializeField] private GameObject[] zoneLightsOrEffects;

    [Header("การแสดงผลพื้นโซน")]
    [SerializeField] private Renderer floorHighlightRenderer;

    private float noisePenaltyTimer = 0f;
    private bool isDayActive = true;

    public bool HasNoiseConflict => hasNoiseConflict;
    public IReadOnlyList<TableSlot> Tables => tables;

    private bool hasCachedDefaults = false;
    private float defaultBasePowerLoad;
    private float defaultNoisePenaltyAmount;
    private float defaultNoisePenaltyInterval;
    private float defaultLaptopSlowSpeedMultiplier;
    private bool defaultHasPowerOutlets;

    private void Awake()
    {
        CacheDefaultsIfNeeded();
        BuildTables();
        UpdateVisuals();
        UpdateZoneVisual();
    }

    private void OnEnable()
    {
        GameEvents.OnDayEnded += HandleDayFrozen;
        GameEvents.OnBlackoutTriggered += HandleDayFrozen;
        GameEvents.OnCarbonGameOver += HandleDayFrozen;
        GameEvents.OnSatisfactionGameOver += HandleDayFrozen;
    }

    private void OnDisable()
    {
        GameEvents.OnDayEnded -= HandleDayFrozen;
        GameEvents.OnBlackoutTriggered -= HandleDayFrozen;
        GameEvents.OnCarbonGameOver -= HandleDayFrozen;
        GameEvents.OnSatisfactionGameOver -= HandleDayFrozen;
    }

    private void HandleDayFrozen()
    {
        isDayActive = false;
        noisePenaltyTimer = 0f;
    }

    private void Update()
    {
        if (!isDayActive || !enableNoisePenaltyTick || !hasNoiseConflict || !IsPoweredOn)
        {
            noisePenaltyTimer = 0f;
            return;
        }

        float interval = Mathf.Max(0.1f, noisePenaltyInterval);
        noisePenaltyTimer += Time.deltaTime;
        if (noisePenaltyTimer >= interval)
        {
            noisePenaltyTimer -= interval;
            GameEvents.OnSatisfactionChanged?.Invoke(-Mathf.Abs(noisePenaltyAmount));
        }
    }

    /// <summary>
    /// เรียกตอนเช้าวันใหม่: ล้างที่นั่ง ปิดไฟ และรีเซ็ตเสียงดังโดยไม่หักคะแนนไล่นักศึกษาออก
    /// </summary>
    public void ResetZoneForNewDay(bool notifyPowerLoad = true)
    {
        if (seatOccupants == null || seatRoles == null)
        {
            BuildTables();
        }
        else
        {
            Array.Clear(seatOccupants, 0, seatOccupants.Length);
            Array.Clear(seatRoles, 0, seatRoles.Length);
        }

        noisePenaltyTimer = 0f;
        hasNoiseConflict = false;
        isDayActive = true;

        if (IsPoweredOn)
        {
            IsPoweredOn = false;
            if (notifyPowerLoad)
            {
                GameEvents.OnPowerLoadChanged?.Invoke(-basePowerLoad);
            }
        }

        UpdateVisuals();
        UpdateZoneVisual();
    }

    [ContextMenu("Rebuild Tables")]
    public void BuildTables()
    {
        tables.Clear();

        if (seatPoints == null || seatPoints.Length == 0)
        {
            List<Transform> collectedSeats = new List<Transform>();
            foreach (Transform child in transform)
            {
                if (!child.gameObject.activeSelf) continue;
                if (!child.name.StartsWith("Table", StringComparison.OrdinalIgnoreCase)) continue;

                foreach (Transform seatChild in child)
                {
                    if (!seatChild.gameObject.activeSelf) continue;
                    collectedSeats.Add(seatChild);
                }
            }
            seatPoints = collectedSeats.ToArray();
        }

        int count = seatPoints != null ? seatPoints.Length : 0;
        seatOccupants = new StudentAI[count];
        seatRoles = new StudentType[count];

        if (count == 0)
        {
            Debug.LogWarning($"[{zoneName}] ไม่พบจุดที่นั่ง (seatPoints)", this);
            RecalculateNoiseConflict();
            return;
        }

        Dictionary<Transform, TableSlot> tableLookup = new Dictionary<Transform, TableSlot>();
        for (int i = 0; i < count; i++)
        {
            Transform seat = seatPoints[i];
            if (seat == null) continue;

            Transform parentKey = (seat.parent != null && seat.parent != transform)
                ? seat.parent
                : transform;

            if (!tableLookup.TryGetValue(parentKey, out TableSlot slot))
            {
                slot = new TableSlot
                {
                    tableName = parentKey == transform ? "Default Table" : parentKey.name,
                    tableTransform = parentKey
                };
                tableLookup.Add(parentKey, slot);
                tables.Add(slot);
            }

            slot.seatIndices.Add(i);
        }

        RecalculateNoiseConflict();
    }

    // --- ส่วนจัดการพลังงานไฟฟ้าของโซน (คิดตามสถานะห้องอย่างเดียว) ---

    public float GetCurrentPowerLoad()
    {
        return IsPoweredOn ? basePowerLoad : 0f;
    }

    // เก็บเมธอดว่างไว้เผื่อมีสคริปต์อื่นเรียกอยู่
    public void AddStudentPowerLoad(float extraKW) { }
    public void RemoveStudentPowerLoad(float extraKW) { }

    public float GetStudySpeedMultiplier(StudentType studentType)
    {
        if (studentType == StudentType.Laptop && !hasPowerOutlets)
            return laptopSlowSpeedMultiplier;

        return 1f;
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
        if (!isDayActive && state) return;

        IsPoweredOn = state;
        UpdateVisuals();
        UpdateZoneVisual();

        float deltaKW = IsPoweredOn ? basePowerLoad : -basePowerLoad;
        GameEvents.OnPowerLoadChanged?.Invoke(deltaKW);

        if (!IsPoweredOn)
        {
            EvictAllStudents();
        }
        else
        {
            RecalculateNoiseConflict();
        }
    }

    private void EvictAllStudents()
    {
        if (seatOccupants == null) return;

        HashSet<StudentAI> uniqueStudents = new HashSet<StudentAI>();
        for (int i = 0; i < seatOccupants.Length; i++)
        {
            if (seatOccupants[i] != null)
            {
                uniqueStudents.Add(seatOccupants[i]);
            }
            seatOccupants[i] = null;
            seatRoles[i] = default;
        }

        RecalculateNoiseConflict();

        foreach (StudentAI student in uniqueStudents)
        {
            GameEvents.OnSatisfactionChanged?.Invoke(-5f);
            student.LeaveZoneAndExit();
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

    // --- ส่วนจัดการเก้าอี้และที่นั่งระดับโต๊ะ ---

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
        return HasAvailableTableFor(1, -1);
    }

    public bool HasAvailableTableFor(int requiredSeats, int excludeTableIndex = -1)
    {
        if (!IsPoweredOn || requiredSeats <= 0) return false;

        for (int t = 0; t < tables.Count; t++)
        {
            if (t == excludeTableIndex) continue;
            if (CountFreeSeatsInTable(tables[t]) >= requiredSeats) return true;
        }
        return false;
    }

    private int CountFreeSeatsInTable(TableSlot table)
    {
        if (table == null || seatOccupants == null || seatPoints == null) return 0;
        int free = 0;
        for (int i = 0; i < table.seatIndices.Count; i++)
        {
            int idx = table.seatIndices[i];
            if (idx >= 0 && idx < seatOccupants.Length && seatPoints[idx] != null && seatOccupants[idx] == null)
            {
                free++;
            }
        }
        return free;
    }

    public bool WouldCauseNoiseConflict(StudentType incomingType)
    {
        if (!IsPoweredOn) return false;
        if (hasNoiseConflict) return true;

        GetRoleCounts(out bool hasGeneral, out bool hasGroup);
        if (incomingType == StudentType.General && hasGroup) return true;
        if (incomingType == StudentType.Group && hasGeneral) return true;
        return false;
    }

    public Transform TryReserveSeat(StudentAI student)
    {
        StudentType type = student != null ? student.GetStudentType() : StudentType.General;
        if (!TryReserveSeats(student, 1, out Transform[] reserved, -1, -1, type))
            return null;

        return reserved[0];
    }

    public bool TryReserveSeats(
        StudentAI student,
        int seatCount,
        out Transform[] reservedSeats,
        int preferredTableIndex = -1,
        int excludeTableIndex = -1,
        StudentType? studentType = null)
    {
        reservedSeats = null;
        if (student == null || seatCount <= 0) return false;

        List<StudentAI> expanded = new List<StudentAI>(seatCount);
        for (int i = 0; i < seatCount; i++) expanded.Add(student);

        return TryReserveGroupSeats(expanded, out reservedSeats, preferredTableIndex, excludeTableIndex, studentType);
    }

    public bool TryReserveGroupSeats(
        IList<StudentAI> groupMembers,
        out Transform[] reservedSeats,
        int preferredTableIndex = -1,
        int excludeTableIndex = -1,
        StudentType? studentType = null)
    {
        reservedSeats = null;

        if (!IsPoweredOn)
        {
            Debug.Log($"โซน {zoneName} ปิดอยู่! ต้องเปิดไฟ/แอร์ก่อนถึงจะส่งนักศึกษาเข้าได้");
            return false;
        }

        if (groupMembers == null || groupMembers.Count == 0 || seatOccupants == null)
            return false;

        StudentAI lead = groupMembers[0];

        int required = groupMembers.Count;
        TableSlot chosenTable = FindAvailableTable(required, preferredTableIndex, excludeTableIndex);
        if (chosenTable == null)
        {
            Debug.Log($"โซน {zoneName} ไม่มีโต๊ะว่างพอสำหรับ {required} คน");
            return false;
        }

        StudentType resolvedType = studentType ?? (lead != null ? lead.GetStudentType() : StudentType.General);

        reservedSeats = new Transform[required];
        int memberIdx = 0;
        for (int i = 0; i < chosenTable.seatIndices.Count && memberIdx < required; i++)
        {
            int seatIdx = chosenTable.seatIndices[i];
            if (seatPoints[seatIdx] == null || seatOccupants[seatIdx] != null) continue;

            seatOccupants[seatIdx] = groupMembers[memberIdx];
            seatRoles[seatIdx] = resolvedType;
            reservedSeats[memberIdx] = seatPoints[seatIdx];
            memberIdx++;
        }

        RecalculateNoiseConflict();
        return true;
    }

    private TableSlot FindAvailableTable(int required, int preferredTableIndex, int excludeTableIndex)
    {
        if (preferredTableIndex >= 0 && preferredTableIndex < tables.Count)
        {
            if (preferredTableIndex == excludeTableIndex) return null;
            return CountFreeSeatsInTable(tables[preferredTableIndex]) >= required
                ? tables[preferredTableIndex]
                : null;
        }

        for (int t = 0; t < tables.Count; t++)
        {
            if (t == excludeTableIndex) continue;
            if (CountFreeSeatsInTable(tables[t]) >= required) return tables[t];
        }
        return null;
    }

    public void ReleaseSeat(StudentAI student)
    {
        if (student == null || seatOccupants == null) return;

        bool changed = false;
        for (int i = 0; i < seatOccupants.Length; i++)
        {
            if (seatOccupants[i] == student)
            {
                seatOccupants[i] = null;
                seatRoles[i] = default;
                changed = true;
            }
        }

        if (changed) RecalculateNoiseConflict();
    }

    // --- ส่วนย้ายห้อง / ย้ายข้ามโต๊ะในห้องเดิม ---

    public static bool TryMoveStudent(
        ZoneController fromZone,
        StudentAI student,
        int seatCount,
        ZoneController toZone,
        out Transform[] newSeatPoints,
        int preferredTableIndex = -1,
        StudentType? incomingType = null)
    {
        newSeatPoints = null;
        if (student == null || seatCount <= 0) return false;

        List<StudentAI> expanded = new List<StudentAI>(seatCount);
        for (int i = 0; i < seatCount; i++) expanded.Add(student);

        return TryMoveGroup(fromZone, expanded, toZone, out newSeatPoints, preferredTableIndex, incomingType);
    }

    public static bool TryMoveGroup(
        ZoneController fromZone,
        IList<StudentAI> members,
        ZoneController toZone,
        out Transform[] newSeatPoints,
        int preferredTableIndex = -1,
        StudentType? incomingType = null)
    {
        newSeatPoints = null;
        if (toZone == null || members == null || members.Count == 0) return false;

        StudentAI lead = members[0];
        StudentType resolvedType;
        if (incomingType.HasValue)
        {
            resolvedType = incomingType.Value;
        }
        else if (fromZone != null && fromZone.TryGetStudentType(lead, out StudentType existingType))
        {
            resolvedType = existingType;
        }
        else
        {
            resolvedType = lead != null ? lead.GetStudentType() : StudentType.General;
        }

        List<int> oldSeatIndices = null;
        int excludeTableIndex = -1;

        if (fromZone != null)
        {
            oldSeatIndices = fromZone.FindSeatIndices(members);

            if (fromZone == toZone)
            {
                int oldTableIndex = fromZone.GetTableIndexOfStudent(lead);
                if (preferredTableIndex >= 0 && preferredTableIndex == oldTableIndex)
                    return false;

                excludeTableIndex = oldTableIndex;
            }
        }

        if (!toZone.TryReserveGroupSeats(members, out newSeatPoints, preferredTableIndex, excludeTableIndex, resolvedType))
            return false;

        if (fromZone != null && oldSeatIndices != null && oldSeatIndices.Count > 0)
            fromZone.ReleaseSeatIndices(oldSeatIndices, members);

        return true;
    }

    public int GetTableIndexOfStudent(StudentAI student)
    {
        if (student == null || seatOccupants == null) return -1;

        for (int t = 0; t < tables.Count; t++)
        {
            var indices = tables[t].seatIndices;
            for (int i = 0; i < indices.Count; i++)
            {
                int idx = indices[i];
                if (idx >= 0 && idx < seatOccupants.Length && seatOccupants[idx] == student)
                    return t;
            }
        }
        return -1;
    }

    public bool TryGetStudentType(StudentAI student, out StudentType studentType)
    {
        studentType = StudentType.General;
        if (student == null || seatOccupants == null) return false;

        for (int i = 0; i < seatOccupants.Length; i++)
        {
            if (seatOccupants[i] == student)
            {
                studentType = seatRoles[i];
                return true;
            }
        }
        return false;
    }

    public int FindClosestTableIndex(Vector3 worldPosition, float maxDistance = 2.5f)
    {
        int bestIndex = -1;
        float bestDistSqr = maxDistance * maxDistance;

        for (int t = 0; t < tables.Count; t++)
        {
            Transform tableTf = tables[t].tableTransform;
            if (tableTf == null) continue;

            float distSqr = (tableTf.position - worldPosition).sqrMagnitude;
            if (distSqr <= bestDistSqr)
            {
                bestDistSqr = distSqr;
                bestIndex = t;
            }
        }
        return bestIndex;
    }

    private List<int> FindSeatIndices(IList<StudentAI> members)
    {
        List<int> indices = new List<int>();
        if (seatOccupants == null || members == null) return indices;

        for (int i = 0; i < seatOccupants.Length; i++)
        {
            if (seatOccupants[i] != null && members.Contains(seatOccupants[i]))
                indices.Add(i);
        }
        return indices;
    }

    private void ReleaseSeatIndices(List<int> indices, IList<StudentAI> expectedMembers)
    {
        if (seatOccupants == null || indices == null) return;

        bool changed = false;
        for (int i = 0; i < indices.Count; i++)
        {
            int idx = indices[i];
            if (idx < 0 || idx >= seatOccupants.Length) continue;
            if (seatOccupants[idx] == null || !expectedMembers.Contains(seatOccupants[idx])) continue;

            seatOccupants[idx] = null;
            seatRoles[idx] = default;
            changed = true;
        }

        if (changed) RecalculateNoiseConflict();
    }

    private void GetRoleCounts(out bool hasGeneral, out bool hasGroup)
    {
        hasGeneral = false;
        hasGroup = false;
        if (seatOccupants == null || seatRoles == null) return;

        for (int i = 0; i < seatOccupants.Length; i++)
        {
            if (seatOccupants[i] == null) continue;
            if (seatRoles[i] == StudentType.General) hasGeneral = true;
            else if (seatRoles[i] == StudentType.Group) hasGroup = true;
        }
    }

    private void RecalculateNoiseConflict()
    {
        GetRoleCounts(out bool hasGeneral, out bool hasGroup);
        hasNoiseConflict = IsPoweredOn && hasGeneral && hasGroup;
    }

    private void UpdateZoneVisual()
    {
        if (floorHighlightRenderer == null) return;

        floorHighlightRenderer.material.color = IsPoweredOn
            ? new Color(0.4f, 0.9f, 0.5f)
            : new Color(0.5f, 0.5f, 0.5f);
    }

    public void SetHighlight(bool isHighlighted)
    {
        if (floorHighlightRenderer == null) return;

        if (isHighlighted)
        {
            floorHighlightRenderer.material.color = new Color(1f, 0.92f, 0.3f);
        }
        else
        {
            UpdateZoneVisual();
        }
    }

    public void SetDragHoverState(
        bool isHovering,
        StudentAI draggedStudent = null,
        int? requiredSeats = null,
        StudentType? incomingType = null,
        int excludeTableIndex = -1)
    {
        if (floorHighlightRenderer == null) return;

        if (!isHovering)
        {
            UpdateZoneVisual();
            return;
        }

        int seatsNeeded = requiredSeats ?? (draggedStudent != null ? draggedStudent.SeatsRequired : 1);
        int tableToExclude = excludeTableIndex;
        if (tableToExclude < 0 && draggedStudent != null && draggedStudent.CurrentZone == this)
        {
            tableToExclude = GetTableIndexOfStudent(draggedStudent);
        }

        if (!HasAvailableTableFor(seatsNeeded, tableToExclude))
        {
            floorHighlightRenderer.material.color = new Color(0.95f, 0.3f, 0.3f); // แดง = ปิดไฟ / เต็ม / ไม่มีโต๊ะเดียวว่างพอ
            return;
        }

        StudentType resolvedType = incomingType ?? (draggedStudent != null ? draggedStudent.GetStudentType() : StudentType.General);
        ZoneFitResult fit = draggedStudent != null ? draggedStudent.EvaluateZoneFit(zoneType) : ZoneFitResult.Perfect;

        bool isUnsuitableFit = draggedStudent != null && fit == ZoneFitResult.Rejected;
        bool showWarning = isUnsuitableFit
            || WouldCauseNoiseConflict(resolvedType)
            || (resolvedType == StudentType.Laptop && !hasPowerOutlets);

        floorHighlightRenderer.material.color = showWarning
            ? new Color(1f, 0.65f, 0.2f)   // ส้ม = นั่งได้ แต่ไม่ตรงสาย / เสียงดัง / ไม่มีปลั๊ก
            : new Color(0.2f, 1f, 0.75f);  // เขียวมิ้นต์ = ตรงสาย
    }

    private void CacheDefaultsIfNeeded()
    {
        if (hasCachedDefaults) return;
        defaultBasePowerLoad = basePowerLoad;
        defaultNoisePenaltyAmount = noisePenaltyAmount;
        defaultNoisePenaltyInterval = noisePenaltyInterval;
        defaultLaptopSlowSpeedMultiplier = laptopSlowSpeedMultiplier;
        defaultHasPowerOutlets = hasPowerOutlets;
        hasCachedDefaults = true;
    }

    public void ApplyUpgradeModifiers(ZoneUpgradeModifiers mods, float minPowerLoad = 4f)
    {
        CacheDefaultsIfNeeded();

        basePowerLoad = Mathf.Max(minPowerLoad, (defaultBasePowerLoad + mods.powerAdd) * mods.powerMultiplier);
        noisePenaltyAmount = Mathf.Max(0f, (defaultNoisePenaltyAmount + mods.noiseAmountAdd) * mods.noiseAmountMultiplier);
        noisePenaltyInterval = Mathf.Max(0.1f, (defaultNoisePenaltyInterval + mods.noiseIntervalAdd) * mods.noiseIntervalMultiplier);
        laptopSlowSpeedMultiplier = Mathf.Clamp((defaultLaptopSlowSpeedMultiplier + mods.laptopSpeedAdd) * mods.laptopSpeedMultiplier, 0.1f, 1f);
        hasPowerOutlets = defaultHasPowerOutlets || mods.unlockPowerOutlets;
    }

    public void ResetUpgradesToDefault()
    {
        CacheDefaultsIfNeeded();

        basePowerLoad = defaultBasePowerLoad;
        noisePenaltyAmount = defaultNoisePenaltyAmount;
        noisePenaltyInterval = defaultNoisePenaltyInterval;
        laptopSlowSpeedMultiplier = defaultLaptopSlowSpeedMultiplier;
        hasPowerOutlets = defaultHasPowerOutlets;
    }
}