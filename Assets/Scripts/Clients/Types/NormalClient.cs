namespace RestaurantChaos.Clients
{
    public class NormalClient : ClientBase
    {
        protected override void OnPatienceExpired()
        {
            GameAnalytics.ClientLeft(this);
            ChangeState(new LeaveState(this));
        }
    }
}
