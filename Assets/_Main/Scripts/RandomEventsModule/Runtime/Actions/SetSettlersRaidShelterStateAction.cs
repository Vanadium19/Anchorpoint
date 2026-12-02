using System.Threading;
using ComponentsModule;
using Cysharp.Threading.Tasks;

namespace RandomEventsModule
{
    /// <summary>Moves base residents into their shelters or releases them after a raid.</summary>
    public sealed class SetSettlersRaidShelterStateAction : RandomEventActionBase
    {
        private readonly ISettlerRaidShelterService _shelterService;
        private readonly bool _isSheltering;

        public SetSettlersRaidShelterStateAction(
            ISettlerRaidShelterService shelterService,
            bool isSheltering)
        {
            _shelterService = shelterService;
            _isSheltering = isSheltering;
        }

        public override UniTask<bool> ExecuteAsync(CancellationToken token)
        {
            _shelterService.SetRaidShelterState(_isSheltering);
            return UniTask.FromResult(true);
        }
    }
}
