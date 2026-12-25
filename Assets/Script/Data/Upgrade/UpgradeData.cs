using UnityEngine;

public enum UpgradeStatType
{
    ZoneBasePowerLoad,         // basePowerLoad (กินไฟต่อห้อง)
    ZoneNoisePenaltyAmount,    // noisePenaltyAmount (ค่าปรับเสียงดัง G + N)
    ZoneNoisePenaltyInterval,  // noisePenaltyInterval (ระยะห่างการหักคะแนนเสียงดัง)
    ZoneLaptopSlowMultiplier,  // laptopSlowSpeedMultiplier (ตัวคูณความเร็วสาย L นอกห้องมีปลั๊ก)
    ZoneUnlockPowerOutlets,    // hasPowerOutlets (ปลดล็อกปลั๊กไฟ SetTrue)

    // เผื่อต่อยอดระบบอื่นในอนาคตผ่าน UpgradeManager.GetModifiedGlobalStat(...)
    GlobalMaxPowerCap,
    GlobalPatienceMultiplier,
    GlobalStudySpeedMultiplier
}

public enum ModifierOp
{
    Add,       // บวก/ลบจากค่าฐานตรงๆ (เช่น -2 = ลด 2 kW, +0.2 = เพิ่ม 0.2)
    Multiply,  // ตัวคูณทบต่อเลเวล (เช่น 0.9 = ลด 10% ต่อเลเวล, Lv.2 = 0.81)
    SetTrue    // เปิดสวิตช์ปลดล็อก (ใช้กับ ZoneUnlockPowerOutlets)
}

public enum UpgradeTargetScope
{
    Global,
    AllZones,
    ByZoneType,
    ByZoneName
}

[System.Serializable]
public class UpgradeEffect
{
    public UpgradeStatType stat;
    public ModifierOp operation = ModifierOp.Add;
    public UpgradeTargetScope scope = UpgradeTargetScope.AllZones;

    [Tooltip("ใช้เฉพาะเมื่อ Scope = ByZoneType")]
    public ZoneType targetZoneType;

    [Tooltip("ใช้เฉพาะเมื่อ Scope = ByZoneName (เทียบชื่อ zoneName ไม่สนตัวพิมพ์เล็ก-ใหญ่)")]
    public string targetZoneName;

    [Tooltip("Add: บวก/ลบต่อเลเวล | Multiply: ตัวคูณต่อเลเวล (ใส่ 0.9 คือลด 10%/เลเวล) | SetTrue: ไม่ใช้ค่านี้")]
    public float valuePerLevel = 1f;
}

[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Game/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    public string id;
    public string title;
    [TextArea(1, 2)] public string description;
    public Sprite icon;

    [Header("ราคาและเลเวล")]
    [Min(1)] public int maxLevel = 3;
    [Min(0)] public int baseCost = 50;
    [Min(0)] public int costStep = 30;
    [Tooltip("ถ้ากรอก จะใช้ราคานี้แทนสูตร baseCost + costStep * level")]
    public int[] customCosts;

    [Header("เงื่อนไขปลดล็อก")]
    [Min(1)] public int unlockFromDay = 1;
    public UpgradeData prerequisite;
    [Min(1)] public int prerequisiteMinLevel = 1;

    [Header("ผลลัพธ์ (ใส่ได้หลายอย่างใน 1 การ์ด)")]
    public UpgradeEffect[] effects;

    public int GetCostForLevel(int currentLevel)
    {
        if (customCosts != null && currentLevel >= 0 && currentLevel < customCosts.Length)
            return Mathf.Max(0, customCosts[currentLevel]);

        return Mathf.Max(0, baseCost + (costStep * currentLevel));
    }
}