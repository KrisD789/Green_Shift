using System;

public static class GameEvents
{
    // ระบบพลังงานและคาร์บอน
    public static Action<float> OnPowerLoadChanged;      // แจ้งเตือนเมื่อมีการเปิด-ปิดไฟ/แอร์ในโซน
    public static Action<float> OnCarbonChanged;         // แจ้งเตือนเมื่อค่าคาร์บอนเปลี่ยน (+/-)
    public static Action OnCarbonGameOver;               // แจ้งเตือนเมื่อเกจคาร์บอนเต็ม 100 (แพ้)

    // ระบบความพึงพอใจและแต้มสีเขียว
    public static Action<float> OnSatisfactionChanged;   // แจ้งเตือนเมื่อความพึงพอใจเปลี่ยน (+/-)
    public static Action OnSatisfactionGameOver;         // แจ้งเตือนเมื่อความพึงพอใจต่ำกว่าเกณฑ์/เหลือ 0 (แพ้)
    public static Action<int> OnGreenPointsChanged;      // แจ้งเตือนเมื่อได้รับ/ใช้แต้มสีเขียว (+/-)

    // ระบบเวลาและสถานะเกม
    public static Action<float> OnTimeUpdated;           // อัปเดตเวลาในเกม (08:00 - 20:00 น.)
    public static Action OnBlackoutTriggered;            // แจ้งเตือนเมื่อใช้ไฟเกิน 100 kW จนไฟดับ
    public static Action OnDayEnded;                     // แจ้งเตือนเมื่อหมดเวลา 20:00 น. จบวัน

    // สถิติรายวัน
    public static Action<int> OnStudentServed;           // ส่งจำนวนที่นั่ง/คนเมื่อเรียนจบ (เดี่ยว = 1, กลุ่ม = seatsRequired)
}