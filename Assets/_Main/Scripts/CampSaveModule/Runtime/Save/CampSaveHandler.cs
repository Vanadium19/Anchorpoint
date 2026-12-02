using System;
using Zenject;
using SaveModule;
using InventoryModule;
using EffectModule;

namespace CampSaveModule
{
    public class CampSaveHandler : IInitializable, IDisposable
    {
        private readonly IGameSaveLoader _gameSaveLoader;
        private readonly CampSaveable _campSaveable;
        private readonly InventorySaveable _inventorySaveable;
        private readonly BuffSaveable _buffSaveable;
        private readonly WorkbenchSaveable _workbenchSaveable;
        private readonly DeathLootSaveable _deathLootSaveable;
        private readonly IDeathLootSpawner _deathLootSpawner;
        private readonly SettlersModule.SettlerResidentSaveable _settlerResidentSaveable;

        public CampSaveHandler(
            [Inject(Id = GameSaveLoaderIds.Game)] IGameSaveLoader gameSaveLoader,
            CampSaveable campSaveable,
            InventorySaveable inventorySaveable,
            BuffSaveable buffSaveable,
            WorkbenchSaveable workbenchSaveable,
            DeathLootSaveable deathLootSaveable,
            IDeathLootSpawner deathLootSpawner,
            SettlersModule.SettlerResidentSaveable settlerResidentSaveable)
        {
            _gameSaveLoader = gameSaveLoader;
            _campSaveable = campSaveable;
            _inventorySaveable = inventorySaveable;
            _buffSaveable = buffSaveable;
            _workbenchSaveable = workbenchSaveable;
            _deathLootSaveable = deathLootSaveable;
            _deathLootSpawner = deathLootSpawner;
            _settlerResidentSaveable = settlerResidentSaveable;
        }

        public void Initialize()
        {
            _gameSaveLoader.RegisterSaveable(_campSaveable);
            _gameSaveLoader.RegisterSaveable(_inventorySaveable);
            _gameSaveLoader.RegisterSaveable(_buffSaveable);
            _gameSaveLoader.RegisterSaveable(_workbenchSaveable);
            _gameSaveLoader.RegisterSaveable(_deathLootSaveable);

            // Register after CampSaveable: it restores BaseLevelService before resident limits are evaluated.
            _gameSaveLoader.RegisterSaveable(_settlerResidentSaveable);

            _gameSaveLoader.Load();
            _deathLootSpawner.SpawnStoredPiles();
        }

        public void Dispose()
        {
            _gameSaveLoader.UnregisterSaveable(_campSaveable);
            _gameSaveLoader.UnregisterSaveable(_inventorySaveable);
            _gameSaveLoader.UnregisterSaveable(_buffSaveable);
            _gameSaveLoader.UnregisterSaveable(_workbenchSaveable);
            _gameSaveLoader.UnregisterSaveable(_deathLootSaveable);
            _gameSaveLoader.UnregisterSaveable(_settlerResidentSaveable);
        }
    }
}
