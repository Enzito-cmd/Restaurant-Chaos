using UnityEngine;
using System;
using System.Collections.Generic;

public class ClientMovementE : MonoBehaviour
{
    private enum State
    {
        Walking,        // Camina hacia el destino
        GoingToQueue,   // Se ha parado en rojo y va a su sitio en la fila
        Waiting         // Está parado en la fila
    }

    [Header("Movement")]
    [SerializeField] private float speed = 2f;
    [SerializeField] private float acceleration = 5f;
    [SerializeField] private float arrivalDistance = 0.2f;

    private Transform target;
    private Action onArrived;

    private TrafficLightController trafficController;

    private int routeIndex;

    private float currentSpeed;

    private State state = State.Walking;

    private Vector3 frozenPosition;

    // Fila en la que está (-1 si no está en ninguna)
    private int queueIndex = -1;

    // Stop points ya comprobados en este recorrido
    private HashSet<int> checkedStopPoints = new HashSet<int>();

    private Quaternion initialRotation;

    private Animator animator;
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
        animator = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody>();

        SetRootMotion(true);
    }

    private void SetRootMotion(bool active)
    {
        if (animator != null)
            animator.applyRootMotion = active;
    }

    public void SetTarget(
        Transform newTarget,
        Action callback,
        int newRouteIndex)
    {
        LeaveQueue();

        target = newTarget;
        onArrived = callback;
        routeIndex = newRouteIndex;

        initialRotation = transform.rotation;

        currentSpeed = 0f;
        state = State.Walking;
        checkedStopPoints.Clear();

        if (animator != null)
        {
            animator.enabled = true;
            animator.speed = 1f;
            SetRootMotion(true);
        }

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
        }
    }

    private void Update()
    {
        transform.rotation = initialRotation;

        if (target == null || trafficController == null)
            return;

        bool isGreen =
            trafficController.CanPedestriansMove(routeIndex);

        // Si está en la fila, es verde y le toca, sale de la fila.
        if (queueIndex >= 0 && isGreen && IsFirstInQueue())
        {
            LeaveQueue();
            state = State.Walking;
        }

        switch (state)
        {
            case State.Walking:
                ResumeMovement();
                MoveTowards(target.position);
                CheckArrival();
                break;

            case State.GoingToQueue:
                ResumeMovement();
                MoveToQueueSpot();
                break;

            case State.Waiting:
                UpdateWaiting();
                break;
        }
    }

    // Se activa al chocar con un StopPoint (collider trigger con tag StopPoint)
    private void OnTriggerEnter(Collider other)
    {
        if (target == null || state != State.Walking)
            return;

        if (trafficController == null || PedestrianQueue.Instance == null)
            return;

        int index = PedestrianQueue.Instance.GetStopPointIndex(other.transform);

        // No es un StopPoint o ya se ha comprobado en este recorrido
        if (index < 0 || checkedStopPoints.Contains(index))
            return;

        checkedStopPoints.Add(index);

        bool isGreen = trafficController.CanPedestriansMove(routeIndex);
        bool queueEmpty = PedestrianQueue.Instance.GetQueueCount(index) == 0;

        // En verde y sin cola: sigue su camino.
        if (isGreen && queueEmpty)
            return;

        // En rojo (o con cola delante): se une a la fila.
        queueIndex = index;
        Vector3 walkDirection = target.position - transform.position;
        PedestrianQueue.Instance.Register(this, index, walkDirection);

        state = State.GoingToQueue;
    }

    private void MoveToQueueSpot()
    {
        if (PedestrianQueue.Instance == null || queueIndex < 0)
        {
            state = State.Walking;
            return;
        }

        Vector3 slot = PedestrianQueue.Instance.GetWaitingPosition(
            this,
            queueIndex
        );

        if (FlatDistance(transform.position, slot) <= arrivalDistance)
        {
            // Ha llegado a su sitio: se congela.
            frozenPosition = transform.position;
            state = State.Waiting;

            FreezeMovement();
            return;
        }

        MoveTowards(slot);
    }

    private void UpdateWaiting()
    {
        if (PedestrianQueue.Instance == null || queueIndex < 0)
        {
            state = State.Walking;
            return;
        }

        Vector3 slot = PedestrianQueue.Instance.GetWaitingPosition(
            this,
            queueIndex
        );

        // Si alguien de delante ha salido, la fila avanza y vuelve a moverse.
        if (FlatDistance(slot, frozenPosition) > arrivalDistance)
        {
            state = State.GoingToQueue;
            ResumeMovement();
            MoveToQueueSpot();
            return;
        }

        FreezeMovement();
    }

    private bool IsFirstInQueue()
    {
        return PedestrianQueue.Instance != null &&
               PedestrianQueue.Instance.IsFirstInQueue(this, queueIndex);
    }

    private void LeaveQueue()
    {
        if (queueIndex >= 0 && PedestrianQueue.Instance != null)
            PedestrianQueue.Instance.Unregister(this, queueIndex);

        queueIndex = -1;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;

        return Vector3.Distance(a, b);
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

    private void FreezeMovement()
    {
        currentSpeed = 0f;

        // Root Motion desactivado mientras espera.
        SetRootMotion(false);

        transform.position = frozenPosition;

        if (animator != null)
            animator.speed = 0f;

        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.constraints = RigidbodyConstraints.FreezeAll;
        }
    }

    private void ResumeMovement()
    {
        SetRootMotion(true);

        if (animator != null)
            animator.speed = 1f;

        if (rb != null)
            rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    private void CheckArrival()
    {
        if (Vector3.Distance(
            transform.position,
            target.position
        ) <= arrivalDistance)
        {
            FinishMovement();
        }
    }

    private void FinishMovement()
    {
        LeaveQueue();

        target = null;
        currentSpeed = 0f;
        state = State.Walking;

        Action callback = onArrived;
        onArrived = null;

        callback?.Invoke();
    }

    private void OnDisable()
    {
        LeaveQueue();

        currentSpeed = 0f;
        state = State.Walking;
        checkedStopPoints.Clear();
    }
}
