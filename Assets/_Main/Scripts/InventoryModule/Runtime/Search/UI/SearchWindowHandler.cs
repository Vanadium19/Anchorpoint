using UnityEngine;
using Zenject;

namespace InventoryModule
{
    public sealed class SearchWindowHandler : ExternalUIHandler
    {
        public SearchWindowHandler(ExternalUIManager manager, DiContainer diContainer, Canvas canvas)
            : base(manager, diContainer, canvas)
        {
        }

        protected override bool CanHandle(IExternalUI ui) => ui is ISearchableTarget;

        protected override GameObject CreateView(IExternalUI ui)
        {
            var instance = InstantiateView(ui);
            var view = instance.GetComponent<SearchWindowView>();

            if (view != null)
                view.Initialize((ISearchableTarget)ui, DiContainer);

            return instance;
        }

        protected override void OnReactivated(IExternalUI ui, GameObject view)
        {
            if (view != null && view.TryGetComponent<SearchWindowView>(out var searchWindow))
                searchWindow.Initialize((ISearchableTarget)ui, DiContainer);
        }
    }
}

