using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;

public class ZoneContextMenu : MonoBehaviour
{
    [Header("ตั้งค่า Layer ของโซน")]
    [SerializeField] private LayerMask zoneLayer;

    [Header("ส่วนประกอบของหน้าต่าง Pop-up")]
    [SerializeField] private GameObject popupPanel;           // ตัวกล่อง Panel ป๊อปอัป
    [SerializeField] private RectTransform popupRectTransform; // RectTransform ของกล่อง Panel (เอาไว้ย้ายตามเมาส์)
    [SerializeField] private TextMeshProUGUI zoneTitleText;    // ชื่อโซนและจำนวนคน
    [SerializeField] private Button togglePowerButton;         // ปุ่มเปิด-ปิดไฟ/แอร์
    [SerializeField] private TextMeshProUGUI powerButtonText;  // ข้อความบนปุ่ม
    [SerializeField] private Image powerButtonImage;         // สีพื้นหลังปุ่ม

    [Header("สีปุ่มเปิด-ปิดไฟ")]
    [SerializeField] private Color powerOnColor = new Color(0.25f, 0.75f, 0.4f);
    [SerializeField] private Color powerOffColor = new Color(0.45f, 0.45f, 0.45f);

    private Camera mainCam;
    private ZoneController selectedZone;

    private void Awake()
    {
        mainCam = Camera.main;

        if (togglePowerButton != null)
        {
            togglePowerButton.onClick.AddListener(OnTogglePowerClicked);
        }

        CloseMenu();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (mainCam == null || Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        // 1. คลิกขวา -> เช็กว่าคลิกโดนโซนไหน แล้วเปิดป๊อปอัปตรงจุดนั้น
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            TryOpenZoneMenu(mousePos);
        }

        // 2. คลิกซ้ายนอกหน้าต่าง UI -> ปิดป๊อปอัปอัตโนมัติ (ไม่ไปขัดจังหวะตอนลากนักศึกษา)
        if (popupPanel != null && popupPanel.activeSelf && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && !EventSystem.current.IsPointerOverGameObject())
            {
                CloseMenu();
            }
        }

        // 3. กดปุ่ม Esc -> ปิดป๊อปอัป
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseMenu();
        }
    }

    private void TryOpenZoneMenu(Vector2 screenPos)
    {
        Ray ray = mainCam.ScreenPointToRay(screenPos);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, zoneLayer))
        {
            ZoneController zone = hit.collider.GetComponentInParent<ZoneController>();
            if (zone != null)
            {
                OpenMenuForZone(zone, screenPos);
                return;
            }
        }

        // ถ้าคลิกขวาโดนพื้นที่ว่างนอกโซน ให้ปิดเมนูเดิม
        CloseMenu();
    }

    private void OpenMenuForZone(ZoneController zone, Vector2 screenPos)
    {
        // ปิดไฮไลต์ห้องเก่าก่อน (เผื่อคลิกขวาเปลี่ยนห้องทันที)
        if (selectedZone != null && selectedZone != zone)
        {
            selectedZone.SetHighlight(false);
        }

        selectedZone = zone;
        selectedZone.SetHighlight(true);

        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
        }

        // ขยับหน้าต่างป๊อปอัปไปโผล่ข้างๆ จุดที่เมาส์คลิกขวา (เยื้องขวาบนเล็กน้อยไม่ให้บังเมาส์)
        if (popupRectTransform != null)
        {
            popupRectTransform.position = screenPos + new Vector2(15f, -15f);
        }

        RefreshUI();
    }

    private void OnTogglePowerClicked()
    {
        if (selectedZone == null) return;

        selectedZone.ToggleZonePower();
        // คงไฮไลต์สีเหลืองไว้ระหว่างที่ยังเปิดเมนูอยู่
        selectedZone.SetHighlight(true);
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (selectedZone == null) return;

        bool isOn = selectedZone.IsPoweredOn;
        string zName = !string.IsNullOrEmpty(selectedZone.zoneName) ? selectedZone.zoneName : selectedZone.name;
        float kw = selectedZone.basePowerLoad;

        if (zoneTitleText != null)
        {
            zoneTitleText.text = $"{zName}\nPower: {kw} kW | Students: {selectedZone.GetOccupiedCount()}";
        }

        if (powerButtonText != null)
        {
            powerButtonText.text = isOn ? "Status: ON (Click to Turn Off)" : "Status: OFF (Click to Turn On)";
        }

        if (powerButtonImage != null)
        {
            powerButtonImage.color = isOn ? powerOnColor : powerOffColor;
        }
    }

    public void CloseMenu()
    {
        if (selectedZone != null)
        {
            selectedZone.SetHighlight(false);
            selectedZone = null;
        }

        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }
    }
}