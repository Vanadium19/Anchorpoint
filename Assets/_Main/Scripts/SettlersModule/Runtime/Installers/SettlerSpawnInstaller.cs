using System;
using UnityEngine;
using Zenject;

namespace SettlersModule
{
    public sealed class SettlerSpawnInstaller : MonoInstaller
    {
        [SerializeField] private SettlerSpawnConfig config;

        public override void InstallBindings()
        {
            if (config == null)
                throw new InvalidOperationException("Settler spawn config is not assigned.");

            Container.BindInstance(config).AsSingle();
            Container.BindInterfacesAndSelfTo<SettlerPartyService>().AsSingle();
            Container.Bind<SettlerPartySaveable>().AsSingle();

            Container.BindInterfacesTo<SettlerSpawnController>().AsSingle();
            Container.BindExecutionOrder<SettlerSpawnController>(100);
        }
    }
}
