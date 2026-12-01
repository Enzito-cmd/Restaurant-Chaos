
using UnityEngine;
using System.Collections;

public class TrafficLightController : MonoBehaviour
{
    public enum TrafficPhase
    {
        Route02,
        Route13,
        Pedestrians
    }

    [Header("Traffic Lights")]
    [SerializeField] private Renderer[] carLights;
    [SerializeField] private Renderer pedestrianLight;

    [Header("Light Materials")]
    [SerializeField] private Material redMaterial;
    [SerializeField] private Material greenMaterial;

    [Header("Phase Duration")]
    [SerializeField] private float carGreenTime = 10f;
    [SerializeField] private float pedestrianGreenTime = 7f;
    [SerializeField] private float allRedTime = 2f;

    public TrafficPhase CurrentPhase { get; private set; }

    public bool CanPedestriansMove =>
        CurrentPhase == TrafficPhase.Pedestrians;

    private bool route02Green;
    private bool route13Green;

    private void Start()
    {
        StartCoroutine(TrafficCycle());
    }

    public bool CanCarsMove(int routeIndex)
    {
        if (routeIndex == 0 || routeIndex == 2)
            return route02Green;

        if (routeIndex == 1 || routeIndex == 3)
            return route13Green;

        return false;
    }

    private IEnumerator TrafficCycle()
    {
        while (true)
        {
            SetAllRed();

            CurrentPhase = TrafficPhase.Route02;
            route02Green = true;
            UpdateCarLights();

            yield return new WaitForSeconds(carGreenTime);

            SetAllRed();
            yield return new WaitForSeconds(allRedTime);

            CurrentPhase = TrafficPhase.Route13;
            route13Green = true;
            UpdateCarLights();

            yield return new WaitForSeconds(carGreenTime);

            SetAllRed();
            yield return new WaitForSeconds(allRedTime);

            CurrentPhase = TrafficPhase.Pedestrians;
            UpdatePedestrianLight();

            yield return new WaitForSeconds(pedestrianGreenTime);
        }
    }

    private void SetAllRed()
    {
        route02Green = false;
        route13Green = false;

        UpdateCarLights();
        UpdatePedestrianLight();
    }

    private void UpdateCarLights()
    {
        if (carLights == null)
            return;

        for (int i = 0; i < carLights.Length; i++)
        {
            if (carLights[i] == null)
                continue;

            bool green = false;

            if (i == 0 || i == 2)
                green = route02Green;

            if (i == 1 || i == 3)
                green = route13Green;

            carLights[i].material = green
                ? greenMaterial
                : redMaterial;
        }
    }

    private void UpdatePedestrianLight()
    {
        if (pedestrianLight == null)
            return;

        pedestrianLight.material = CanPedestriansMove
            ? greenMaterial
            : redMaterial;
    }
}
