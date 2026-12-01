
using UnityEngine;
using System;

public class CarMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float rotationSpeed = 5f;

    [Header("Arrival")]
    [SerializeField] private float arrivalDistance = 1f;

    [Header("Traffic")]
    [SerializeField] private float detectionDistance = 8f;
    [SerializeField] private float brakeSpeed = 25f;

    [Header("Pedestrian Detection")]
    [SerializeField] private float visionDistance = 20f;
    [SerializeField] private float visionRadius = 2.5f;
    [SerializeField] private LayerMask pedestrianLayer;

    [Header("Sensor")]
    [SerializeField] private CarSensor frontSensor;


    private bool pedestrianDetected;

    private Transform target;
    private Action onReachedTarget;

    private float currentSpeed;

    [Header("Traffic Lights")]
    private TrafficLightController trafficController;
    private Transform stopPoint;
    private int routeIndex;
    private bool passedStopPoint;

    public void SetTarget(
    Transform newTarget,
    Action reachedTargetCallback,
    TrafficLightController controller,
    int newRouteIndex,
    Transform newStopPoint)
    {
        target = newTarget;
        onReachedTarget = reachedTargetCallback;

        trafficController = controller;
        routeIndex = newRouteIndex;
        stopPoint = newStopPoint;

        passedStopPoint = false;

        currentSpeed = moveSpeed;
        pedestrianDetected = false;
    }

    private void Update()
    {
        MoveTowardsTarget();
    }

    private void DetectPedestrian(Vector3 direction)
    {
        pedestrianDetected = false;

        float dynamicDistance = Mathf.Max(
            visionDistance,
            currentSpeed * 0.7f
        );

        Vector3 origin =
            transform.position + Vector3.up * 0.5f;

        if (Physics.SphereCast(
            origin,
            visionRadius,
            direction,
            out RaycastHit hit,
            dynamicDistance,
            pedestrianLayer))
        {
            ClientMovementE client =
                hit.collider.GetComponentInParent<ClientMovementE>();

            if (client != null)
            {
                pedestrianDetected = true;
            }
        }
    }


    private void MoveTowardsTarget()
    {
        if (target == null)
            return;

        if (Vector3.Distance(transform.position, target.position) <= arrivalDistance)
        {
            Action callback = onReachedTarget;

            target = null;
            onReachedTarget = null;

            callback?.Invoke();
            return;
        }

        bool green = trafficController != null &&
                     trafficController.CanCarsMove(routeIndex);

        float stopDistance = stopPoint != null
            ? Vector3.Distance(transform.position, stopPoint.position)
            : 0f;

        if (!passedStopPoint && green)
        {
            if (stopPoint == null || stopDistance <= arrivalDistance)
                passedStopPoint = true;
        }

        bool redLight = !green && !passedStopPoint;

        // Si está en rojo, su destino temporal es la línea de detención.
        Transform destination = redLight && stopPoint != null
            ? stopPoint
            : target;

        Vector3 direction = destination.position - transform.position;
        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance > 0f)
            direction.Normalize();

        DetectPedestrian(direction);

        bool carAhead = IsCarAhead(direction);

        bool emergencyStop =
            frontSensor != null &&
            frontSensor.PedestrianInside;

        bool waitingAtStopPoint =
            redLight &&
            (stopPoint == null || stopDistance <= arrivalDistance);

        bool shouldBrake =
            pedestrianDetected ||
            emergencyStop ||
            carAhead ||
            waitingAtStopPoint;

        if (shouldBrake)
        {
            currentSpeed = Mathf.MoveTowards(
                currentSpeed,
                0f,
                brakeSpeed * Time.deltaTime
            );
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(
                currentSpeed,
                moveSpeed,
                brakeSpeed * Time.deltaTime
            );
        }

        transform.position +=
            direction * currentSpeed * Time.deltaTime;

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction) *
                Quaternion.Euler(0f, -90f, 0f);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }


    private bool IsCarAhead(Vector3 direction)
    {
        RaycastHit hit;

        Vector3 origin =
            transform.position + Vector3.up * 0.5f;

        if (Physics.Raycast(
            origin,
            direction,
            out hit,
            detectionDistance))
        {
            CarMovement otherCar =
                hit.collider.GetComponentInParent<CarMovement>();

            if (otherCar != null && otherCar != this)
            {
                return true;
            }
        }

        return false;
    }

    public void SetSpeed(float speed)
    {
        moveSpeed = speed;
        currentSpeed = speed;
    }
}
