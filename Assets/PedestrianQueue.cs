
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

        // Dirección por la que llegan los peatones (la fija el primero de la fila)
        public Vector3 walkDirection = Vector3.zero;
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

    public void Register(
     ClientMovementE pedestrian,
     int index,
     Vector3 walkDirection)
    {
        if (!IsValid(index) || pedestrian == null)
            return;

        QueueData queue = queues[index];

        queue.pedestrians.RemoveAll(p => p == null);

        // Si la fila está vacía, este peatón marca la dirección de la fila
        if (queue.pedestrians.Count == 0)
        {
            walkDirection.y = 0f;

            queue.walkDirection = walkDirection.sqrMagnitude > 0.001f
                ? walkDirection.normalized
                : Vector3.zero;
        }

        if (!queue.pedestrians.Contains(pedestrian))
        {
            queue.pedestrians.Add(pedestrian);
        }
    }

    public void Unregister(ClientMovementE pedestrian, int index)
    {
        if (!IsValid(index) || pedestrian == null)
            return;

        QueueData queue = queues[index];

        queue.pedestrians.Remove(pedestrian);

        // Si la fila se queda vacía, la dirección se volverá a fijar con el siguiente
        if (queue.pedestrians.Count == 0)
            queue.walkDirection = Vector3.zero;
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

        Vector3 queueDirection = GetQueueDirection(queue);

        return queue.stopPoint.position +
               queueDirection * distanceBetweenPedestrians * position;
    }

    // La fila se forma hacia atrás de la dirección de llegada.
    // Si todavía no hay dirección, usa el forward del stop point como respaldo.
    private Vector3 GetQueueDirection(QueueData queue)
    {
        if (queue.walkDirection.sqrMagnitude > 0.001f)
            return -queue.walkDirection;

        Vector3 fallback = -queue.stopPoint.forward;
        fallback.y = 0f;

        return fallback.normalized;
    }

    // Devuelve el índice de la fila según el StopPoint con el que se ha chocado (-1 si no es un StopPoint)
    public int GetStopPointIndex(Transform point)
    {
        if (point == null)
            return -1;

        for (int i = 0; i < queues.Count; i++)
        {
            if (queues[i].stopPoint != null &&
                point.IsChildOf(queues[i].stopPoint))
            {
                return i;
            }
        }

        return -1;
    }

    // Número de peatones esperando en la fila
    public int GetQueueCount(int index)
    {
        if (!IsValid(index))
            return 0;

        queues[index].pedestrians.RemoveAll(p => p == null);

        return queues[index].pedestrians.Count;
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
