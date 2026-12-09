using UnityEngine;

[CreateAssetMenu(fileName = "NewZoneData", menuName = "GreenShift/Data/Zone Data")]
public class ZoneData : ScriptableObject
{
    [Header("ข้อมูลพื้นฐานของโซน")]
    public string zoneName;
    public int maxCapacity = 8;
    public float baseLoadKW = 10f;

    [Header("กฎระเบียบการเข้าใช้งาน")]
    public bool allowGroupStudy = false;   // อนุญาตให้ติวกลุ่ม/ใช้เสียงได้ไหม
    public bool allowOpenDrinks = false;   // อนุญาตให้นำแก้วเครื่องดื่มไม่มีฝาปิดเข้าไหม
}