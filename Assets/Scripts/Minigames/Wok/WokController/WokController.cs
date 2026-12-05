using System.Collections;
using RestaurantChaos.Tutorial;
using UnityEngine;

public class WokController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject minigameContainer;

    [Header("Tutorial")]
    [SerializeField] private MinigameGuide prepGuide;

    [Header("Food")]
    [SerializeField] private GameObject wokRicePrefab;
    [SerializeField] private PlayerHoldSystem playerHoldSystem;

    private WokVisuals visuals;
    private WokPrepPhase prepPhase;
    private WokCookPhase cookPhase;
    private bool isMinigameActive = false;
    private WokTransition transition;
    private Coroutine startSequenceCoroutine;

    private void Start()
    {
        if (minigameContainer != null)
        {
            minigameContainer.SetActive(false);
        }

        prepPhase = GetComponent<WokPrepPhase>();
        cookPhase = GetComponent<WokCookPhase>();
        visuals = GetComponent<WokVisuals>();
        transition = GetComponent<WokTransition>();
    }

    public void StartMinigame()
    {
        SoundManager.Instance?.PlaySound(SoundType.WokStart);
        isMinigameActive = true;

        if (transition != null)
        {
            transition.ResetBowls();
        }

        if (minigameContainer != null)
        {
            minigameContainer.SetActive(true);
        }

        startSequenceCoroutine = StartCoroutine(StartSequence());
    }

    private IEnumerator StartSequence()
    {
        if (visuals != null)
        {
            yield return StartCoroutine(visuals.AnimatePanIn());
        }

        if (prepGuide != null)
        {
            yield return prepGuide.PlayIfNeeded();
        }

        startSequenceCoroutine = null;

        if (prepPhase != null)
        {
            prepPhase.StartPrepPhase();

            if (prepGuide != null)
            {
                prepPhase.GrabFromCollider(prepGuide.ConsumeClickedCollider());
            }
        }
    }

    public void EndMinigame()
    {
        if (!isMinigameActive) return;

        StartCoroutine(EndSequence());
    }

    private IEnumerator EndSequence()
    {
        isMinigameActive = false;

        CursorManager.Request(CursorStyle.Default);

        if (startSequenceCoroutine != null)
        {
            StopCoroutine(startSequenceCoroutine);
            startSequenceCoroutine = null;
        }

        if (transition != null)
        {
            transition.StopTransition();
        }

        if (prepPhase != null)
        {
            prepPhase.StopPrepPhase();
        }

        if (cookPhase != null)
        {
            cookPhase.StopCooking();
        }

        if (visuals != null)
        {
            yield return StartCoroutine(visuals.AnimatePanOut());
        }

        if (minigameContainer != null)
        {
            minigameContainer.SetActive(false);
        }
    }

    public void CookPhase()
    {
        WokTransition transition = GetComponent<WokTransition>();

        if (transition != null)
        {
            transition.StartTransition();
        }
    }

    public void FinishCooking(bool won)
    {
        if (won)
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySound(SoundType.CookingSuccess);
            }
            if (playerHoldSystem != null && wokRicePrefab != null)
            {
                GameObject spawnedFood = Instantiate(wokRicePrefab);
                spawnedFood.SetActive(true);

                bool itemGiven = playerHoldSystem.HoldExistingItem(spawnedFood);

                if (itemGiven)
                {
                    Debug.Log("Wok handled");
                }
                else
                {
                    Destroy(spawnedFood);
                }
            }
        }
        else
        {
            GameAnalytics.MinigameLost(ItemType.WokRice);

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySound(SoundType.CookingFail);
            }
        }

        if (MinigameManager.Instance != null)
        {
            MinigameManager.Instance.ExitMinigame();
        }
    }
}