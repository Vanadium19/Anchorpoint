using SaveModule;
using UnityEngine;

namespace SettlersModule
{
    public sealed class SettlerPartySaveable : ISaveable
    {
        public const string RosterSaveKey = "settlers_roster";

        private readonly SettlerPartyService _partyService;
        private SettlerRosterMemento _previousResidents = new();

        public string SaveKey => RosterSaveKey;

        public SettlerPartySaveable(SettlerPartyService partyService)
        {
            _partyService = partyService;
        }

        public string CreateMemento()
        {
            var memento = new SettlerRosterMemento();

            if (_previousResidents?.Residents != null)
                memento.Residents.AddRange(_previousResidents.Residents);

            foreach (var companion in _partyService.Companions)
            {
                if (companion == null || !companion.CanBeEvacuated)
                    continue;

                memento.Residents.Add(new SettlerResidentRecord
                {
                    SettlerId = companion.SettlerId,
                    DisplayName = companion.DisplayName
                });
            }

            return JsonUtility.ToJson(memento);
        }

        public void RestoreMemento(string data)
        {
            if (string.IsNullOrWhiteSpace(data))
            {
                _previousResidents = new SettlerRosterMemento();
                return;
            }

            _previousResidents = JsonUtility.FromJson<SettlerRosterMemento>(data)
                                 ?? new SettlerRosterMemento();

            _previousResidents.Residents ??= new System.Collections.Generic.List<SettlerResidentRecord>();
        }
    }
}
