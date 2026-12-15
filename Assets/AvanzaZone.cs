
using UnityEngine;
using System.Collections.Generic;

public class AvanzaZone : MonoBehaviour
{
    private HashSet<CarMovement> carsInside =
        new HashSet<CarMovement>();

    private void OnTriggerEnter(Collider other)
    {
        CarMovement car =
            other.GetComponentInParent<CarMovement>();

        if (car != null)
            carsInside.Add(car);
    }

    private void OnTriggerExit(Collider other)
    {
        CarMovement car =
            other.GetComponentInParent<CarMovement>();

        if (car != null)
            carsInside.Remove(car);
    }

    private void Update()
    {
        carsInside.RemoveWhere(car =>
            car == null || !car.gameObject.activeInHierarchy
        );
    }

    public bool IsCarInside(CarMovement car)
    {
        return carsInside.Contains(car);
    }

    private void OnDisable()
    {
        carsInside.Clear();
    }
}
