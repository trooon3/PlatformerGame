namespace Controller
{
    public interface ILocationTrigger
    {
        string LocationName { get; }

        void TriggerLocation();
    }
}
