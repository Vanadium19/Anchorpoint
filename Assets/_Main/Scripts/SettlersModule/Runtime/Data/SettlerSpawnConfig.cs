using System.Collections.Generic;
using UnityEngine;

namespace SettlersModule
{
    [CreateAssetMenu(fileName = "SettlerSpawnConfig", menuName = "Game/Configs/Settlers/Spawn")]
    public sealed class SettlerSpawnConfig : ScriptableObject
    {
        [Header("Spawn")]
        [SerializeField, Range(0, 100)] private int spawnChance = 30;
        [SerializeField, Min(0)] private int settlerCount = 1;
        [SerializeField] private List<SettlerView> settlerPrefabs = new();

        [Header("Placement")]
        [SerializeField, Min(0.1f)] private float searchRadius = 10f;
        [SerializeField, Min(0f)] private float minimumPlayerDistance = 10f;
        [SerializeField, Min(0.1f)] private float clearanceRadius = 0.5f;
        [SerializeField, Min(0.2f)] private float clearanceHeight = 2f;
        [SerializeField, Min(0.1f)] private float minimumSettlerSpacing = 1.5f;
        [SerializeField, Min(1)] private int placementAttemptsPerOrigin = 4;

        [Header("Companions")]
        [SerializeField, Min(0.5f)] private float followDistance = 3f;
        [SerializeField, Min(1f)] private float catchUpDistance = 25f;
        [SerializeField, Min(1)] private int maxCompanions = 2;
        [SerializeField, Min(1f)] private float catchUpSpeedMultiplier = 2f;
        [SerializeField, Min(1f)] private float teleportSearchRadius = 9f;

        [Header("Residents")]
        [SerializeField] private int[] residentLimitsByBaseLevel = { 3, 5, 7 };
        [SerializeField, Min(0.5f)] private float residentSpawnRadius = 2f;

        public int SpawnChance => spawnChance;
        public int SettlerCount => settlerCount;
        public IReadOnlyList<SettlerView> SettlerPrefabs => settlerPrefabs;
        public float SearchRadius => searchRadius;
        public float MinimumPlayerDistance => minimumPlayerDistance;
        public float ClearanceRadius => clearanceRadius;
        public float ClearanceHeight => Mathf.Max(clearanceHeight, clearanceRadius * 2f);
        public float MinimumSettlerSpacing => minimumSettlerSpacing;
        public int PlacementAttemptsPerOrigin => placementAttemptsPerOrigin;

        public float FollowDistance => followDistance;
        public float CatchUpDistance => Mathf.Max(catchUpDistance, followDistance + 1f);
        public int MaxCompanions => maxCompanions;
        public float CatchUpSpeedMultiplier => catchUpSpeedMultiplier;
        public float TeleportSearchRadius => teleportSearchRadius;

        public float ResidentSpawnRadius => residentSpawnRadius;

        public int GetMaxResidentsForLevel(int level)
        {
            if (residentLimitsByBaseLevel == null || residentLimitsByBaseLevel.Length == 0)
                return 3;

            var index = Mathf.Clamp(level - 1, 0, residentLimitsByBaseLevel.Length - 1);
            return Mathf.Max(0, residentLimitsByBaseLevel[index]);
        }

        private void OnValidate()
        {
            spawnChance = Mathf.Clamp(spawnChance, 0, 100);
            settlerCount = Mathf.Max(0, settlerCount);
            followDistance = Mathf.Max(0.5f, followDistance);
            catchUpDistance = Mathf.Max(followDistance + 1f, catchUpDistance);
            maxCompanions = Mathf.Max(1, maxCompanions);
            catchUpSpeedMultiplier = Mathf.Max(1f, catchUpSpeedMultiplier);
            teleportSearchRadius = Mathf.Max(1f, teleportSearchRadius);
            residentSpawnRadius = Mathf.Max(0.5f, residentSpawnRadius);

            if (residentLimitsByBaseLevel == null || residentLimitsByBaseLevel.Length == 0)
                residentLimitsByBaseLevel = new[] { 3, 5, 7 };
        }
    }
}
