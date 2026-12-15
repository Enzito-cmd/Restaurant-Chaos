
using UnityEngine;
using System;

public class ClientMovementE : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 2f;
    [SerializeField] private float acceleration = 5f;
    [SerializeField] private float arrivalDistance = 0.2f;

    private Transform target;
    private Action onArrived;

    private TrafficLightController trafficController;
    private PedestrianQueue pedestrianQueue;

    private int routeIndex;
    private int stopPointIndex = -1;

    private float currentSpeed;
    private bool registeredInQueue;

    private bool isWaiting;
    private Vector3 frozenPosition;

    private Rigidbody rb;

    public void SetSpeed(float newSpeed)
    {
        speed = newSpeed;
    }

    public void SetTrafficController(TrafficLightController controller)
    {
        trafficController = controller;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
            // El movimiento lo controla este script.
            rb.isKinematic = true;

            // Evitar rotaciones.
            rb.constraints |= RigidbodyConstraints.FreezeRotation;
        }
    }

    public void SetTarget(
        Transform newTarget,
        Action callback,
        int newRouteIndex)
    {
        RemoveFromQueue();

        target = newTarget;
        onArrived = callback;
        routeIndex = newRouteIndex;

        currentSpeed = 0f;
        stopPointIndex = -1;
        registeredInQueue = false;
        isWaiting = false;

        pedestrianQueue = PedestrianQueue.Instance;
    }

    private void Update()
    {
        if (target == null || trafficController == null)
            return;

        if (pedestrianQueue == null)
            pedestrianQueue = PedestrianQueue.Instance;

        bool isGreen = trafficController.CanPedestriansMove(routeIndex);

        // SEMÁFORO VERDE
        if (isGreen)
        {
            isWaiting = false;

            RemoveFromQueue();

            if (Vector3.Distance(transform.position, target.position) <= arrivalDistance)
            {
                FinishMovement();
                return;
            }

            MoveTowards(target.position);
            return;
        }

        // SEMÁFORO ROJO
        if (pedestrianQueue == null)
        {
            Stop();
            return;
        }

        // REGISTRARSE EN LA FILA
        if (!registeredInQueue)
        {
            stopPointIndex =
                pedestrianQueue.FindNearestStopPoint(transform.position);

            if (stopPointIndex < 0)
            {
                Stop();
                return;
            }

            pedestrianQueue.Register(this, stopPointIndex);
            registeredInQueue = true;
        }

        // POSICIÓN ASIGNADA EN LA FILA
        Vector3 waitingPosition =
            pedestrianQueue.GetWaitingPosition(this, stopPointIndex);

        // SI YA ESTÁ ESPERANDO, NO SE MUEVE
        if (isWaiting)
        {
            Stop();
            transform.position = frozenPosition;
            return;
        }

        // TODAVÍA NO LLEGÓ A SU POSICIÓN
        if (Vector3.Distance(transform.position, waitingPosition) > arrivalDistance)
        {
            MoveTowards(waitingPosition);
            return;
        }

        // LLEGÓ: CONGELAR POSICIÓN
        frozenPosition = transform.position;
        isWaiting = true;

        Stop();
        transform.position = frozenPosition;
    }

    private void MoveTowards(Vector3 destination)
    {
        Vector3 direction = destination - transform.position;
        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance <= arrivalDistance)
        {
            Stop();
            return;
        }

        direction.Normalize();

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            speed,
            acceleration * Time.deltaTime
        );

        float step = Mathf.Min(
            currentSpeed * Time.deltaTime,
            distance
        );

        transform.position += direction * step;
    }

    private void Stop()
    {
        currentSpeed = 0f;
    }

    private void RemoveFromQueue()
    {
        if (!registeredInQueue)
            return;

        if (pedestrianQueue == null)
            pedestrianQueue = PedestrianQueue.Instance;

        if (pedestrianQueue != null)
        {
            pedestrianQueue.Unregister(this, stopPointIndex);
        }

        registeredInQueue = false;
        stopPointIndex = -1;
    }

    private void FinishMovement()
    {
        RemoveFromQueue();

        target = null;
        Stop();

        isWaiting = false;

        Action callback = onArrived;
        onArrived = null;

        callback?.Invoke();
    }

    private void OnDisable()
    {
        RemoveFromQueue();
    }
}
