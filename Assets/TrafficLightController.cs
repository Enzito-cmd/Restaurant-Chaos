
using UnityEngine;
using System.Collections;

public class TrafficLightController : MonoBehaviour
{
    public enum TrafficPhase
    {
        Group13Green,
        Group13Yellow,
        AllRedAfter13,
        Group24Green,
        Group24Yellow,
        AllRedAfter24,
        PedestriansGreen
    }

    public enum LightState
    {
        Red,
        Yellow,
        Green
    }

    [Header("Vehiculares 1 y 3")]
    [SerializeField] private Renderer[] carLights13;

    [Header("Vehiculares 2 y 4")]
    [SerializeField] private Renderer[] carLights24;

    [Header("Peatonales")]
    [SerializeField] private Renderer[] pedestrianLights12;
    [SerializeField] private Renderer[] pedestrianLights34;

    [Header("Materiales")]
    [SerializeField] private Material redMaterial;
    [SerializeField] private Material yellowMaterial;
    [SerializeField] private Material greenMaterial;

    [Header("Duraciones")]
    [SerializeField] private float carGreenTime = 10f;
    [SerializeField] private float carYellowTime = 3f;
    [SerializeField] private float allRedTime = 2f;
    [SerializeField] private float pedestrianGreenTime = 8f;

    public TrafficPhase CurrentPhase { get; private set; }

    private LightState group13State = LightState.Red;
    private LightState group24State = LightState.Red;

    private bool pedestriansGreen = false;

    private void Start()
    {
        UpdateAllLights();
        StartCoroutine(TrafficCycle());
    }

    public bool CanCarsMove(int routeIndex)
    {
        if (pedestriansGreen)
            return false;

        if (routeIndex == 0 || routeIndex == 2)
            return group13State == LightState.Green;

        if (routeIndex == 1 || routeIndex == 3)
            return group24State == LightState.Green;

        return false;
    }

    public bool CanPedestriansMove(int routeIndex)
    {
        return pedestriansGreen &&
               group13State == LightState.Red &&
               group24State == LightState.Red;
    }

    public LightState GetCarSignalState(int routeIndex)
    {
        if (routeIndex == 0 || routeIndex == 2)
            return group13State;

        if (routeIndex == 1 || routeIndex == 3)
            return group24State;

        return LightState.Red;
    }

    private IEnumerator TrafficCycle()
    {
        while (true)
        {
            // GRUPO 1 Y 3
            pedestriansGreen = false;
            group13State = LightState.Green;
            group24State = LightState.Red;
            CurrentPhase = TrafficPhase.Group13Green;
            UpdateAllLights();

            yield return new WaitForSeconds(carGreenTime);

            group13State = LightState.Yellow;
            CurrentPhase = TrafficPhase.Group13Yellow;
            UpdateAllLights();

            yield return new WaitForSeconds(carYellowTime);

            // TODOS EN ROJO
            group13State = LightState.Red;
            group24State = LightState.Red;
            CurrentPhase = TrafficPhase.AllRedAfter13;
            UpdateAllLights();

            yield return new WaitForSeconds(allRedTime);

            // GRUPO 2 Y 4
            group24State = LightState.Green;
            CurrentPhase = TrafficPhase.Group24Green;
            UpdateAllLights();

            yield return new WaitForSeconds(carGreenTime);

            group24State = LightState.Yellow;
            CurrentPhase = TrafficPhase.Group24Yellow;
            UpdateAllLights();

            yield return new WaitForSeconds(carYellowTime);

            // TODOS EN ROJO
            group13State = LightState.Red;
            group24State = LightState.Red;
            CurrentPhase = TrafficPhase.AllRedAfter24;
            UpdateAllLights();

            yield return new WaitForSeconds(allRedTime);

            // PEATONES
            pedestriansGreen = true;
            CurrentPhase = TrafficPhase.PedestriansGreen;
            UpdateAllLights();

            yield return new WaitForSeconds(pedestrianGreenTime);

            pedestriansGreen = false;
            UpdateAllLights();

            yield return new WaitForSeconds(allRedTime);
        }
    }

    private void UpdateAllLights()
    {
        UpdateLightGroup(carLights13, group13State);
        UpdateLightGroup(carLights24, group24State);

        LightState pedestrianState = //Esto no lo use porque es lo que no funca, porque lo usa en las luces verticales como las horizontales
            pedestriansGreen &&
            group13State == LightState.Red &&
            group24State == LightState.Red
            ? LightState.Green
            : LightState.Red;


        LightState state0 = LightState.Red;
        LightState state1 = LightState.Green;

        switch (group13State)
        {
            case LightState.Green:
                state1 = LightState.Green;
                break;

            case LightState.Red:
                state1 = LightState.Red;
                break;

            case LightState.Yellow:
                state1 = LightState.Red;
                break;
        }

        switch (group24State)
        {
            case LightState.Green:
                state0 = LightState.Green;
                break;

            case LightState.Red:
                state0 = LightState.Red;
                break;

            case LightState.Yellow:
                state0 = LightState.Red;
                break;
        }
        UpdateLightGroup(pedestrianLights12, state0); //Originalmente en vez de usar state usaba la variable local "pedestrianState", tanto en esta línea como la de abajo
        UpdateLightGroup(pedestrianLights34, state1);
    
}


    private void UpdateLightGroup(
        Renderer[] lights,
        LightState state)
    {
        if (lights == null)
            return;

        Material material = redMaterial;

        if (state == LightState.Green)
            material = greenMaterial;
        else if (state == LightState.Yellow)
            material = yellowMaterial;

        if (material == null)
            return;

        foreach (Renderer light in lights)
        {
            if (light != null)
                light.material = material;
        }
    }
}
