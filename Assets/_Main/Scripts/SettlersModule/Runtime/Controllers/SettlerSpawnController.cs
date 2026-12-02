using System;
using System.Collections.Generic;
using SpawnModule;
using UnityEngine;
using UnityEngine.AI;
using Zenject;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace SettlersModule
{
    public sealed class SettlerSpawnController : IInitializable, IDisposable
    {
        private readonly SettlerSpawnConfig _config;
        private readonly LevelSpawnPointsView _spawnPointsView;
        private readonly WorldPlacementService _placementService;
        private readonly LootSpawnValidationConfig _validationConfig;
        private readonly DiContainer _container;
        private readonly List<GameObject> _spawnedSettlers = new();
        private readonly NavMeshPath _path = new();

        public SettlerSpawnController(
            SettlerSpawnConfig config,
            LevelSpawnPointsView spawnPointsView,
            WorldPlacementService placementService,
            LootSpawnValidationConfig validationConfig,
            DiContainer container)
        {
            _config = config;
            _spawnPointsView = spawnPointsView;
            _placementService = placementService;
            _validationConfig = validationConfig;
            _container = container;
        }

        public void Initialize()
        {
            if (_config.SettlerCount <= 0 || Random.Range(0, 100) >= _config.SpawnChance)
                return;

            if (!_placementService.TryProjectToNavMesh(_validationConfig.PlayerSpawnPoint.position, out var playerPosition))
                return;

            var prefabs = new List<SettlerView>(_config.SettlerPrefabs);
            prefabs.RemoveAll(prefab => prefab == null);

            if (prefabs.Count == 0)
                return;

            Physics.SyncTransforms();

            for (var index = 0; index < _config.SettlerCount; index++)
            {
                if (!TryFindPosition(playerPosition, out var position))
                    break;

                var prefab = prefabs[Random.Range(0, prefabs.Count)];
                var rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                var instance = _container.InstantiatePrefab(prefab.gameObject, position, rotation, null);
                _spawnedSettlers.Add(instance);
                Physics.SyncTransforms();
            }
        }

        public void Dispose()
        {
            foreach (var settler in _spawnedSettlers)
            {
                if (settler != null)
                    Object.Destroy(settler);
            }

            _spawnedSettlers.Clear();
        }

        private bool TryFindPosition(Vector3 playerPosition, out Vector3 position)
        {
            var points = _spawnPointsView.SpawnPoints;

            if (points == null || points.Count == 0)
            {
                position = default;
                return false;
            }

            var firstIndex = Random.Range(0, points.Count);

            for (var index = 0; index < points.Count; index++)
            {
                var point = points[(firstIndex + index) % points.Count];

                if (point == null)
                    continue;

                for (var attempt = 0; attempt < _config.PlacementAttemptsPerOrigin; attempt++)
                {
                    if (!_placementService.TryFindPlacement(
                            point.Position,
                            _config.SearchRadius,
                            _config.ClearanceRadius,
                            _config.ClearanceHeight,
                            _config.MinimumPlayerDistance,
                            out var candidate))
                        continue;

                    if (!IsPositionAvailable(candidate) || !IsReachable(playerPosition, candidate))
                        continue;

                    position = candidate;
                    return true;
                }
            }

            position = default;
            return false;
        }

        private bool IsPositionAvailable(Vector3 position)
        {
            var playerOffset = position - _validationConfig.PlayerSpawnPoint.position;
            playerOffset.y = 0f;

            if (playerOffset.sqrMagnitude < _config.MinimumPlayerDistance * _config.MinimumPlayerDistance)
                return false;

            var radius = _config.ClearanceRadius;
            var clearanceOrigin = position + Vector3.up * Mathf.Max(_validationConfig.FloorOffset, 0.05f);
            var bottom = clearanceOrigin + Vector3.up * radius;
            var top = clearanceOrigin + Vector3.up * (_config.ClearanceHeight - radius);

            if (Physics.CheckCapsule(bottom, top, radius, _validationConfig.ObstacleLayer, QueryTriggerInteraction.Ignore))
                return false;

            foreach (var settler in _spawnedSettlers)
            {
                if (settler == null)
                    continue;

                var offset = settler.transform.position - position;
                offset.y = 0f;

                if (offset.sqrMagnitude < _config.MinimumSettlerSpacing * _config.MinimumSettlerSpacing)
                    return false;
            }

            return true;
        }

        private bool IsReachable(Vector3 playerPosition, Vector3 position) =>
            NavMesh.CalculatePath(playerPosition, position, NavMesh.AllAreas, _path) &&
            _path.status == NavMeshPathStatus.PathComplete;
    }
}
