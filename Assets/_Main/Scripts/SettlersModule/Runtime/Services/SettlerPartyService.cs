using System.Collections.Generic;
using ComponentsModule;
using UnityEngine;

namespace SettlersModule
{
    public sealed class SettlerPartyService : IEnemyTargetSource
    {
        private readonly SettlerSpawnConfig _config;
        private readonly HashSet<SettlerController> _companions = new();
        private readonly List<Transform> _enemyTargets = new();

        public SettlerPartyService(SettlerSpawnConfig config)
        {
            _config = config;
        }

        public int CompanionCount => _companions.Count;
        public int MaxCompanions => _config.MaxCompanions;
        public IReadOnlyCollection<SettlerController> Companions => _companions;
        public IReadOnlyList<Transform> Targets => _enemyTargets;

        public bool TryRegister(SettlerController controller)
        {
            if (controller == null)
                return false;

            if (_companions.Contains(controller))
                return true;

            if (_companions.Count >= _config.MaxCompanions)
                return false;

            _companions.Add(controller);

            if (controller.Transform != null)
                _enemyTargets.Add(controller.Transform);

            return true;
        }

        public void Unregister(SettlerController controller)
        {
            if (controller == null)
                return;

            _companions.Remove(controller);

            if (controller.Transform != null)
                _enemyTargets.Remove(controller.Transform);
        }
    }
}
