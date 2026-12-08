using UnityEngine;

public class PowerDevice : MonoBehaviour
{
    [Header("ตั้งค่าการกินไฟ (kW)")]
    [SerializeField] private float powerConsumptionKW = 10f;
    [SerializeField] private bool isTurnedOn = false;

    private Renderer meshRenderer;

    private void Awake()
    {
        meshRenderer = GetComponent<Renderer>();
        UpdateVisual();
    }

    // เอาฟังก์ชันนี้ไปเสียบในช่อง OnClicked ของ ClickTrigger
    public void TogglePower()
    {
        isTurnedOn = !isTurnedOn;

        if (isTurnedOn)
        {
            GameEvents.OnPowerLoadChanged?.Invoke(powerConsumptionKW);
        }
        else
        {
            GameEvents.OnPowerLoadChanged?.Invoke(-powerConsumptionKW);
        }

        UpdateVisual();
    }

    private void UpdateVisual()
    {
        // เปลี่ยนสีกล่องชั่วคราวเพื่อให้เห็นภาพตอนเทสต์ (เขียว = เปิด, เทา = ปิด)
        if (meshRenderer != null)
        {
            meshRenderer.material.color = isTurnedOn ? Color.green : Color.gray;
        }
    }
}