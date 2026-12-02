using System;
using UnityEngine;
using Zenject;

namespace RandomEventsModule
{
    [Serializable]
    public sealed class SetSettlersRaidShelterStateActionAsset :
        ZenjectRandomEventActionAsset<SetSettlersRaidShelterStateAction>
    {
        [SerializeField] private bool isSheltering;

        protected override object[] GetArguments(DiContainer container) =>
            new object[] { isSheltering };
    }
}
