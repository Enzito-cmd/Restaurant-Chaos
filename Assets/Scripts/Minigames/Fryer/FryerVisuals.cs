using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Collections;

public class FryerVisuals : MonoBehaviour
{
    [Header("Basket References")]
    public Transform basket;
    public Transform basketUpPoint;
    public Transform basketDownPoint;
    public float basketSpeed = 3f;
    private Vector3 targetBasketPos;
    private Vector3 basketBasePos;

    [Header("Basket Shake")]
    [SerializeField] private float shakeHeight = 0.3f;
    [SerializeField] private float shakeDuration = 0.45f;
    [SerializeField] private float shakeCycles = 2f;

    private float shakeOffset;
    private Coroutine shakeRoutine;

    [Header("Tempuras")]
    public GameObject tempuraPrefab;
    public Transform[] spawnPoints;
    [SerializeField] private float hopHeight = 0.4f;
    [SerializeField] private float hopDuration = 0.4f;

    private List<Rigidbody> spawnedTempuras = new List<Rigidbody>();
    private readonly List<Pose> restPoses = new List<Pose>();
    private Coroutine hopRoutine;

    [Header("Frying Look")]
    public Material tempuraMaterial;
    public float shadeSpeed = 3f;

    private float fried;
    private float targetFried;

    [Header("Serve Animation")]
    public Transform plate;
    public Transform plateFoodPoint;
    public Transform plateStartPoint;
    public Transform plateStopPoint;
    public Transform plateEndPoint;
    public float plateMoveDuration = 0.8f;
    public Vector3 basketTiltAxis = Vector3.forward;
    public float basketTiltAngle = -70f;
    public float basketTiltDuration = 0.35f;
    public float tempuraFlightTime = 0.6f;
    public float tempuraArcHeight = 1f;
    public float tempuraDelay = 0.15f;
    public float tempuraSpacing = 0.5f;

    [Header("Skillcheck UI")]
    public GameObject skillcheckCanvas;
    public RectTransform needle;
    public Image successZone;
    public TextMeshProUGUI countdownText;

    [Header("Counters UI")]
    public TextMeshProUGUI hitsText;
    public TextMeshProUGUI missesText;

    private void Start()
    {
        if (basket != null)
        {
            targetBasketPos = basket.position;
            basketBasePos = basket.position;
        }

        if (skillcheckCanvas != null) skillcheckCanvas.SetActive(false);
        if (countdownText != null) countdownText.gameObject.SetActive(false);

        UpdateHits(0, 0);
        UpdateMisses(0, 0);
    }

    private void Update()
    {
        if (basket != null)
        {
            basketBasePos = Vector3.Lerp(basketBasePos, targetBasketPos, Time.deltaTime * basketSpeed);
            basket.position = basketBasePos + Vector3.up * shakeOffset;
        }

        if (fried != targetFried)
        {
            fried = Mathf.MoveTowards(fried, targetFried, shadeSpeed * Time.deltaTime);
            ApplyFried();
        }
    }

    public void SetFried(float value)
    {
        targetFried = value;
    }

    private void ApplyFried()
    {
        foreach (Rigidbody rb in spawnedTempuras)
        {
            if (rb != null)
            {
                TempuraShading.Apply(rb.gameObject, 1f, fried);
            }
        }
    }

    public void SpawnTempuras()
    {
        ClearTempuras();

        fried = 0f;
        targetFried = 0f;

        foreach (Transform spawnPoint in spawnPoints)
        {
            if (spawnPoint == null) continue;
            Quaternion randomRotation = Random.rotation;

            GameObject temp = Instantiate(tempuraPrefab, spawnPoint.position, randomRotation);
            TempuraShading.Setup(temp, tempuraMaterial);
            TempuraShading.Apply(temp, 1f, 0f);
            if (temp.TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                spawnedTempuras.Add(rb);
            }
        }
    }

    public void MoveBasketDown()
    {
        CarryTempuras();

        if (basketDownPoint != null) targetBasketPos = basketDownPoint.position;
    }

    public void MoveBasketUp()
    {
        if (basketUpPoint != null) targetBasketPos = basketUpPoint.position;
    }

    private void CarryTempuras()
    {
        restPoses.Clear();

        foreach (Rigidbody rb in spawnedTempuras)
        {
            rb.isKinematic = true;
            rb.detectCollisions = false;
            rb.transform.SetParent(basket, true);

            restPoses.Add(new Pose(rb.transform.localPosition, rb.transform.localRotation));
        }
    }

    public IEnumerator ServeTempuras()
    {
        if (basket == null || plate == null || plateFoodPoint == null || plateStartPoint == null || plateStopPoint == null || plateEndPoint == null) yield break;

        plate.position = plateStartPoint.position;
        plate.gameObject.SetActive(true);

        SoundManager.Instance?.PlaySound(SoundType.PlateSlide);

        yield return MinigameMotion.Move(plate, plateStopPoint.position, plateMoveDuration);

        Quaternion rest = basket.rotation;

        StartCoroutine(TiltBasket(rest, Quaternion.AngleAxis(basketTiltAngle, basketTiltAxis) * rest));

        yield return new WaitForSeconds(basketTiltDuration * 0.5f);

        Coroutine last = null;
        float center = (spawnedTempuras.Count - 1) * 0.5f;

        for (int i = 0; i < spawnedTempuras.Count; i++)
        {
            if (spawnedTempuras[i] == null) continue;

            Vector3 landing = plateFoodPoint.position + plateFoodPoint.right * ((i - center) * tempuraSpacing);

            SoundManager.Instance?.PlaySound(SoundType.FoodToss);

            last = StartCoroutine(ThrowTempura(spawnedTempuras[i].transform, landing));

            yield return new WaitForSeconds(tempuraDelay);
        }

        yield return last;

        StartCoroutine(TiltBasket(basket.rotation, rest));

        SoundManager.Instance?.PlaySound(SoundType.PlateSlide);

        yield return MinigameMotion.Move(plate, plateEndPoint.position, plateMoveDuration);

        plate.gameObject.SetActive(false);
    }

    private IEnumerator ThrowTempura(Transform tempura, Vector3 landing)
    {
        tempura.SetParent(null, true);

        yield return MinigameMotion.Arc(tempura, () => landing, tempuraFlightTime, tempuraArcHeight);

        tempura.SetParent(plateFoodPoint, true);
    }

    private IEnumerator TiltBasket(Quaternion from, Quaternion to)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / basketTiltDuration)
        {
            basket.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));

            yield return null;
        }

        basket.rotation = to;
    }

    public void ShakeBasket()
    {
        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
        }

        shakeRoutine = StartCoroutine(Shake());
    }

    private IEnumerator Shake()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / shakeDuration)
        {
            shakeOffset = Mathf.Abs(Mathf.Sin(t * Mathf.PI * shakeCycles)) * (1f - t) * shakeHeight;

            yield return null;
        }

        shakeOffset = 0f;
        shakeRoutine = null;
    }

    public void BumpTempuras()
    {
        if (hopRoutine != null)
        {
            StopCoroutine(hopRoutine);
        }

        hopRoutine = StartCoroutine(Hop());
    }

    private IEnumerator Hop()
    {
        Vector3[] spinAxes = new Vector3[restPoses.Count];

        for (int i = 0; i < spinAxes.Length; i++)
        {
            spinAxes[i] = Random.onUnitSphere;
        }

        for (float t = 0f; t < 1f; t += Time.deltaTime / hopDuration)
        {
            PoseTempuras(spinAxes, t);

            yield return null;
        }

        PoseTempuras(spinAxes, 1f);
        hopRoutine = null;
    }

    private void PoseTempuras(Vector3[] spinAxes, float t)
    {
        for (int i = 0; i < restPoses.Count; i++)
        {
            Transform tempura = spawnedTempuras[i].transform;

            tempura.localPosition = restPoses[i].position;
            tempura.position += Vector3.up * (Mathf.Sin(t * Mathf.PI) * hopHeight);
            tempura.localRotation = Quaternion.AngleAxis(360f * t, spinAxes[i]) * restPoses[i].rotation;
        }
    }

    public void UpdateSkillcheckUI(float needleAngle, float zoneStartAngle, float zoneFillAmount)
    {
        if (needle != null)
        {
            needle.localRotation = Quaternion.Euler(0, 0, -needleAngle);
        }

        if (successZone != null)
        {
            successZone.rectTransform.localRotation = Quaternion.Euler(0, 0, -zoneStartAngle);
            successZone.fillAmount = zoneFillAmount;
        }
    }

    public void ShowSkillcheck(bool show)
    {
        if (skillcheckCanvas != null) skillcheckCanvas.SetActive(show);
    }

    public void UpdateCountdownText(string text)
    {
        if (countdownText != null) countdownText.text = text;
    }

    public void ShowCountdown(bool show)
    {
        if (countdownText != null) countdownText.gameObject.SetActive(show);
    }


    public void UpdateHits(int currentHits, int requiredHits)
    {
        if (hitsText != null)
        {
            hitsText.text = $"{currentHits}/{requiredHits}";
        }
    }

    public void UpdateMisses(int currentMisses, int maxMisses)
    {
        if (missesText != null)
        {
            missesText.text = $"{currentMisses}/{maxMisses}";
        }
    }

    public void ClearTempuras()
    {
        foreach (Rigidbody rb in spawnedTempuras)
        {
            if (rb != null) Destroy(rb.gameObject);
        }
        spawnedTempuras.Clear();
        restPoses.Clear();
    }
}