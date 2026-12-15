
using UnityEngine;
using System.Collections.Generic;

public class PedestrianQueue : MonoBehaviour
{
    public static PedestrianQueue Instance { get; private set; }

    [Header("Fila de peatones")]
    [SerializeField] private float distanceBetweenPedestrians = 1.2f;

    private class QueueData
    {
        public Transform stopPoint;
        public List<ClientMovementE> pedestrians =
            new List<ClientMovementE>();
    }

    private List<QueueData> queues = new List<QueueData>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        FindAllStopPoints();
    }

    private void FindAllStopPoints()
    {
        queues.Clear();

        GameObject[] points =
            GameObject.FindGameObjectsWithTag("StopPoint");

        foreach (GameObject point in points)
        {
            QueueData queue = new QueueData();
            queue.stopPoint = point.transform;
            queues.Add(queue);
        }

        Debug.Log("Puntos de espera encontrados: " + queues.Count);
    }

    public int FindNearestStopPoint(Vector3 position)
    {
        int nearestIndex = -1;
        float minDistance = Mathf.Infinity;

        for (int i = 0; i < queues.Count; i++)
        {
            if (queues[i].stopPoint == null)
                continue;

            float distance = Vector3.Distance(
                position,
                queues[i].stopPoint.position
            );

            if (distance < minDistance)
            {
                minDistance = distance;
                nearestIndex = i;
            }
        }

        return nearestIndex;
    }

    public void Register(ClientMovementE pedestrian, int index)
    {
        if (!IsValid(index) || pedestrian == null)
            return;

        if (!queues[index].pedestrians.Contains(pedestrian))
        {
            queues[index].pedestrians.Add(pedestrian);
        }
    }

    public void Unregister(ClientMovementE pedestrian, int index)
    {
        if (!IsValid(index) || pedestrian == null)
            return;

        queues[index].pedestrians.Remove(pedestrian);
    }

    // COMPROBAR SI ES EL PRIMERO DE LA FILA
    public bool IsFirstInQueue(ClientMovementE pedestrian, int index)
    {
        if (!IsValid(index) || pedestrian == null)
            return false;

        List<ClientMovementE> pedestrians =
            queues[index].pedestrians;

        pedestrians.RemoveAll(p => p == null);

        if (pedestrians.Count == 0)
            return false;

        return pedestrians[0] == pedestrian;
    }

    public Vector3 GetWaitingPosition(
        ClientMovementE pedestrian,
        int index)
    {
        if (!IsValid(index))
            return pedestrian.transform.position;

        QueueData queue = queues[index];

        int position = queue.pedestrians.IndexOf(pedestrian);

        if (position < 0)
            return queue.stopPoint.position;

        Vector3 queueDirection = -queue.stopPoint.forward;

        return queue.stopPoint.position +
               queueDirection * distanceBetweenPedestrians * position;
    }

    private bool IsValid(int index)
    {
        return index >= 0 &&
               index < queues.Count &&
               queues[index].stopPoint != null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
