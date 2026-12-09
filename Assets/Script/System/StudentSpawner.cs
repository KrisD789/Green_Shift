using UnityEngine;

public class StudentSpawner : MonoBehaviour
{
    [Header("โมเดลต้นแบบและจุดพิกัด")]
    [SerializeField] private GameObject[] studentPrefabs; // ลาก Prefab นักศึกษาชาย-หญิงมาใส่
    [SerializeField] private Transform spawnPoint;        // จุดทางเข้า
    [SerializeField] private Transform exitPoint;         // จุดทางออก
    [Tooltip("ปล่อยว่างไว้ได้ ระบบจะค้นหา ZoneController ทั้งหมดในฉากให้อัตโนมัติ")]
    [SerializeField] private ZoneController[] allZones;

    [Header("ตั้งค่าการปล่อยตัวละคร")]
    [SerializeField] private float spawnInterval = 5f;    // ปล่อยทุกๆ กี่วินาที
    private float timer = 1f;                             // เริ่มเกม 1 วินาทีแรกปล่อยคนแรกทันที

    private void Start()
    {
        if (allZones == null || allZones.Length == 0)
        {
            allZones = FindObjectsByType<ZoneController>(FindObjectsSortMode.None);
        }
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            SpawnStudent();
            timer = spawnInterval;
        }
    }

    private void SpawnStudent()
    {
        if (studentPrefabs == null || studentPrefabs.Length == 0 || spawnPoint == null)
        {
            Debug.LogWarning("ยังไม่ได้ใส่ Student Prefabs หรือ Spawn Point ใน StudentSpawner!");
            return;
        }

        GameObject prefab = studentPrefabs[Random.Range(0, studentPrefabs.Length)];
        GameObject studentObj = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);

        StudentAI ai = studentObj.GetComponent<StudentAI>();
        if (ai != null)
        {
            ai.Initialize(allZones, exitPoint);
        }
    }
}