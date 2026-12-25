using System;
using System.Collections.Generic;
using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    [Header("การอ้างอิงระบบ")]
    [SerializeField] private DayEvaluationSystem evaluationSystem;
    [SerializeField] private ZoneController[] zones;

    [Header("เพดานต่ำสุดหลังลดค่าไฟต่อห้อง")]
    [Min(0f)][SerializeField] private float minZonePowerLoad = 4f;

    [Header("รายการไฟล์ UpgradeData ทั้งหมดในร้าน")]
    [SerializeField] private List<UpgradeData> catalog = new List<UpgradeData>();

    public event Action OnUpgradesChanged;

    public IReadOnlyList<UpgradeData> Catalog => catalog;
    public int CurrentDay => currentDay;
    public int CurrentGreenPoints =>
    evaluationSystem != null ? Mathf.FloorToInt(evaluationSystem.CurrentGreenPoints) : 0;

    private readonly Dictionary<UpgradeData, int> levels = new Dictionary<UpgradeData, int>();
    private int currentDay = 1;

    private void Awake()
    {
        if (zones == null || zones.Length == 0)
            zones = FindObjectsByType<ZoneController>(FindObjectsSortMode.None);

        if (evaluationSystem == null)
            evaluationSystem = FindFirstObjectByType<DayEvaluationSystem>();

        InitializeLevels();
    }

    private void InitializeLevels()
    {
        levels.Clear();
        if (catalog == null) return;

        for (int i = 0; i < catalog.Count; i++)
        {
            UpgradeData data = catalog[i];
            if (data != null && !levels.ContainsKey(data))
                levels.Add(data, 0);
        }
    }

    public void SetCurrentDay(int day)
    {
        currentDay = Mathf.Max(1, day);
        OnUpgradesChanged?.Invoke();
    }

    public int GetLevel(UpgradeData data)
    {
        if (data == null) return 0;
        return levels.TryGetValue(data, out int lv) ? lv : 0;
    }

    public bool IsMaxLevel(UpgradeData data)
    {
        return data == null || GetLevel(data) >= data.maxLevel;
    }

    public bool IsUnlocked(UpgradeData data)
    {
        if (data == null) return false;
        if (currentDay < data.unlockFromDay) return false;

        if (data.prerequisite != null)
        {
            int requiredLv = Mathf.Clamp(data.prerequisiteMinLevel, 1, data.prerequisite.maxLevel);
            if (GetLevel(data.prerequisite) < requiredLv) return false;
        }

        return true;
    }

    public string GetLockReason(UpgradeData data)
    {
        if (data == null) return "ไม่พบข้อมูล";
        if (currentDay < data.unlockFromDay) return $"ปลดล็อกวันที่ {data.unlockFromDay}";

        if (data.prerequisite != null)
        {
            int requiredLv = Mathf.Clamp(data.prerequisiteMinLevel, 1, data.prerequisite.maxLevel);
            if (GetLevel(data.prerequisite) < requiredLv)
                return $"ต้องมี {data.prerequisite.title} Lv.{requiredLv}";
        }

        return string.Empty;
    }

    public int GetNextCost(UpgradeData data)
    {
        if (data == null || IsMaxLevel(data)) return 0;
        return data.GetCostForLevel(GetLevel(data));
    }

    public bool CanBuy(UpgradeData data)
    {
        if (evaluationSystem == null || data == null) return false;
        if (!IsUnlocked(data) || IsMaxLevel(data)) return false;
        return CurrentGreenPoints >= GetNextCost(data);
    }

    public bool TryBuy(UpgradeData data)
    {
        if (!CanBuy(data)) return false;

        int cost = GetNextCost(data);
        if (!evaluationSystem.TrySpendGreenPoints(cost)) return false;

        levels[data] = GetLevel(data) + 1;
        ApplyAllUpgradesToZones();
        OnUpgradesChanged?.Invoke();
        return true;
    }

    public void ApplyAllUpgradesToZones()
    {
        if (zones == null) return;

        for (int z = 0; z < zones.Length; z++)
        {
            ZoneController zone = zones[z];
            if (zone == null) continue;

            ZoneUpgradeModifiers mods = ZoneUpgradeModifiers.CreateDefault();

            if (catalog != null)
            {
                for (int i = 0; i < catalog.Count; i++)
                {
                    UpgradeData data = catalog[i];
                    int lv = GetLevel(data);
                    if (data == null || lv <= 0 || data.effects == null) continue;

                    for (int e = 0; e < data.effects.Length; e++)
                    {
                        UpgradeEffect effect = data.effects[e];
                        if (effect == null || !MatchesZone(effect, zone)) continue;
                        ApplyEffectToZoneMods(ref mods, effect, lv);
                    }
                }
            }

            zone.ApplyUpgradeModifiers(mods, minZonePowerLoad);
        }
    }

    private bool MatchesZone(UpgradeEffect effect, ZoneController zone)
    {
        switch (effect.scope)
        {
            case UpgradeTargetScope.AllZones:
                return true;
            case UpgradeTargetScope.ByZoneType:
                return zone.zoneType == effect.targetZoneType;
            case UpgradeTargetScope.ByZoneName:
                return string.Equals(zone.zoneName?.Trim(), effect.targetZoneName?.Trim(), StringComparison.OrdinalIgnoreCase);
            default:
                return false;
        }
    }

    private void ApplyEffectToZoneMods(ref ZoneUpgradeModifiers mods, UpgradeEffect effect, int level)
    {
        float addValue = effect.valuePerLevel * level;
        float mulValue = Mathf.Pow(Mathf.Max(0f, effect.valuePerLevel), level);

        switch (effect.stat)
        {
            case UpgradeStatType.ZoneBasePowerLoad:
                if (effect.operation == ModifierOp.Add) mods.powerAdd += addValue;
                else if (effect.operation == ModifierOp.Multiply) mods.powerMultiplier *= mulValue;
                break;

            case UpgradeStatType.ZoneNoisePenaltyAmount:
                if (effect.operation == ModifierOp.Add) mods.noiseAmountAdd += addValue;
                else if (effect.operation == ModifierOp.Multiply) mods.noiseAmountMultiplier *= mulValue;
                break;

            case UpgradeStatType.ZoneNoisePenaltyInterval:
                if (effect.operation == ModifierOp.Add) mods.noiseIntervalAdd += addValue;
                else if (effect.operation == ModifierOp.Multiply) mods.noiseIntervalMultiplier *= mulValue;
                break;

            case UpgradeStatType.ZoneLaptopSlowMultiplier:
                if (effect.operation == ModifierOp.Add) mods.laptopSpeedAdd += addValue;
                else if (effect.operation == ModifierOp.Multiply) mods.laptopSpeedMultiplier *= mulValue;
                break;

            case UpgradeStatType.ZoneUnlockPowerOutlets:
                if (effect.operation == ModifierOp.SetTrue) mods.unlockPowerOutlets = true;
                break;
        }
    }

    /// <summary>
    /// สำหรับระบบอื่นในอนาคต (เช่น MaxPowerCap / Patience / StudySpeed) เรียกเอาค่าหลังบวกอัปเกรดได้
    /// </summary>
    public float GetModifiedGlobalStat(UpgradeStatType stat, float defaultValue)
    {
        float add = 0f;
        float mul = 1f;

        if (catalog != null)
        {
            for (int i = 0; i < catalog.Count; i++)
            {
                UpgradeData data = catalog[i];
                int lv = GetLevel(data);
                if (data == null || lv <= 0 || data.effects == null) continue;

                for (int e = 0; e < data.effects.Length; e++)
                {
                    UpgradeEffect effect = data.effects[e];
                    if (effect == null || effect.scope != UpgradeTargetScope.Global || effect.stat != stat) continue;

                    if (effect.operation == ModifierOp.Add) add += effect.valuePerLevel * lv;
                    else if (effect.operation == ModifierOp.Multiply) mul *= Mathf.Pow(Mathf.Max(0f, effect.valuePerLevel), lv);
                }
            }
        }

        return (defaultValue + add) * mul;
    }

    public void ResetAllUpgrades()
    {
        InitializeLevels();

        if (zones != null)
        {
            for (int z = 0; z < zones.Length; z++)
            {
                if (zones[z] != null) zones[z].ResetUpgradesToDefault();
            }
        }

        OnUpgradesChanged?.Invoke();
    }
}