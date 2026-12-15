
using UnityEngine;
using System.Collections.Generic;

public class CarSensor : MonoBehaviour
{
    private HashSet<Collider> cars = new HashSet<Collider>();

    public bool CarInside => cars.Count > 0;

    public float GetDistanceToClosestCar(Vector3 position)
    {
        float closestDistance = float.MaxValue;

        foreach (Collider car in cars)
        {
            if (car == null || !car.enabled ||
                !car.gameObject.activeInHierarchy)
                continue;

            float distance = Vector3.Distance(
                position,
                car.ClosestPoint(position)
            );

            if (distance < closestDistance)
                closestDistance = distance;
        }

        return closestDistance == float.MaxValue
            ? -1f
            : closestDistance;
    }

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
