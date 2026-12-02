namespace ComponentsModule
{
    /// <summary>Controls whether base residents should move to their raid shelter points.</summary>
    public interface ISettlerRaidShelterService
    {
        void SetRaidShelterState(bool isSheltering);
    }
}
