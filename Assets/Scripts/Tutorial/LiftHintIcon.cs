using UnityEngine;

namespace RestaurantChaos.Tutorial
{
    public class LiftHintIcon : MonoBehaviour
    {
        [SerializeField] private RectTransform icon;
        [SerializeField] private float lift = 50f;
        [SerializeField] private float period = 1f;

        private Vector2 basePosition;

        private void Awake()
        {
            basePosition = icon.anchoredPosition;
        }

        private void Update()
        {
            float t = Mathf.Repeat(Time.unscaledTime / period, 1f);

            icon.anchoredPosition = basePosition + Vector2.up * (Mathf.SmoothStep(0f, 1f, t) * lift);
        }
    }
}
