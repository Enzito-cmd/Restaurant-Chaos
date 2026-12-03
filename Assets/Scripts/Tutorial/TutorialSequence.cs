using System.Collections;
using System.Collections.Generic;
using RestaurantChaos.Clients;
using UnityEngine;

namespace RestaurantChaos.Tutorial
{
    public abstract class TutorialSequence : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] protected TutorialSignUI signUI;
        [SerializeField] protected TutorialPointer pointer;
        [SerializeField] protected PlayerController player;
        [SerializeField] protected PlayerInteraction playerInteraction;
        [SerializeField] protected PlayerHoldSystem holdSystem;

        [Header("Kitchen")]
        [SerializeField] protected Transform kitchenCheckpoint;
        [SerializeField] protected float checkpointRadius = 1.5f;

        [Header("Door")]
        [SerializeField] protected Transform doorPoint;

        [Header("Clients")]
        [SerializeField] protected float clientSightDelay = 2.5f;

        protected PlateRest[] plateRests;

        private readonly List<Transform> availableRestPoints = new List<Transform>();
        private Coroutine runningSequence;

        public virtual bool AllowsInteraction(IInteractable interactable)
        {
            return true;
        }

        public void Begin()
        {
            if (runningSequence != null)
            {
                StopCoroutine(runningSequence);
            }

            runningSequence = StartCoroutine(RunAndFinish());
        }

        protected abstract IEnumerator Run();

        private IEnumerator RunAndFinish()
        {
            while (SceneTransition.IsRunning || DayTitleUI.IsShowing)
            {
                yield return null;
            }

            plateRests = FindObjectsByType<PlateRest>(FindObjectsSortMode.None);

            yield return Run();

            runningSequence = null;
            pointer.Clear();

            while (signUI.IsShowing)
            {
                yield return null;
            }

            yield return DayManager.Instance.FadeToNextDay();
        }

        protected IEnumerator ShowSigns(string[] pages)
        {
            yield return ShowWithOptions(pages, null);
        }

        protected IEnumerator ShowSigns(string[] english, string[] spanish)
        {
            yield return ShowWithOptions(Localization.Pick(english, spanish), null);
        }

        protected IEnumerator WaitForRestaurantOpen()
        {
            DayManager.Instance.SetOpeningAllowed(true);

            pointer.PointAt(doorPoint, false);
            pointer.HideArrowModels();

            while (!DayManager.Instance.IsRestaurantOpen)
            {
                yield return null;
            }

            pointer.Clear();
        }

        protected IEnumerator ShowImage(GameObject image)
        {
            if (image == null)
            {
                yield break;
            }

            SignOptions options = new SignOptions();

            options.showObjects = new GameObject[] { image };
            options.hideBubble = true;

            yield return ShowWithOptions(new string[] { string.Empty }, options);
        }

        private IEnumerator ShowWithOptions(string[] pages, SignOptions options)
        {
            if (pages == null || pages.Length == 0)
            {
                yield break;
            }

            while (IsMinigameBusy())
            {
                yield return null;
            }

            SetPlayerFrozen(true);
            yield return signUI.ShowPages(pages, options);
            SetPlayerFrozen(false);
        }

        protected IEnumerator WaitForClientToBeSeen(ClientBase client)
        {
            float elapsed = 0f;

            while (client != null && elapsed < clientSightDelay && !(client.CurrentState is SitState))
            {
                elapsed += Time.deltaTime;

                yield return null;
            }
        }

        protected IEnumerator KitchenStep(string[] english, string[] spanish)
        {
            yield return ShowSigns(english, spanish);
            yield return GoToKitchen();
        }

        protected IEnumerator GoToKitchen()
        {
            pointer.PointAt(kitchenCheckpoint, true);

            while (!IsPlayerNear(kitchenCheckpoint, checkpointRadius))
            {
                yield return null;
            }

            pointer.Clear();
        }

        protected PlateRest FindRestWithPlate()
        {
            foreach (PlateRest rest in plateRests)
            {
                if (rest != null && rest.HeldPlate != null)
                {
                    return rest;
                }
            }

            return null;
        }

        protected void PointAtAvailableRests()
        {
            availableRestPoints.Clear();

            foreach (PlateRest rest in plateRests)
            {
                if (rest != null && rest.CanDepositHeldPlate())
                {
                    availableRestPoints.Add(rest.PlatePoint);
                }
            }

            pointer.PointAtAll(availableRestPoints);
        }

        private void SetPlayerFrozen(bool frozen)
        {
            player.SetMovement(!frozen);
            playerInteraction.SetLocked(frozen);
        }

        protected bool IsMinigameBusy()
        {
            return MinigameManager.Instance != null && MinigameManager.Instance.IsBusy;
        }

        protected bool IsPlayerNear(Transform point, float radius)
        {
            Vector3 offset = player.transform.position - point.position;
            offset.y = 0f;

            return offset.magnitude <= radius;
        }

        protected bool IsHolding(ItemType itemType)
        {
            if (holdSystem == null || !holdSystem.IsHoldingItem)
            {
                return false;
            }

            HoldableItem item = holdSystem.GetHeldItem().GetComponentInChildren<HoldableItem>();

            return item != null && item.itemType == itemType;
        }
    }
}
