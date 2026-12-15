
using UnityEngine;
using System;

public class ClientMovementE : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 2f;
    [SerializeField] private float acceleration = 5f;
    [SerializeField] private float arrivalDistance = 0.2f;

    [Header("Queue")]
    [SerializeField] private float releaseDelay = 0.8f;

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

    private bool releaseDelayStarted;
    private float releaseTimer;

    private Animator animator;
    private Quaternion initialRotation;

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
        initialRotation = transform.rotation;

        animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            animator.applyRootMotion = false;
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
        releaseDelayStarted = false;
        releaseTimer = 0f;

        pedestrianQueue = PedestrianQueue.Instance;
    }

    private void Update()
    {
        // Mantener la rotación inicial.
        transform.rotation = initialRotation;

        if (target == null || trafficController == null)
            return;

        if (pedestrianQueue == null)
            pedestrianQueue = PedestrianQueue.Instance;

        bool isGreen = trafficController.CanPedestriansMove(routeIndex);

        // SEMÁFORO VERDE
        if (isGreen)
        {
            // Si está en una fila, debe esperar su turno.
            if (registeredInQueue)
            {
                if (pedestrianQueue == null)
                {
                    currentSpeed = 0f;
                    return;
                }

                // Solo sale el primero de la fila.
                if (!pedestrianQueue.IsFirstInQueue(this, stopPointIndex))
                {
                    currentSpeed = 0f;
                    return;
                }

                // Iniciar el retraso de salida.
                if (!releaseDelayStarted)
                {
                    releaseDelayStarted = true;
                    releaseTimer = 0f;
                }

                releaseTimer += Time.deltaTime;

                // Todavía debe esperar.
                if (releaseTimer < releaseDelay)
                {
                    currentSpeed = 0f;
                    return;
                }

                // Ya puede salir de la fila.
                RemoveFromQueue();

                isWaiting = false;
                releaseDelayStarted = false;
                releaseTimer = 0f;
                currentSpeed = 0f;
            }

            // Comprobar si llegó al destino.
            if (Vector3.Distance(transform.position, target.position) <= arrivalDistance)
            {
                FinishMovement();
                return;
            }

            // Reanudar movimiento.
            MoveTowards(target.position);
            return;
        }

        // SEMÁFORO ROJO
        releaseDelayStarted = false;
        releaseTimer = 0f;

        // Si ya llegó a su lugar, permanece quieto.
        if (isWaiting)
        {
            currentSpeed = 0f;
            transform.position = frozenPosition;
            return;
        }

        if (pedestrianQueue == null)
        {
            currentSpeed = 0f;
            return;
        }

        // Registrarse en la fila.
        if (!registeredInQueue)
        {
            stopPointIndex =
                pedestrianQueue.FindNearestStopPoint(transform.position);

            if (stopPointIndex < 0)
            {
                currentSpeed = 0f;
                return;
            }

            pedestrianQueue.Register(this, stopPointIndex);
            registeredInQueue = true;
        }

        // Obtener su lugar en la fila.
        Vector3 waitingPosition =
            pedestrianQueue.GetWaitingPosition(this, stopPointIndex);

        float distance = Vector3.Distance(
            transform.position,
            waitingPosition
        );

        // Caminar hasta su lugar.
        if (distance > arrivalDistance)
        {
            MoveTowards(waitingPosition);
            return;
        }

        // Llegó: anular velocidad y congelar posición.
        currentSpeed = 0f;
        frozenPosition = transform.position;
        isWaiting = true;
    }

    private void MoveTowards(Vector3 destination)
    {
        Vector3 direction = destination - transform.position;
        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance <= arrivalDistance)
        {
            currentSpeed = 0f;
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
        currentSpeed = 0f;
        isWaiting = false;

        releaseDelayStarted = false;
        releaseTimer = 0f;

        Action callback = onArrived;
        onArrived = null;

        callback?.Invoke();
    }

    private void OnDisable()
    {
        RemoveFromQueue();
        currentSpeed = 0f;
    }
}
