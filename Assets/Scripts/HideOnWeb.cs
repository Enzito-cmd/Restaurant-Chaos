using UnityEngine;

public class HideOnWeb : MonoBehaviour
{
    private void Awake()
    {
        gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
    }
}
