
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CarSpawner : MonoBehaviour
{
    [Header("Car Prefabs")]
    [SerializeField] private GameObject[] carPrefabs;

    [Header("Spawn Points")]
    [SerializeField] private Transform[] spawnPoints;

    [Header("End Points")]
    [SerializeField] private Transform[] endPoints;

    [Header("Stop Points")]
    [SerializeField] private Transform[] stopPoints;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private float carSpeed = 15f;
    [SerializeField] private int poolSize = 16;

    [Header("Spawn Clearance")]
    [SerializeField] private float spawnCheckRadius = 2.5f;

    [Header("Traffic Lights")]
    [SerializeField] private TrafficLightController trafficController;

    private List<GameObject> carPool = new List<GameObject>();

    private void Start()
    {
        CreatePool();
        StartCoroutine(SpawnCarsCoroutine());
    }

    private void CreatePool()
    {
        if (carPrefabs == null || carPrefabs.Length == 0)
            return;

        for (int i = 0; i < poolSize; i++)
        {
            GameObject prefab = carPrefabs[
                Random.Range(0, carPrefabs.Length)
            ];

            if (prefab == null)
                continue;

            GameObject car = Instantiate(prefab);
            car.SetActive(false);

            carPool.Add(car);
        }
    }

    private IEnumerator SpawnCarsCoroutine()
    {
        while (true)
        {
            SpawnCar();
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private void SpawnCar()
    {
        if (spawnPoints == null ||
            endPoints == null ||
            stopPoints == null)
            return;

        if (spawnPoints.Length == 0 ||
            endPoints.Length < spawnPoints.Length ||
            stopPoints.Length < spawnPoints.Length)
            return;

        GameObject car = GetCarFromPool();

        if (car == null)
            return;

        int startIndex = Random.Range(0, spawnPoints.Length);

        // Probar todos los puntos, empezando por uno aleatorio.
        for (int attempt = 0; attempt < spawnPoints.Length; attempt++)
        {
            int index = (startIndex + attempt) % spawnPoints.Length;

            Transform spawnPoint = spawnPoints[index];
            Transform endPoint = endPoints[index];
            Transform stopPoint = stopPoints[index];

            if (spawnPoint == null || endPoint == null || stopPoint == null)
                continue;

            if (IsSpawnBlocked(spawnPoint.position))
                continue;

            car.transform.position = spawnPoint.position;
            car.transform.rotation = spawnPoint.rotation;

            CarMovement movement = car.GetComponent<CarMovement>();

            if (movement == null)
                return;

            movement.SetSpeed(carSpeed);

            movement.SetTarget(
                endPoint,
                () => ReturnCarToPool(car),
                trafficController,
                index,
                stopPoint
            );

            car.SetActive(true);
            return;
        }
    }

    private bool IsSpawnBlocked(Vector3 position)
    {
        Collider[] hits = Physics.OverlapSphere(
            position,
            spawnCheckRadius
        );

        foreach (Collider hit in hits)
        {
            CarMovement otherCar =
                hit.GetComponentInParent<CarMovement>();

            if (otherCar != null && otherCar.gameObject.activeInHierarchy)
                return true;
        }

        return false;
    }

    private GameObject GetCarFromPool()
    {
        for (int i = 0; i < carPool.Count; i++)
        {
            if (!carPool[i].activeInHierarchy)
                return carPool[i];
        }

        return null;
    }

    private void ReturnCarToPool(GameObject car)
    {
        car.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        if (spawnPoints == null)
            return;

        Gizmos.color = Color.yellow;

        foreach (Transform point in spawnPoints)
        {
            if (point != null)
                Gizmos.DrawWireSphere(point.position, spawnCheckRadius);
        }
    }
}
