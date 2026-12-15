
using UnityEngine;

public class TrafficLightDetector : MonoBehaviour
{
    [Header("Raycast")]
    [SerializeField] private Transform rayOrigin;
    [SerializeField] private float rayDistance = 15f;
    [SerializeField] private LayerMask trafficLightLayer;

    public bool DetectSignal(
        Vector3 direction,
        out TrafficLightController.LightState state,
        out float distance)
    {
        state = TrafficLightController.LightState.Red;
        distance = 0f;

        if (rayOrigin == null)
            return false;

        Ray ray = new Ray(rayOrigin.position, direction);

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            rayDistance,
            trafficLightLayer,
            QueryTriggerInteraction.Collide))
        {
            TrafficLightSignal signal =
                hit.collider.GetComponentInParent<TrafficLightSignal>();

            if (signal != null)
            {
                state = signal.GetState();
                distance = hit.distance;
                return true;
            }
        }

        return false;
    }

    private void OnDrawGizmos()
    {
        if (rayOrigin == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(
            rayOrigin.position,
            rayOrigin.forward * rayDistance
        );
    }
}
