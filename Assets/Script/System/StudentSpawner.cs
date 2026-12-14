using UnityEngine;

public class StudentSpawner : MonoBehaviour
{
    [Header("โมเดลต้นแบบและจุดพิกัด")]
    [SerializeField] private GameObject[] studentPrefabs; // ลาก Prefab นักศึกษาชาย-หญิงมาใส่
    [SerializeField] private Transform spawnPoint;        // จุดประตูทางเข้า
    [SerializeField] private Transform exitPoint;         // จุดประตูทางออก

    [Header("จุดยืนรอในโซนพัก (Waiting Spots)")]
    [Tooltip("สร้าง Empty Object วางเรียงในโซนพัก (เช่น Wait_01 ถึง Wait_04) เพื่อไม่ให้นักศึกษายืนซ้อนกัน")]
    [SerializeField] private Transform[] waitingPoints;
    private bool[] waitingSpotOccupied;

    [Header("ตั้งค่าการปล่อยตัวละคร")]
    [SerializeField] private float spawnInterval = 5f;
    private float timer = 1f;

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
            TrySpawnStudent();
            timer = spawnInterval;
        }
    }

    private void TrySpawnStudent()
    {
        if (studentPrefabs == null || studentPrefabs.Length == 0 || spawnPoint == null)
        {
            Debug.LogWarning("ยังไม่ได้ใส่ Student Prefabs หรือ Spawn Point ใน StudentSpawner!");
            return;
        }

        // หาจุดยืนรอที่ยังว่างอยู่ในโซนพัก
        int freeSlotIndex = GetFreeWaitingSlot();
        if (freeSlotIndex == -1)
        {
            // ถ้าโซนพักเต็มหมดแล้ว ให้รอจนกว่าผู้เล่นจะลากนักศึกษาไปนั่ง
            return;
        }

        // จองจุดยืนรอ
        waitingSpotOccupied[freeSlotIndex] = true;
        Transform assignedWaitSpot = waitingPoints[freeSlotIndex];

        // สร้างนักศึกษาและส่งเดินไปที่จุดยืนรอในโซนพัก
        GameObject prefab = studentPrefabs[Random.Range(0, studentPrefabs.Length)];
        GameObject studentObj = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);

        StudentAI ai = studentObj.GetComponent<StudentAI>();
        if (ai != null)
        {
            int capturedIndex = freeSlotIndex;
            ai.Initialize(assignedWaitSpot, exitPoint, () =>
            {
                // คืนจุดยืนรอให้ว่างเมื่อผู้เล่นลากนักศึกษาไปนั่งโซนอื่นแล้ว
                if (waitingSpotOccupied != null && capturedIndex < waitingSpotOccupied.Length)
                {
                    waitingSpotOccupied[capturedIndex] = false;
                }
            });
        }
    }

    private int GetFreeWaitingSlot()
    {
        if (waitingSpotOccupied == null) return -1;
        for (int i = 0; i < waitingSpotOccupied.Length; i++)
        {
            if (!waitingSpotOccupied[i]) return i;
        }
        return -1;
    }
}