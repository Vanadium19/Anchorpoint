using System.Collections.Generic;
using ComponentsModule;
using BaseModule;
using NpcBaseModule;
using UnityEngine;
using UnityEngine.AI;
using Zenject;
using Object = UnityEngine.Object;

namespace SettlersModule
{
    public sealed class SettlerResidentService : ISettlerRaidShelterService
    {
        public const string SpawnPointId = "SettlerResidentSpawnPoint";

        private readonly DiContainer _container;
        private readonly SettlerSpawnConfig _config;
        private readonly IBaseLevelService _baseLevelService;
        private readonly Transform _spawnPoint;
        private readonly SettlerResidentAreaView _residentArea;
        private readonly List<SettlerResidentRecord> _residents = new();
        private readonly List<GameObject> _spawnedObjects = new();

        public SettlerResidentService(
            DiContainer container,
            SettlerSpawnConfig config,
            IBaseLevelService baseLevelService,
            [Inject(Id = SpawnPointId)] Transform spawnPoint,
            [InjectOptional] SettlerResidentAreaView residentArea = null)
        {
            _container = container;
            _config = config;
            _baseLevelService = baseLevelService;
            _spawnPoint = spawnPoint;
            _residentArea = residentArea;
        }

        public void SetRaidShelterState(bool isSheltering)
        {
            foreach (var resident in _spawnedObjects)
            {
                if (resident == null)
                    continue;

                var view = resident.GetComponent<SettlerView>();

                if (view == null)
                    continue;

                if (isSheltering)
                    view.BeginRaidShelter();
                else
                    view.EndRaidShelter();
            }

            // Legacy base NPCs use FriendlyNpcController rather than SettlerController.
            // Include them in the same shelter command so the whole camp reacts to a raid.
            var friendlyNpcs = Object.FindObjectsByType<FriendlyNpcView>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            var shelterPoints = _residentArea != null ? _residentArea.ShelterPoints : null;
            var sampleRadius = _residentArea != null ? _residentArea.NavMeshSampleRadius : 2f;
            var stoppingDistance = _residentArea != null ? _residentArea.StoppingDistance : 0.3f;

            foreach (var friendlyNpc in friendlyNpcs)
            {
                if (friendlyNpc == null)
                    continue;

                if (isSheltering)
                    friendlyNpc.BeginRaidShelter(shelterPoints, sampleRadius, stoppingDistance);
                else
                    friendlyNpc.EndRaidShelter();
            }
        }

        public string CreateMemento()
        {
            return JsonUtility.ToJson(new SettlerRosterMemento
            {
                Residents = new List<SettlerResidentRecord>(_residents)
            });
        }

        public void RestoreMemento(string data)
        {
            ClearSpawnedResidents();
            _residents.Clear();

            if (string.IsNullOrWhiteSpace(data))
                return;

            var memento = JsonUtility.FromJson<SettlerRosterMemento>(data);
            if (memento?.Residents == null || memento.Residents.Count == 0)
                return;

            var residentLimit = _config.GetMaxResidentsForLevel(_baseLevelService.CurrentLevel);

            foreach (var record in memento.Residents)
            {
                if (_residents.Count >= residentLimit)
                {
                    Debug.LogWarning(
                        $"Settlers: base level {_baseLevelService.CurrentLevel} allows only {residentLimit} residents. Remaining saved residents were not spawned.");
                    break;
                }

                if (record == null || string.IsNullOrWhiteSpace(record.SettlerId))
                    continue;

                var prefab = FindPrefab(record.SettlerId);
                if (prefab == null)
                {
                    Debug.LogError($"Settlers: prefab with SettlerId '{record.SettlerId}' was not found in SettlerSpawnConfig.");
                    continue;
                }

                var position = GetSpawnPosition(_residents.Count);
                var rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                var instance = _container.InstantiatePrefab(prefab.gameObject, position, rotation, null);
                var view = instance.GetComponent<SettlerView>();

                if (view == null)
                {
                    Debug.LogError($"Settlers: prefab '{prefab.name}' does not contain SettlerView on its root object.");
                    Object.Destroy(instance);
                    continue;
                }

                view.SetDisplayNameOverride(record.DisplayName);
                view.MarkAsResident(_residentArea);

                _spawnedObjects.Add(instance);
                _residents.Add(new SettlerResidentRecord
                {
                    SettlerId = record.SettlerId,
                    DisplayName = string.IsNullOrWhiteSpace(record.DisplayName)
                        ? prefab.DisplayName
                        : record.DisplayName
                });
            }
        }

        private SettlerView FindPrefab(string settlerId)
        {
            foreach (var prefab in _config.SettlerPrefabs)
            {
                if (prefab != null && prefab.Settings != null &&
                    prefab.Settings.SettlerId == settlerId)
                    return prefab;
            }

            return null;
        }

        private Vector3 GetSpawnPosition(int index)
        {
            var center = _spawnPoint != null ? _spawnPoint.position : Vector3.zero;
            var goldenAngle = 2.39996323f;

            for (var attempt = 0; attempt < 20; attempt++)
            {
                var currentIndex = index + attempt;
                var angle = currentIndex * goldenAngle;
                var radius = currentIndex == 0
                    ? 0f
                    : Mathf.Min(_config.ResidentSpawnRadius, 1.25f * Mathf.Sqrt(currentIndex));

                var candidate = center + new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);

                if (NavMesh.SamplePosition(candidate, out var hit, _config.ResidentSpawnRadius, NavMesh.AllAreas))
                    return hit.position;
            }

            Debug.LogWarning("Settlers: no NavMesh position found near resident spawn point. Using the spawn point position.");
            return center;
        }

        private void ClearSpawnedResidents()
        {
            foreach (var resident in _spawnedObjects)
            {
                if (resident != null)
                    Object.Destroy(resident);
            }

            _spawnedObjects.Clear();
        }
    }
}
