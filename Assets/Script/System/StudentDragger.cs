using System.Collections;
using TMPro;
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
    [SerializeField] private float dragHeightOffset = 0.6f;
    [SerializeField] private float dragSmoothSpeed = 25f;

    [Header("ตั้งค่าการจัดโต๊ะและฟีดแบ็กตอนวางไม่ลง")]
    [Tooltip("ระยะค้นหาโต๊ะที่ใกล้จุดปล่อยเมาส์ที่สุด")]
    [SerializeField] private float tableSnapDistance = 2.5f;
    [SerializeField] private float rejectFlashDuration = 0.35f;
    [Tooltip("ไม่ใส่ก็ได้ — ถ้าลาก TextMeshProUGUI มาใส่ จะโชว์ข้อความเตือนสั้นๆ ตอนดีดกลับ")]
    [SerializeField] private TextMeshProUGUI feedbackText;
    [SerializeField] private float feedbackDuration = 1.6f;

    private Camera mainCam;
    private StudentAI draggedStudent;
    private NavMeshAgent draggedAgent;
    private ZoneController hoveredZone;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool hadActiveDestination;
    private Vector3 savedDestination;
    private Plane dragPlane;

    private ZoneController flashingZone;
    private Coroutine flashCoroutine;
    private Coroutine feedbackCoroutine;

    private void Awake()
    {
        mainCam = Camera.main;

        if (feedbackText != null)
        {
            feedbackText.text = "";
            feedbackText.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        ClearHoverZone();

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        if (flashingZone != null)
        {
            flashingZone.SetDragHoverState(false);
            flashingZone = null;
        }
        if (feedbackCoroutine != null)
        {
            StopCoroutine(feedbackCoroutine);
            feedbackCoroutine = null;
        }

        if (draggedStudent != null)
        {
            draggedStudent.transform.position = originalPosition;
            draggedStudent.transform.rotation = originalRotation;
            if (draggedAgent != null) draggedAgent.enabled = true;
            draggedStudent.enabled = true;

            if (hadActiveDestination && draggedAgent != null && draggedAgent.enabled && draggedAgent.isOnNavMesh)
            {
                draggedAgent.SetDestination(savedDestination);
            }

            draggedStudent = null;
            draggedAgent = null;
            hadActiveDestination = false;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (mainCam == null || Mouse.current == null) return;

        // กรณีถูกสั่งออกระหว่างถืออยู่ (เช่น กดปิดไฟห้องขณะกำลังลาก)
        if (draggedStudent != null && draggedStudent.currentState == StudentState.Exiting)
        {
            AbortDragAfterExit();
            return;
        }

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryPickUpStudent(mouseScreenPos);
        }
        else if (Mouse.current.leftButton.isPressed && draggedStudent != null)
        {
            DragStudent(mouseScreenPos);
            UpdateZoneHover(mouseScreenPos);
        }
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
            if (student == null || student.currentState == StudentState.Exiting) return;

            draggedStudent = student;
            draggedAgent = student.GetComponent<NavMeshAgent>();

            originalPosition = draggedStudent.transform.position;
            originalRotation = draggedStudent.transform.rotation;

            hadActiveDestination = false;
            if (draggedAgent != null && draggedAgent.enabled)
            {
                if (draggedAgent.hasPath || draggedAgent.pathPending)
                {
                    hadActiveDestination = true;
                    savedDestination = draggedAgent.destination;
                }
                draggedAgent.enabled = false;
            }

            // พักเวลาของตัวละครชั่วคราวขณะถือค้างไว้ กันเรียนจบ/หมดเวลารอกลางอากาศ
            draggedStudent.enabled = false;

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

        if (targetZone != hoveredZone)
        {
            ClearHoverZone();
            hoveredZone = targetZone;

            if (hoveredZone != null)
            {
                if (hoveredZone == flashingZone && flashCoroutine != null)
                {
                    StopCoroutine(flashCoroutine);
                    flashCoroutine = null;
                    flashingZone = null;
                }

                // ส่งตัวนักศึกษาไปด้วย เพื่อให้เช็กขนาดโต๊ะ โทษเสียงดัง และสถานะปลั๊กไฟ
                hoveredZone.SetDragHoverState(true, draggedStudent);
            }
        }
    }

    private void DropStudent(Vector2 screenPos)
    {
        ClearHoverZone();

        StudentAI student = draggedStudent;
        NavMeshAgent agent = draggedAgent;
        bool restoreDestination = hadActiveDestination;
        Vector3 prevDestination = savedDestination;

        // คืนตำแหน่งเดิมบน NavMesh ก่อนเปิด Agent และสคริปต์กลับ
        student.transform.position = originalPosition;
        student.transform.rotation = originalRotation;

        if (agent != null) agent.enabled = true;
        student.enabled = true;

        draggedStudent = null;
        draggedAgent = null;
        hadActiveDestination = false;

        bool assigned = false;
        bool droppedOnSameTable = false;

        Ray ray = mainCam.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, zoneLayer))
        {
            ZoneController targetZone = hit.collider.GetComponentInParent<ZoneController>();
            if (targetZone != null)
            {
                int preferredTableIndex = targetZone.FindClosestTableIndex(hit.point, tableSnapDistance);
                int currentTableIndex = (targetZone == student.CurrentZone)
                    ? targetZone.GetTableIndexOfStudent(student)
                    : -1;

                droppedOnSameTable = (targetZone == student.CurrentZone)
                    && (preferredTableIndex >= 0)
                    && (preferredTableIndex == currentTableIndex);

                if (!droppedOnSameTable)
                {
                    // ลองโต๊ะที่ใกล้จุดปล่อยเมาส์ก่อน (รองรับการย้ายคนเดี่ยวไปรวมโต๊ะเจาะจง)
                    assigned = student.AssignToZone(targetZone, preferredTableIndex);

                    // ถ้าโต๊ะใกล้สุดไม่ว่างพอ แต่ในโซนยังมีโต๊ะอื่นว่างอยู่ ให้เลือกโต๊ะอื่นที่ว่างแทน (ตรงกับสีพื้นตอน Hover)
                    if (!assigned && preferredTableIndex >= 0)
                    {
                        assigned = student.AssignToZone(targetZone, -1);
                    }

                    if (assigned)
                    {
                        Debug.Log($"จัดสรรนักศึกษาเข้าสู่โซน: {targetZone.zoneName}");
                    }
                    else
                    {
                        ShowRejectFeedback(targetZone, student);
                    }
                }
            }
        }

        // ถ้าไม่ได้ย้ายไปโต๊ะใหม่ ให้เดินกลับเป้าหมายเดิม (กรณีหยิบระหว่างเดิน)
        if (!assigned && restoreDestination && agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.SetDestination(prevDestination);
        }
    }

    private void AbortDragAfterExit()
    {
        ClearHoverZone();
        if (draggedStudent != null)
        {
            draggedStudent.transform.position = originalPosition;
            draggedStudent.transform.rotation = originalRotation;
        }
        if (draggedAgent != null) draggedAgent.enabled = true;
        if (draggedStudent != null) draggedStudent.enabled = true;

        draggedStudent = null;
        draggedAgent = null;
        hadActiveDestination = false;
    }

    private void ClearHoverZone()
    {
        if (hoveredZone != null)
        {
            hoveredZone.SetDragHoverState(false);
            hoveredZone = null;
        }
    }

    private void ShowRejectFeedback(ZoneController targetZone, StudentAI student)
    {
        string msg;
        if (!targetZone.IsPoweredOn)
        {
            msg = $"โซน {targetZone.zoneName} ปิดไฟอยู่";
        }
        else if (student.SeatsRequired > 1)
        {
            msg = $"ไม่มีโต๊ะว่างพอสำหรับ {student.SeatsRequired} คนในโซน {targetZone.zoneName}";
        }
        else
        {
            msg = $"โซน {targetZone.zoneName} ไม่มีโต๊ะว่างพอ";
        }

        Debug.Log(msg);

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            if (flashingZone != null && flashingZone != hoveredZone)
                flashingZone.SetDragHoverState(false);
        }
        flashCoroutine = StartCoroutine(FlashRejectedZone(targetZone, student));

        if (feedbackText != null)
        {
            if (feedbackCoroutine != null) StopCoroutine(feedbackCoroutine);
            feedbackCoroutine = StartCoroutine(DisplayFeedbackText(msg));
        }
    }

    private IEnumerator FlashRejectedZone(ZoneController zone, StudentAI student)
    {
        flashingZone = zone;
        zone.SetDragHoverState(true, student);
        yield return new WaitForSecondsRealtime(rejectFlashDuration);

        if (hoveredZone != zone)
            zone.SetDragHoverState(false);

        flashingZone = null;
        flashCoroutine = null;
    }

    private IEnumerator DisplayFeedbackText(string msg)
    {
        feedbackText.gameObject.SetActive(true);
        feedbackText.text = msg;
        yield return new WaitForSecondsRealtime(feedbackDuration);
        feedbackText.text = "";
        feedbackText.gameObject.SetActive(false);
        feedbackCoroutine = null;
    }
}