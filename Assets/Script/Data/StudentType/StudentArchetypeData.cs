using UnityEngine;

public enum StudentType
{
    General, // N: นักศึกษาทั่วไป (แพ้เสียงดังจาก G)
    Laptop,  // L: นักศึกษาสายโน้ตบุ๊ก (นอก Tech Zone อ่านช้าลง)
    Group    // G: นักศึกษาสายกลุ่ม (ต้องนั่งโต๊ะเดียวกัน, ก่อเสียงดังเมื่อปนกับ N)
}

public enum ZoneType
{
    General, // โซนอ่านหนังสือทั่วไป
    Quiet,   // โซนเงียบ
    Tech,    // โซนปลั๊กไฟ / คอมพิวเตอร์
    Group    // โซนทำงานกลุ่ม
}

public enum ZoneFitResult
{
    Perfect,          // เหมาะสม (สีเขียวมิ้นต์)
    ToleratedPenalty, // วางได้แต่ผิดสาย (สีส้ม)
    Rejected          // ผิดกติกาแข็ง วางไม่ได้ (สีแดง)
}

[CreateAssetMenu(fileName = "NewStudentArchetype", menuName = "Green Shift/Student Archetype")]
public class StudentArchetypeData : ScriptableObject
{
    [Header("ข้อมูลแสดงผลและประเภท")]
    public StudentType studentType = StudentType.General;
    public string archetypeName = "นักศึกษาทั่วไป";
    public string shortLabel = "N"; // ตัวอักษรย่อบนป้ายหัว เช่น N, L, G
    public Color badgeColor = new Color(0.25f, 0.85f, 0.45f);
    public Sprite badgeIcon; // ใส่หรือไม่ใส่ก็ได้

    [Min(1)]
    [Tooltip("จำนวนที่นั่งที่ต้องจองต่อ 1 Prefab (คนเดี่ยว = 1, กลุ่มแบบรวมเป็น 1 Prefab = 2-3)")]
    public int seatsRequired = 1;

    [Header("กติกาโซน")]
    public ZoneType preferredZone = ZoneType.General;
    [Tooltip("เปิดไว้สำหรับนักศึกษาทั่วไปที่นั่งได้ทุกโซนโดยไม่โดนโทษ")]
    public bool acceptsAnyZone = true;
    [Tooltip("เปิดไว้ถ้าบังคับต้องเข้าโซนที่ต้องการเท่านั้น (ใช้เมื่อ ZoneController ปิด allowAnyStudentType)")]
    public bool strictZoneOnly = false;

    [Header("นิสัยเวลาและพลังงาน")]
    public float maxWaitTime = 30f;
    public float studyDuration = 20f;
    [Tooltip("เก็บไว้เพื่อความเข้ากันได้ (กติกา MVP คิดค่าไฟตามสวิตช์ห้องอย่างเดียว = ไม่ใช้ค่านี้)")]
    public float extraPowerLoad = 0f;

    [Header("คะแนนความพึงพอใจ")]
    public float satisfactionOnComplete = 5f;
    public float waitTimeoutPenalty = -10f;
    [Tooltip("เก็บไว้เพื่อความเข้ากันได้ (กติกา MVP ใช้โทษเสียงดังเป็นจังหวะใน ZoneController แทน)")]
    public float wrongZoneSatisfactionPenalty = -8f;

    public ZoneFitResult EvaluateZoneFit(ZoneType targetZone)
    {
        if (acceptsAnyZone || targetZone == preferredZone)
        {
            return ZoneFitResult.Perfect;
        }

        return strictZoneOnly ? ZoneFitResult.Rejected : ZoneFitResult.ToleratedPenalty;
    }
}