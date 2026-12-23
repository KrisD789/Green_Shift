using System.Collections.Generic;
using UnityEngine;

public class StudentSpawner : MonoBehaviour
{
    [Header("โมเดลต้นแบบและจุดพิกัด")]
    [SerializeField] private GameObject[] studentPrefabs; // ค่าเริ่มต้นหากวันนั้นไม่ได้ระบุชุด Prefab เอง
    [SerializeField] private Transform spawnPoint;        // จุดประตูทางเข้า
    [SerializeField] private Transform exitPoint;         // จุดประตูทางออก

    [Header("จุดยืนรอในโซนพัก (Waiting Spots)")]
    [Tooltip("สร้าง Empty Object วางเรียงในโซนพัก (เช่น Wait_01 ถึง Wait_04) เพื่อไม่ให้นักศึกษายืนซ้อนกัน")]
    [SerializeField] private Transform[] waitingPoints;
    private bool[] waitingSpotOccupied;

    [Header("ตั้งค่าการปล่อยตัวละคร")]
    [SerializeField] private float spawnInterval = 5f;
    [Tooltip("ปิดไว้เมื่อใช้คู่กับ DayCycleManager (เปิดเฉพาะฉากเทสที่ไม่มีตัวคุมวัน)")]
    [SerializeField] private bool autoStartSpawning = false;

    private GameObject[] activePrefabs;
    private float activeSpawnInterval;
    private float timer = 1f;
    private bool isSpawning;
    private int spawnGeneration;

    private readonly List<GameObject> validPrefabsBuffer = new List<GameObject>();
    private readonly List<GameObject> activeStudents = new List<GameObject>();
    private bool hasWarnedMissingPrefab;

    private void Awake()
    {
        if (waitingPoints != null)
        {
            waitingSpotOccupied = new bool[waitingPoints.Length];
        }

        activePrefabs = studentPrefabs;
        activeSpawnInterval = spawnInterval;
        isSpawning = autoStartSpawning;
    }

    private void Update()
    {
        if (!isSpawning) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = Mathf.Max(0.5f, activeSpawnInterval);
            TrySpawnStudent();
        }
    }

    // เรียกจาก DayCycleManager ตอนเริ่มวันใหม่
    public void BeginDay(GameObject[] dayPrefabs, float daySpawnInterval, float firstSpawnDelay = 1f)
    {
        activePrefabs = (dayPrefabs != null && dayPrefabs.Length > 0) ? dayPrefabs : studentPrefabs;
        activeSpawnInterval = Mathf.Max(0.5f, daySpawnInterval);
        timer = Mathf.Max(0f, firstSpawnDelay);
        hasWarnedMissingPrefab = false;
        isSpawning = true;
    }

    // เรียกเมื่อจบวัน / แพ้ / ชนะ
    public void StopSpawning()
    {
        isSpawning = false;
    }

    // ล้างนักศึกษาที่ค้างและคืนช่องรอคิวทั้งหมดก่อนเริ่มวันใหม่
    public void ResetForNewDay()
    {
        isSpawning = false;
        spawnGeneration++;

        for (int i = 0; i < activeStudents.Count; i++)
        {
            if (activeStudents[i] != null)
            {
                // ปิด Active ก่อน Destroy กัน Update/Noise Tick รันต่อในเฟรมเดียวกัน
                activeStudents[i].SetActive(false);
                Destroy(activeStudents[i]);
            }
        }
        activeStudents.Clear();

        if (waitingSpotOccupied != null)
        {
            for (int i = 0; i < waitingSpotOccupied.Length; i++)
            {
                waitingSpotOccupied[i] = false;
            }
        }

        activePrefabs = studentPrefabs;
        activeSpawnInterval = spawnInterval;
        hasWarnedMissingPrefab = false;
    }

    private void TrySpawnStudent()
    {
        activeStudents.RemoveAll(s => s == null);

        GameObject[] pool = (activePrefabs != null && activePrefabs.Length > 0)
            ? activePrefabs
            : studentPrefabs;

        if (pool == null || pool.Length == 0 || spawnPoint == null)
        {
            Debug.LogWarning("ยังไม่ได้ใส่ Student Prefabs หรือ Spawn Point ใน StudentSpawner!");
            return;
        }

        validPrefabsBuffer.Clear();
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null)
            {
                validPrefabsBuffer.Add(pool[i]);
            }
            else if (!hasWarnedMissingPrefab)
            {
                Debug.LogWarning($"StudentSpawner: ช่อง Prefabs[{i}] เป็น None หรือถูกทำลายไปแล้ว");
                hasWarnedMissingPrefab = true;
            }
        }

        if (validPrefabsBuffer.Count == 0) return;

        int freeSlotIndex = GetFreeWaitingSlot();
        if (freeSlotIndex == -1) return;

        Transform assignedWaitSpot = waitingPoints[freeSlotIndex];
        GameObject prefab = validPrefabsBuffer[Random.Range(0, validPrefabsBuffer.Count)];
        GameObject studentObj = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);

        StudentAI ai = studentObj.GetComponent<StudentAI>();
        if (ai == null)
        {
            Debug.LogWarning($"StudentSpawner: Prefab '{prefab.name}' ไม่มีคอมโพเนนต์ StudentAI");
            Destroy(studentObj);
            return;
        }

        activeStudents.Add(studentObj);
        waitingSpotOccupied[freeSlotIndex] = true;

        int capturedIndex = freeSlotIndex;
        int capturedGen = spawnGeneration;
        ai.Initialize(assignedWaitSpot, exitPoint, () =>
        {
            if (capturedGen != spawnGeneration) return;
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