
using UnityEngine;
using System.Collections.Generic;

public class CarSensor : MonoBehaviour
{
    private HashSet<Collider> cars = new HashSet<Collider>();

    public bool CarInside => cars.Count > 0;

    private void OnTriggerEnter(Collider other)
    {
        if (IsCar(other))
            cars.Add(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsCar(other))
            cars.Remove(other);
    }

    public float GetDistanceToClosestCar(
        Vector3 position,
        Vector3 direction)
    {
        float closestDistance = float.MaxValue;

        direction.y = 0f;
        direction.Normalize();

        foreach (Collider car in cars)
        {
            if (car == null ||
                !car.enabled ||
                !car.gameObject.activeInHierarchy)
                continue;

            Vector3 closestPoint = car.ClosestPoint(position);
            Vector3 offset = closestPoint - position;

            offset.y = 0f;

            float distanceAhead = Vector3.Dot(offset, direction);

            // Ignorar autos que estén detrás o al costado.
            if (distanceAhead <= 0f)
                continue;

            float lateralDistance =
                Vector3.Distance(offset, direction * distanceAhead);

            if (lateralDistance > 1.5f)
                continue;

            if (distanceAhead < closestDistance)
                closestDistance = distanceAhead;
        }

        return closestDistance == float.MaxValue
            ? -1f
            : closestDistance;
    }

    private void Update()
    {
        cars.RemoveWhere(car =>
            car == null ||
            !car.enabled ||
            !car.gameObject.activeInHierarchy
        );
    }

    private void OnDisable()
    {
        cars.Clear();
    }

    private bool IsCar(Collider other)
    {
        CarMovement car =
            other.GetComponentInParent<CarMovement>();

        return car != null && car.transform != transform.root;
    }
}
