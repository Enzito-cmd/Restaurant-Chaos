namespace RestaurantChaos.Clients
{
    public class NormalClient : ClientBase
    {
        protected override void OnPatienceExpired()
        {
            GameAnalytics.ClientGaveUp(this);
            ChangeState(new LeaveState(this));
        }
    }
}
