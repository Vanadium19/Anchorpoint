using System.Collections.Generic;
using ComponentsModule;
using PlayerModule;
using UnityEngine;
using Zenject;

namespace EnemyModule
{
    public sealed class EnemyTargetSelector
    {
        private readonly EnemyConfig _config;
        private readonly PlayerProvider _playerProvider;
        private readonly ILineOfSightComponent _lineOfSight;
        private readonly IEnemyTargetSource _enemyTargetSource;
        private readonly List<Collider> _targetColliders = new();

        private Transform _player;

        public EnemyTargetSelector(
            EnemyConfig config,
            PlayerProvider playerProvider,
            ILineOfSightComponent lineOfSight,
            [InjectOptional] IEnemyTargetSource enemyTargetSource = null)
        {
            _config = config;
            _playerProvider = playerProvider;
            _lineOfSight = lineOfSight;
            _enemyTargetSource = enemyTargetSource;
        }

        public bool TryGetVisibleTarget(
            Transform observer,
            float range,
            float viewAngle,
            out Transform target,
            out Vector3 targetPosition)
        {
            target = null;
            targetPosition = default;

            if (observer == null)
                return false;

            if (_enemyTargetSource != null)
            {
                var targets = _enemyTargetSource.Targets;
                var nearestDistance = float.MaxValue;

                for (var index = 0; index < targets.Count; index++)
                {
                    var candidate = targets[index];

                    if (candidate == null || !candidate.gameObject.activeInHierarchy)
                        continue;

                    var squaredDistance = (candidate.position - observer.position).sqrMagnitude;

                    if (squaredDistance >= nearestDistance)
                        continue;

                    if (!CanSeeTarget(candidate, range, viewAngle, out var visiblePosition))
                        continue;

                    nearestDistance = squaredDistance;
                    target = candidate;
                    targetPosition = visiblePosition;
                }

                if (target != null)
                    return true;
            }

            _player ??= _playerProvider.Get<Transform>();

            if (_player == null || !CanSeeTarget(_player, range, viewAngle, out targetPosition))
                return false;

            target = _player;
            return true;
        }

        private bool CanSeeTarget(
            Transform candidate,
            float range,
            float viewAngle,
            out Vector3 targetPosition)
        {
            var layerMask = _config.ViewMask.value | (1 << candidate.gameObject.layer);

            _targetColliders.Clear();
            candidate.GetComponentsInChildren<Collider>(true, _targetColliders);

            for (var index = 0; index < _targetColliders.Count; index++)
            {
                var targetCollider = _targetColliders[index];

                if (targetCollider == null || !targetCollider.enabled || !targetCollider.gameObject.activeInHierarchy)
                    continue;

                layerMask |= 1 << targetCollider.gameObject.layer;
            }

            return _lineOfSight.CheckLineOfSight(
                candidate,
                range,
                viewAngle,
                layerMask,
                out targetPosition);
        }
    }
}
