using UnityEngine;
using UnityEngine.UI;
using TMPro; // ใช้สำหรับ TextMeshPro ใน Unity 6

public class ResourceGaugeUI : MonoBehaviour
{
    [Header("แฟ้มข้อมูลส่วนกลาง (ลาก Asset มาใส่)")]
    [SerializeField] private FloatVariable dataSource;

    [Header("องค์ประกอบ UI")]
    [SerializeField] private Slider gaugeSlider;
    [SerializeField] private TextMeshProUGUI valueText;
    [SerializeField] private string unitSuffix = ""; // เช่น " kW" หรือ " / 100"

    private void Update()
    {
        if (dataSource == null) return;

        // อัปเดตหลอด Slider (ตั้งค่า Min=0, Max=1 ใน Inspector)
        if (gaugeSlider != null && dataSource.MaxValue > 0f)
        {
            gaugeSlider.value = dataSource.Value / dataSource.MaxValue;
        }

        // อัปเดตตัวเลขบนหน้าจอ (ปัดเศษทศนิยมให้ดูง่าย)
        if (valueText != null)
        {
            valueText.text = $"{Mathf.RoundToInt(dataSource.Value)}{unitSuffix}";
        }
    }
}