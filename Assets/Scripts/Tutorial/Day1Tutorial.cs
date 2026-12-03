using System.Collections;
using RestaurantChaos.Clients;
using UnityEngine;

namespace RestaurantChaos.Tutorial
{
    public class Day1Tutorial : TutorialSequence
    {
        [Header("Signs")]
        [SerializeField] [TextArea] private string[] welcomeSigns;
        [SerializeField] [TextArea] private string[] kitchenSigns;
        [SerializeField] [TextArea] private string[] cookSigns;
        [SerializeField] [TextArea] private string[] placeDishSigns;
        [SerializeField] [TextArea] private string[] trashSigns;
        [SerializeField] [TextArea] private string[] openRestaurantSigns;
        [SerializeField] [TextArea] private string[] seatClientSigns;
        [SerializeField] [TextArea] private string[] orderSigns;
        [SerializeField] [TextArea] private string[] deliverSigns;
        [SerializeField] [TextArea] private string[] collectMoneySigns;
        [SerializeField] [TextArea] private string[] completeSigns;

        [Header("Signs (Spanish)")]
        [SerializeField] [TextArea] private string[] welcomeSignsEs;
        [SerializeField] [TextArea] private string[] kitchenSignsEs;
        [SerializeField] [TextArea] private string[] cookSignsEs;
        [SerializeField] [TextArea] private string[] placeDishSignsEs;
        [SerializeField] [TextArea] private string[] trashSignsEs;
        [SerializeField] [TextArea] private string[] openRestaurantSignsEs;
        [SerializeField] [TextArea] private string[] seatClientSignsEs;
        [SerializeField] [TextArea] private string[] orderSignsEs;
        [SerializeField] [TextArea] private string[] deliverSignsEs;
        [SerializeField] [TextArea] private string[] collectMoneySignsEs;
        [SerializeField] [TextArea] private string[] completeSignsEs;

        [Header("Images")]
        [SerializeField] private GameObject controlsImage;

        [Header("Targets")]
        [SerializeField] private Transform wokStation;
        [SerializeField] private Transform wokPoint;

        private ClientBase client;

        private Transform WokArrowTarget
        {
            get
            {
                if (wokStation != null)
                {
                    return wokStation;
                }

                return wokPoint;
            }
        }

        protected override IEnumerator Run()
        {
            yield return ShowSigns(welcomeSigns, welcomeSignsEs);
            yield return ShowImage(controlsImage);
            yield return KitchenStep(kitchenSigns, kitchenSignsEs);
            yield return CookStep();
            yield return PlaceDishStep();
            yield return OpenRestaurantStep();
            yield return SeatClientStep();
            yield return OrderStep();
            yield return DeliverStep();
            yield return CollectMoneyStep();
        }

        private IEnumerator CookStep()
        {
            yield return ShowSigns(cookSigns, cookSignsEs);
            yield return WaitForDishInHand();
        }

        private IEnumerator WaitForDishInHand()
        {
            pointer.PointAt(WokArrowTarget, wokPoint);

            while (!IsHolding(ItemType.WokRice) || IsMinigameBusy())
            {
                yield return null;
            }

            pointer.Clear();
        }

        private IEnumerator PlaceDishStep()
        {
            yield return ShowSigns(placeDishSigns, placeDishSignsEs);
            yield return ShowSigns(trashSigns, trashSignsEs);

            while (FindRestWithPlate() == null)
            {
                if (!IsHolding(ItemType.WokRice))
                {
                    yield return WaitForDishInHand();
                }

                PointAtAvailableRests();

                yield return null;
            }

            pointer.Clear();
        }

        private IEnumerator OpenRestaurantStep()
        {
            yield return ShowSigns(openRestaurantSigns, openRestaurantSignsEs);
            yield return WaitForRestaurantOpen();
        }

        private IEnumerator SeatClientStep()
        {
            while (ClientRegistry.ActiveCount == 0)
            {
                yield return null;
            }

            client = FindFirstObjectByType<ClientBase>();

            yield return WaitForClientToBeSeen(client);

            if (client != null && !(client.CurrentState is SitState))
            {
                yield return ShowSigns(seatClientSigns, seatClientSignsEs);
            }

            ClientChair[] chairs = FindObjectsByType<ClientChair>(FindObjectsSortMode.None);

            while (client != null && !(client.CurrentState is SitState))
            {
                if (client.IsFollowingPlayer)
                {
                    pointer.ShowPathTo(FindNearestFreeChair(chairs));
                }
                else if (!pointer.IsPointing)
                {
                    pointer.PointAtCharacter(client.transform);
                }

                yield return null;
            }

            pointer.Clear();
        }

        private Transform FindNearestFreeChair(ClientChair[] chairs)
        {
            Transform nearest = null;
            float nearestDistance = float.MaxValue;

            foreach (ClientChair chair in chairs)
            {
                float distance = (chair.transform.position - player.transform.position).sqrMagnitude;

                if (chair.IsSittable && !chair.IsOccupied && distance < nearestDistance)
                {
                    nearest = chair.transform;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        private IEnumerator OrderStep()
        {
            yield return ShowSigns(orderSigns, orderSignsEs);

            while (client != null && OrderBoard.OpenTicketCount == 0)
            {
                yield return null;
            }
        }

        private IEnumerator DeliverStep()
        {
            yield return ShowSigns(deliverSigns, deliverSignsEs);

            Transform pointedArrow = null;
            Transform pointedGlow = null;

            while (client != null && !client.IsEating && !client.IsLeaving)
            {
                PlateRest restWithPlate = FindRestWithPlate();
                Transform wantedArrow = null;
                Transform wantedGlow = null;

                if (restWithPlate != null)
                {
                    wantedArrow = restWithPlate.HeldPlate.transform;
                }
                else if (IsHolding(ItemType.WokRice))
                {
                    wantedArrow = client.transform;
                }
                else
                {
                    wantedArrow = WokArrowTarget;
                    wantedGlow = wokPoint;
                }

                if (wantedArrow != pointedArrow || wantedGlow != pointedGlow)
                {
                    pointedArrow = wantedArrow;
                    pointedGlow = wantedGlow;

                    if (pointedArrow == client.transform)
                    {
                        pointer.PointAtCharacter(pointedArrow);
                    }
                    else
                    {
                        pointer.PointAt(pointedArrow, pointedGlow);
                    }
                }

                yield return null;
            }

            pointer.Clear();
        }

        private IEnumerator CollectMoneyStep()
        {
            yield return ShowSigns(collectMoneySigns, collectMoneySignsEs);

            MoneyPickup pointed = null;

            while (true)
            {
                MoneyPickup money = FindFirstObjectByType<MoneyPickup>();

                if (money != pointed)
                {
                    pointed = money;

                    if (money != null)
                    {
                        pointer.PointAt(money.transform, false);
                    }
                    else
                    {
                        pointer.Clear();
                    }
                }

                if (client == null && money == null)
                {
                    break;
                }

                yield return null;
            }

            pointer.Clear();

            yield return ShowSigns(completeSigns, completeSignsEs);
        }
    }
}
