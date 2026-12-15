using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class StudentDragger : MonoBehaviour
{
    [Header("ตั้งค่า Layer สำหรับการคลิกและวาง (สำคัญ)")]
    [Tooltip("เลือก Layer ของตัวละครนักศึกษา")]
    [SerializeField] private LayerMask studentLayer;
    [Tooltip("เลือก Layer ของพื้นที่โซน (ZoneController)")]
    [SerializeField] private LayerMask zoneLayer;

    [Header("ตั้งค่าการลอยตัวขณะลาก")]
    [SerializeField] private float dragHeightOffset = 0.6f; // ยกตัวละครลอยสูงจากพื้นขณะลาก
    [SerializeField] private float dragSmoothSpeed = 25f;   // ความลื่นไหลในการตามเมาส์

    private Camera mainCam;
    private StudentAI draggedStudent;
    private NavMeshAgent draggedAgent;
    private ZoneController hoveredZone;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Plane dragPlane;

    private void Awake()
    {
        mainCam = Camera.main;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (mainCam == null || Mouse.current == null) return;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();

        // 1. กดคลิกซ้าย -> เริ่มจับตัวนักศึกษา
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryPickUpStudent(mouseScreenPos);
        }
        // 2. กดค้างและลากเมาส์ -> ขยับตัวนักศึกษาตามเมาส์ + ไฮไลต์โซนด้านล่าง
        else if (Mouse.current.leftButton.isPressed && draggedStudent != null)
        {
            DragStudent(mouseScreenPos);
            UpdateZoneHover(mouseScreenPos);
        }
        // 3. ปล่อยคลิกซ้าย (หรือหลุดโฟกัสขณะลาก) -> วางนักศึกษาลงโซนเป้าหมาย
        else if ((Mouse.current.leftButton.wasReleasedThisFrame || !Mouse.current.leftButton.isPressed) && draggedStudent != null)
        {
            DropStudent(mouseScreenPos);
        }
    }

    private void TryPickUpStudent(Vector2 screenPos)
    {
        Ray ray = mainCam.ScreenPointToRay(screenPos);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, studentLayer))
        {
            StudentAI student = hit.collider.GetComponentInParent<StudentAI>();

            // ห้ามลากนักศึกษาที่ใช้งานเสร็จและกำลังเดินออกจากอาคารแล้ว
            if (student == null || student.currentState == StudentState.Exiting) return;

            draggedStudent = student;
            draggedAgent = student.GetComponent<NavMeshAgent>();

            // บันทึกตำแหน่งเดิมไว้ (กันหลุดออกนอก NavMesh หากผู้เล่นปล่อยเมาส์นอกโซน)
            originalPosition = draggedStudent.transform.position;
            originalRotation = draggedStudent.transform.rotation;

            // ปิด NavMeshAgent ชั่วคราวเพื่อให้ยกตัวละครลอยตามเมาส์ได้อิสระ
            if (draggedAgent != null)
            {
                draggedAgent.enabled = false;
            }

            // สร้างระนาบแนวนอนสำหรับคำนวณตำแหน่งลากเมาส์
            dragPlane = new Plane(Vector3.up, originalPosition);
        }
    }

    private void DragStudent(Vector2 screenPos)
    {
        Ray ray = mainCam.ScreenPointToRay(screenPos);

        if (dragPlane.Raycast(ray, out float enterDistance))
        {
            Vector3 hitPoint = ray.GetPoint(enterDistance);
            Vector3 targetPos = hitPoint + Vector3.up * dragHeightOffset;

            draggedStudent.transform.position = Vector3.Lerp(
                draggedStudent.transform.position,
                targetPos,
                Time.deltaTime * dragSmoothSpeed
            );
        }
    }

    private void UpdateZoneHover(Vector2 screenPos)
    {
        Ray ray = mainCam.ScreenPointToRay(screenPos);
        ZoneController targetZone = null;

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, zoneLayer))
        {
            targetZone = hit.collider.GetComponentInParent<ZoneController>();
        }

        // เปลี่ยนสีพื้นเฉพาะตอนย้ายเมาส์เข้า-ออกหรือข้ามโซน
        if (targetZone != hoveredZone)
        {
            if (hoveredZone != null)
            {
                hoveredZone.SetDragHoverState(false);
            }

            hoveredZone = targetZone;

            if (hoveredZone != null)
            {
                hoveredZone.SetDragHoverState(true);
            }
        }
    }

    private void DropStudent(Vector2 screenPos)
    {
        // คืนสีพื้นโซนที่กำลังชี้อยู่ให้กลับเป็นปกติ
        if (hoveredZone != null)
        {
            hoveredZone.SetDragHoverState(false);
            hoveredZone = null;
        }

        // คืนตัวละครกลับจุดยืนเดิมบน NavMesh ก่อนสั่งเดินไปที่นั่งใหม่ (ป้องกันบั๊กตกขอบ NavMesh)
        draggedStudent.transform.position = originalPosition;
        draggedStudent.transform.rotation = originalRotation;

        if (draggedAgent != null)
        {
            draggedAgent.enabled = true;
        }

        // ยิง Raycast เช็กว่าปล่อยเมาส์เหนือโซนไหน
        Ray ray = mainCam.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, zoneLayer))
        {
            ZoneController targetZone = hit.collider.GetComponentInParent<ZoneController>();
            if (targetZone != null)
            {
                bool assigned = draggedStudent.AssignToZone(targetZone);
                if (assigned)
                {
                    Debug.Log($"จัดสรรนักศึกษาเข้าสู่โซน: {targetZone.name}");
                }
            }
        }

        draggedStudent = null;
        draggedAgent = null;
    }
}