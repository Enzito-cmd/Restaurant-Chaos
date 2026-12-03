using UnityEngine;
using UnityEngine.AI;

namespace RestaurantChaos.Tutorial
{
    public class TutorialPath : MonoBehaviour
    {
        [SerializeField] private LineRenderer line;
        [SerializeField] private CharacterController player;
        [SerializeField] private float heightOffset = 0.08f;
        [SerializeField] private float minDistance = 1.5f;
        [SerializeField] private float sampleRadius = 4f;

        private readonly Vector3[] corners = new Vector3[32];
        private NavMeshPath path;

        public Vector3 Origin => player.transform.position;

        private void Awake()
        {
            path = new NavMeshPath();

            Hide();
        }

        public void Hide()
        {
            line.enabled = false;
        }

        public void Show(Vector3 target)
        {
            Vector3 start = player.bounds.center;

            start.y = player.bounds.min.y;
            target.y = start.y;

            if (Vector3.Distance(start, target) < minDistance)
            {
                Hide();
                return;
            }

            int count = FindCorners(start, target);

            line.positionCount = count;

            for (int i = 0; i < count; i++)
            {
                corners[i].y = start.y + heightOffset;
                line.SetPosition(i, corners[i]);
            }

            line.enabled = true;
        }

        private int FindCorners(Vector3 start, Vector3 target)
        {
            int count = 0;

            if (NavMesh.SamplePosition(start, out NavMeshHit from, sampleRadius, NavMesh.AllAreas)
                && NavMesh.SamplePosition(target, out NavMeshHit to, sampleRadius, NavMesh.AllAreas)
                && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete)
            {
                count = path.GetCornersNonAlloc(corners);
            }

            if (count < 2)
            {
                count = 2;
                corners[1] = target;
            }

            corners[0] = start;

            return count;
        }
    }
}
