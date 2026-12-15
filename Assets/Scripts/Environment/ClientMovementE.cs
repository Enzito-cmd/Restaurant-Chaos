
using UnityEngine;
using System;

public class ClientMovementE : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 2f;
    [SerializeField] private float acceleration = 5f;

    private Transform target;
    private Action onArrived;
    private TrafficLightController trafficController;

    private int routeIndex;
    private float currentSpeed;

    public void SetSpeed(float newSpeed)
    {
        speed = newSpeed;
        currentSpeed = 0f;
    }

    public void SetTarget(Transform newTarget, Action callback, int newRouteIndex)
    {
        target = newTarget;
        onArrived = callback;
        routeIndex = newRouteIndex;
        currentSpeed = 0f;
    }

    public void SetTrafficController(TrafficLightController controller)
    {
        trafficController = controller;
    }

    private void Update()
    {
        if (target == null)
            return;

        // Sin controlador, nunca avanzar.
        if (trafficController == null)
        {
            currentSpeed = 0f;
            return;
        }

        // Con rojo, detenerse.
        if (!trafficController.CanPedestriansMove(routeIndex))
        {
            currentSpeed = 0f;
            return;
        }

        if (Vector3.Distance(transform.position, target.position) < 0.2f)
        {
            target = null;
            currentSpeed = 0f;

            Action callback = onArrived;
            onArrived = null;
            callback?.Invoke();
            return;
        }

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            speed,
            acceleration * Time.deltaTime
        );

        transform.position += direction * currentSpeed * Time.deltaTime;
        transform.forward = direction;
    }
}
