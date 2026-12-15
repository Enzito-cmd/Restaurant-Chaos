
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ClientSpawnerE : MonoBehaviour
{
    [Header("Client Prefabs")]
    [SerializeField] private GameObject[] clientPrefabs;

    [Header("Spawn Points")]
    [SerializeField] private Transform[] spawnPoints;

    [Header("End Points")]
    [SerializeField] private Transform[] endPoints;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private float clientSpeed = 2f;

    [Header("Pool")]
    [SerializeField] private int poolSize = 20;

    [Header("Spawn Clearance")]
    [SerializeField] private float spawnCheckRadius = 0.8f;

    [Header("Traffic Lights")]
    [SerializeField] private TrafficLightController trafficController;

    private List<GameObject> clientPool = new List<GameObject>();

    private void Start()
    {
        CreatePool();
        StartCoroutine(SpawnClientsCoroutine());
    }

    private void CreatePool()
    {
        if (clientPrefabs == null || clientPrefabs.Length == 0)
            return;

        for (int i = 0; i < poolSize; i++)
        {
            GameObject prefab = clientPrefabs[
                Random.Range(0, clientPrefabs.Length)
            ];

            if (prefab == null)
                continue;

            GameObject client = Instantiate(prefab);
            client.SetActive(false);

            clientPool.Add(client);
        }
    }

    private IEnumerator SpawnClientsCoroutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);
            SpawnClient();
        }
    }

    private void SpawnClient()
    {
        if (spawnPoints == null ||
            endPoints == null ||
            spawnPoints.Length == 0 ||
            endPoints.Length < spawnPoints.Length)
            return;

        GameObject client = GetClientFromPool();

        if (client == null)
            return;

        int startIndex = Random.Range(0, spawnPoints.Length);

        // Probar todos los puntos desde uno aleatorio.
        for (int attempt = 0; attempt < spawnPoints.Length; attempt++)
        {
            int index = (startIndex + attempt) % spawnPoints.Length;

            Transform spawnPoint = spawnPoints[index];
            Transform endPoint = endPoints[index];

            if (spawnPoint == null || endPoint == null)
                continue;

            if (IsSpawnBlocked(spawnPoint.position))
                continue;

            ClientMovementE movement =
                client.GetComponent<ClientMovementE>();

            if (movement == null)
                return;

            client.transform.position = spawnPoint.position;
            client.transform.rotation = spawnPoint.rotation;

            movement.SetTrafficController(trafficController);
            movement.SetSpeed(clientSpeed);

            movement.SetTarget(
                endPoint,
                () => ReturnClientToPool(client),
                index
            );

            client.SetActive(true);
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
            ClientMovementE other =
                hit.GetComponentInParent<ClientMovementE>();

            if (other != null && other.gameObject.activeInHierarchy)
                return true;
        }

        return false;
    }

    private GameObject GetClientFromPool()
    {
        for (int i = 0; i < clientPool.Count; i++)
        {
            if (!clientPool[i].activeInHierarchy)
                return clientPool[i];
        }

        return null;
    }

    private void ReturnClientToPool(GameObject client)
    {
        client.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        if (spawnPoints == null)
            return;

        Gizmos.color = Color.cyan;

        foreach (Transform point in spawnPoints)
        {
            if (point != null)
                Gizmos.DrawWireSphere(point.position, spawnCheckRadius);
        }
    }
}
