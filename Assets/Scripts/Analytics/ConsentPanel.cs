using UnityEngine;

public class ConsentPanel : MonoBehaviour
{
    private void Awake()
    {
        gameObject.SetActive(!GameAnalytics.HasAnsweredConsent);
    }

    public void Accept()
    {
        Answer(true);
    }

    public void Decline()
    {
        Answer(false);
    }

    private void Answer(bool accepted)
    {
        GameAnalytics.SetConsent(accepted);
        gameObject.SetActive(false);
    }
}
