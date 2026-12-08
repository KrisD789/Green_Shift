using System;

public static class GameEvents
{
    // สถานีฝั่งเวลา
    public static Action<float> OnTimeUpdated; // ส่งเวลาปัจจุบัน (เช่น 8.0 ถึง 20.0)
    public static Action OnDayEnded;

    // สถานีฝั่งพลังงานและคาร์บอน
    public static Action<float> OnPowerLoadChanged; // ส่งค่า kW ที่เปลี่ยน (+ หรือ -)
    public static Action<float> OnCarbonChanged;    // ส่งค่าคาร์บอนที่เปลี่ยน (+ หรือ -)
    public static Action OnBlackoutTriggered;       // ไฟดับเกิน 100 kW เกิน 3 วิ
    public static Action OnCarbonGameOver;          // คาร์บอนทะลุ 100
}