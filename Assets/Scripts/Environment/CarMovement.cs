
using System;
using UnityEngine;
using System.Collections.Generic;

public class CarMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float rotationSpeed = 5f;

    [Header("Traffic Detection")]
    [SerializeField] private float brakeSpeed = 25f;
    [SerializeField] private float stopBuffer = 2f;

    [Header("Queue")]
    [SerializeField] private CarSensor carSensor;
    [SerializeField] private float queueStopDistance = 2.5f;

    private Transform target;
    private Action onReachedTarget;

    private TrafficLightDetector detector;

    private float currentSpeed;

    // Zonas Avanza en las que está el auto.
    private HashSet<Collider> avanzaZones = new HashSet<Collider>();

    private void Awake()
    {
        detector = GetComponent<TrafficLightDetector>();

        if (carSensor == null)
            carSensor = GetComponentInChildren<CarSensor>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("AvanzaZone"))
            avanzaZones.Add(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("AvanzaZone"))
            avanzaZones.Remove(other);
    }

    private bool IsInsideIntersection()
    {
        avanzaZones.RemoveWhere(zone =>
            zone == null ||
            !zone.enabled ||
            !zone.gameObject.activeInHierarchy
        );

        return avanzaZones.Count > 0;
    }

    public void SetTarget(
        Transform newTarget,
        Action callback,
        TrafficLightController controller,
        int newRouteIndex,
        Transform newStopPoint)
    {
        target = newTarget;
        onReachedTarget = callback;
        currentSpeed = 0f;
    }

    private void Update()
    {
        MoveTowardsTarget();
    }

    private void MoveTowardsTarget()
    {
        if (target == null)
            return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        if (Vector3.Distance(transform.position, target.position) <= 1f)
        {
            Action callback = onReachedTarget;

            target = null;
            onReachedTarget = null;
            currentSpeed = 0f;

            callback?.Invoke();
            return;
        }

        float desiredSpeed = moveSpeed;

        // DETECCIÓN DE ZONA AVANZA
        bool insideIntersection = IsInsideIntersection();

        // DETECCIÓN DEL SEMÁFORO
        if (!insideIntersection &&
            detector != null &&
            detector.DetectSignal(
                direction,
                out TrafficLightController.LightState state,
                out float distance))
        {
            if (state != TrafficLightController.LightState.Green)
            {
                float remainingDistance = Mathf.Max(
                    0f,
                    distance - stopBuffer
                );

                float signalSpeed = Mathf.Sqrt(
                    2f * brakeSpeed * remainingDistance
                );

                desiredSpeed = Mathf.Min(
                    desiredSpeed,
                    signalSpeed
                );
            }
        }

        // DETECCIÓN DE LA FILA
        if (!insideIntersection &&
            carSensor != null &&
            carSensor.CarInside)
        {
            float distanceToCar =
                carSensor.GetDistanceToClosestCar(transform.position);

            if (distanceToCar >= 0f)
            {
                float remainingDistance = Mathf.Max(
                    0f,
                    distanceToCar - queueStopDistance
                );

                float queueSpeed = Mathf.Sqrt(
                    2f * brakeSpeed * remainingDistance
                );

                desiredSpeed = Mathf.Min(
                    desiredSpeed,
                    queueSpeed
                );
            }
        }

        // MOVIMIENTO
        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            desiredSpeed,
            brakeSpeed * Time.deltaTime
        );

        transform.position += direction * currentSpeed * Time.deltaTime;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction) *
            Quaternion.Euler(0f, -90f, 0f);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    public void SetSpeed(float speed)
    {
        moveSpeed = speed;
        currentSpeed = 0f;
    }

    private void OnDisable()
    {
        avanzaZones.Clear();
    }
}
