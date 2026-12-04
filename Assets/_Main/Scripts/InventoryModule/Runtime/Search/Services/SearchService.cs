using System;
using UnityEngine;
using Zenject;

namespace InventoryModule
{
    public sealed class SearchService : IInitializable, ITickable, IDisposable
    {
        private readonly ExternalUIManager _externalUIManager;
        private readonly ISearchSpeedProvider _speedProvider;

        private ISearchableTarget _activeTarget;

        public SearchService(ExternalUIManager externalUIManager, ISearchSpeedProvider speedProvider)
        {
            _externalUIManager = externalUIManager;
            _speedProvider = speedProvider;
        }

        public void Initialize()
        {
            _externalUIManager.UIOpened += OnUIOpened;
            _externalUIManager.UIClosed += OnUIClosed;
        }

        public void Dispose()
        {
            _externalUIManager.UIOpened -= OnUIOpened;
            _externalUIManager.UIClosed -= OnUIClosed;
            StopActiveTarget();
        }

        public void Tick()
        {
            if (_activeTarget == null)
                return;

            var multiplier = Mathf.Max(0f, _speedProvider.Multiplier);
            _activeTarget.TickSearch(Time.deltaTime * multiplier);
        }

        private void OnUIOpened(IExternalUI ui)
        {
            var target = ui as ISearchableTarget;

            if (_activeTarget != null && _activeTarget != target)
                StopActiveTarget();

            if (target == null)
                return;

            _activeTarget = target;
            _activeTarget.StartSearch();
        }

        private void OnUIClosed() => StopActiveTarget();

        private void StopActiveTarget()
        {
            if (_activeTarget == null)
                return;

            _activeTarget.StopSearch();
            _activeTarget = null;
        }
    }
}

