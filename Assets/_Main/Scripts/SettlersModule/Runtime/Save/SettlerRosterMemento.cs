using System;
using System.Collections.Generic;

namespace SettlersModule
{
    [Serializable]
    public sealed class SettlerRosterMemento
    {
        public List<SettlerResidentRecord> Residents = new();
    }

    [Serializable]
    public sealed class SettlerResidentRecord
    {
        public string SettlerId;
        public string DisplayName;
    }
}
