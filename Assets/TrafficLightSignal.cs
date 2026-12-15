
using UnityEngine;

public class TrafficLightSignal : MonoBehaviour
{
    [SerializeField] private TrafficLightController trafficController;
    [SerializeField] private int routeIndex;

    public TrafficLightController.LightState GetState()
    {
        if (trafficController == null)
            return TrafficLightController.LightState.Red;

        return trafficController.GetCarSignalState(routeIndex);
    }
    public int GetRouteIndex()
    {
        return routeIndex;
    }
}
