using UnityEngine;

namespace RestaurantChaos.Tutorial
{
    public class LiftHintIcon : MonoBehaviour
    {
        [SerializeField] private RectTransform icon;
        [SerializeField] private float lift = 50f;
        [SerializeField] private float bounceDuration = 0.45f;

        private Vector2 basePosition;

        private void Awake()
        {
            basePosition = icon.anchoredPosition;
        }

        private void Update()
        {
            float height = Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI / bounceDuration));

            icon.anchoredPosition = basePosition + Vector2.up * (height * lift);
        }
    }
}
