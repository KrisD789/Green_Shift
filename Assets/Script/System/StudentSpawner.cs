using System.Collections.Generic;
using UnityEngine;

public class StudentSpawner : MonoBehaviour
{
    [Header("โมเดลต้นแบบและจุดพิกัด")]
    [SerializeField] private GameObject[] studentPrefabs; // ลากไฟล์ Prefab จากหน้าต่าง Project เท่านั้น
    [SerializeField] private Transform spawnPoint;        // จุดประตูทางเข้า
    [SerializeField] private Transform exitPoint;         // จุดประตูทางออก

    [Header("จุดยืนรอในโซนพัก (Waiting Spots)")]
    [Tooltip("สร้าง Empty Object วางเรียงในโซนพัก (เช่น Wait_01 ถึง Wait_04) เพื่อไม่ให้นักศึกษายืนซ้อนกัน")]
    [SerializeField] private Transform[] waitingPoints;
    private bool[] waitingSpotOccupied;

    [Header("ตั้งค่าการปล่อยตัวละคร")]
    [SerializeField] private float spawnInterval = 5f;
    private float timer = 1f;

    private readonly List<GameObject> validPrefabsBuffer = new List<GameObject>();
    private bool hasWarnedMissingPrefab;

    private void Awake()
    {
        if (waitingPoints != null)
        {
            waitingSpotOccupied = new bool[waitingPoints.Length];
        }
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            // รีเซ็ตเวลาก่อนเรียกฟังก์ชัน กัน Error ทำให้รันซ้ำทุกเฟรม
            timer = spawnInterval;
            TrySpawnStudent();
        }
    }

    private void TrySpawnStudent()
    {
        if (studentPrefabs == null || studentPrefabs.Length == 0 || spawnPoint == null)
        {
            Debug.LogWarning("ยังไม่ได้ใส่ Student Prefabs หรือ Spawn Point ใน StudentSpawner!");
            return;
        }

        // คัดเฉพาะ Prefab ที่ยังมีอยู่จริง (กันช่องที่เป็น null หรือถูก Destroy)
        validPrefabsBuffer.Clear();
        for (int i = 0; i < studentPrefabs.Length; i++)
        {
            if (studentPrefabs[i] != null)
            {
                validPrefabsBuffer.Add(studentPrefabs[i]);
            }
            else if (!hasWarnedMissingPrefab)
            {
                Debug.LogWarning($"StudentSpawner: ช่อง Student Prefabs[{i}] เป็น None หรือถูกทำลายไปแล้ว — ให้ลากไฟล์ Prefab จากหน้าต่าง Project มาใส่ใหม่");
                hasWarnedMissingPrefab = true;
            }
        }

        if (validPrefabsBuffer.Count == 0)
        {
            return;
        }

        // หาจุดยืนรอที่ยังว่างอยู่ในโซนพัก
        int freeSlotIndex = GetFreeWaitingSlot();
        if (freeSlotIndex == -1)
        {
            return;
        }

        Transform assignedWaitSpot = waitingPoints[freeSlotIndex];

        // สร้างตัวละครให้สำเร็จก่อน ค่อยจองช่องรอคิว
        GameObject prefab = validPrefabsBuffer[Random.Range(0, validPrefabsBuffer.Count)];
        GameObject studentObj = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);

        StudentAI ai = studentObj.GetComponent<StudentAI>();
        if (ai == null)
        {
            Debug.LogWarning($"StudentSpawner: Prefab '{prefab.name}' ไม่มีคอมโพเนนต์ StudentAI");
            Destroy(studentObj);
            return;
        }

        waitingSpotOccupied[freeSlotIndex] = true;
        int capturedIndex = freeSlotIndex;
        ai.Initialize(assignedWaitSpot, exitPoint, () =>
        {
            if (waitingSpotOccupied != null && capturedIndex < waitingSpotOccupied.Length)
            {
                waitingSpotOccupied[capturedIndex] = false;
            }
        });
    }

    private int GetFreeWaitingSlot()
    {
        if (waitingSpotOccupied == null || waitingPoints == null) return -1;
        for (int i = 0; i < waitingSpotOccupied.Length; i++)
        {
            if (!waitingSpotOccupied[i] && i < waitingPoints.Length && waitingPoints[i] != null)
            {
                return i;
            }
        }
        return -1;
    }
}