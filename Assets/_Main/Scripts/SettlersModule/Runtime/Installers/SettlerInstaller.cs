using System;
using UnityEngine;
using Zenject;

namespace SettlersModule
{
    public sealed class SettlerInstaller : MonoInstaller
    {
        [SerializeField] private SettlerView view;

        private void OnValidate()
        {
            view ??= GetComponent<SettlerView>();
        }

        public override void InstallBindings()
        {
            if (view == null)
                view = GetComponent<SettlerView>();

            if (view == null)
                throw new InvalidOperationException("SettlerInstaller: SettlerView is not assigned.");

            Container.Bind<SettlerView>()
                .FromInstance(view)
                .AsSingle();

            Container.BindInterfacesAndSelfTo<SettlerHealthComponent>()
                .AsSingle()
                .WithArguments(view.Settings.MaxHealth);

            Container.BindInterfacesAndSelfTo<SettlerController>()
                .AsSingle()
                .NonLazy();
        }
    }
}
