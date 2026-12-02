using PlayerModule;
using UnityEngine;
using Zenject;
using InventoryModule;
using SettlersModule;

namespace CampSaveModule
{
    public class CampSceneInstaller : MonoInstaller
    {
        [Header("Existing")]
        [SerializeField] private PlayerProvider playerProvider;

        [Header("Settler Residents")]
        [SerializeField] private SettlerSpawnConfig settlerSpawnConfig;
        [SerializeField] private Transform residentsSpawnPoint;
        [SerializeField] private SettlerResidentAreaView residentArea;

        public override void InstallBindings()
        {
            Container.Bind<PlayerProvider>()
                .FromInstance(playerProvider)
                .AsSingle();

            Container.Bind<InventorySaveable>()
                .AsSingle();

            Container.Bind<CampSaveable>()
                .AsSingle();

            Container.Bind<WorkbenchSaveable>()
                .AsSingle();

            Container.BindInterfacesTo<CampSaveHandler>()
                .AsSingle();

            if (settlerSpawnConfig == null)
                throw new System.InvalidOperationException("CampSceneInstaller: Settler Spawn Config is not assigned.");

            var spawnPoint = residentsSpawnPoint != null
                ? residentsSpawnPoint
                : playerProvider != null ? playerProvider.transform : transform;

            if (residentsSpawnPoint == null)
                Debug.LogWarning("CampSceneInstaller: Residents Spawn Point is not assigned. Residents will spawn near the player.");

            if (residentArea != null)
                Container.BindInstance(residentArea).AsSingle();
            else
                Debug.LogWarning("CampSceneInstaller: Resident Area is not assigned. Saved residents will spawn but remain stationary.");

            Container.BindInstance(settlerSpawnConfig).AsSingle();
            Container.Bind<SettlerPartyService>().AsSingle();

            Container.Bind<Transform>()
                .WithId(SettlerResidentService.SpawnPointId)
                .FromInstance(spawnPoint)
                .AsSingle();

            Container.BindInterfacesAndSelfTo<SettlerResidentService>().AsSingle();
            Container.Bind<SettlerResidentSaveable>().AsSingle();
        }

        private void OnValidate()
        {
            if (residentArea == null)
                residentArea = GetComponent<SettlerResidentAreaView>();
        }
    }
}
