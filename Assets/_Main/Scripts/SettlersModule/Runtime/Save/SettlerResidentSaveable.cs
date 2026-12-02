using SaveModule;

namespace SettlersModule
{
    public sealed class SettlerResidentSaveable : ISaveable
    {
        private readonly SettlerResidentService _residentService;

        public string SaveKey => SettlerPartySaveable.RosterSaveKey;

        public SettlerResidentSaveable(SettlerResidentService residentService)
        {
            _residentService = residentService;
        }

        public string CreateMemento() => _residentService.CreateMemento();

        public void RestoreMemento(string data) => _residentService.RestoreMemento(data);
    }
}
