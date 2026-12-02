using UnityEngine;

namespace SettlersModule
{
    public sealed class SettlerResidentAreaView : MonoBehaviour
    {
        [Header("Points of Interest")]
        [SerializeField] private Transform[] interestPoints;

        [Header("Raid Shelter Points")]
        [SerializeField] private Transform[] shelterPoints;

        [Header("Resident Behaviour")]
        [SerializeField, Min(0f)] private float minimumWaitSeconds = 10f;
        [SerializeField, Min(0f)] private float maximumWaitSeconds = 30f;
        [SerializeField, Min(0.1f)] private float stoppingDistance = 0.3f;
        [SerializeField, Min(0.1f)] private float navMeshSampleRadius = 2f;

        [Header("Animation Parameters")]
        [SerializeField] private string speedParameter = "Speed";
        [SerializeField] private string sittingBoolParameter = "IsSitting";
        [SerializeField, Range(0f, 1f)] private float sittingChance = 0.5f;

        public Transform[] InterestPoints => interestPoints;
        public Transform[] ShelterPoints => shelterPoints;
        public float MinimumWaitSeconds => minimumWaitSeconds;
        public float MaximumWaitSeconds => Mathf.Max(minimumWaitSeconds, maximumWaitSeconds);
        public float StoppingDistance => stoppingDistance;
        public float NavMeshSampleRadius => navMeshSampleRadius;
        public string SpeedParameter => speedParameter;
        public string SittingBoolParameter => sittingBoolParameter;
        public float SittingChance => sittingChance;

        public bool HasShelterPoints
        {
            get
            {
                if (shelterPoints == null)
                    return false;

                for (var i = 0; i < shelterPoints.Length; i++)
                    if (shelterPoints[i] != null)
                        return true;

                return false;
            }
        }

        public Transform GetRandomShelterPoint()
        {
            if (shelterPoints == null || shelterPoints.Length == 0)
                return null;

            var validCount = 0;

            for (var i = 0; i < shelterPoints.Length; i++)
                if (shelterPoints[i] != null)
                    validCount++;

            if (validCount == 0)
                return null;

            var selectedIndex = Random.Range(0, validCount);

            for (var i = 0; i < shelterPoints.Length; i++)
            {
                if (shelterPoints[i] == null)
                    continue;

                if (selectedIndex == 0)
                    return shelterPoints[i];

                selectedIndex--;
            }

            return null;
        }

        public bool HasInterestPoints
        {
            get
            {
                if (interestPoints == null)
                    return false;

                for (var i = 0; i < interestPoints.Length; i++)
                    if (interestPoints[i] != null)
                        return true;

                return false;
            }
        }

        public Transform GetRandomInterestPoint(Transform previousPoint)
        {
            if (interestPoints == null || interestPoints.Length == 0)
                return null;

            var validCount = 0;

            for (var i = 0; i < interestPoints.Length; i++)
                if (interestPoints[i] != null && interestPoints[i] != previousPoint)
                    validCount++;

            if (validCount == 0)
            {
                for (var i = 0; i < interestPoints.Length; i++)
                    if (interestPoints[i] != null)
                        return interestPoints[i];

                return null;
            }

            var selectedIndex = Random.Range(0, validCount);

            for (var i = 0; i < interestPoints.Length; i++)
            {
                var point = interestPoints[i];

                if (point == null || point == previousPoint)
                    continue;

                if (selectedIndex == 0)
                    return point;

                selectedIndex--;
            }

            return null;
        }

        public float GetRandomWaitTime()
        {
            return Random.Range(minimumWaitSeconds, MaximumWaitSeconds);
        }

        public bool ShouldSitAtCurrentPoint()
        {
            return Random.value < sittingChance;
        }

        private void OnValidate()
        {
            minimumWaitSeconds = Mathf.Max(0f, minimumWaitSeconds);
            maximumWaitSeconds = Mathf.Max(minimumWaitSeconds, maximumWaitSeconds);
            stoppingDistance = Mathf.Max(0.1f, stoppingDistance);
            navMeshSampleRadius = Mathf.Max(0.1f, navMeshSampleRadius);
        }

        private void OnDrawGizmos()
        {
            if (interestPoints != null)
            {
                Gizmos.color = new Color(0.2f, 0.85f, 0.65f, 1f);

                for (var i = 0; i < interestPoints.Length; i++)
                {
                    if (interestPoints[i] == null)
                        continue;

                    Gizmos.DrawSphere(interestPoints[i].position, 0.18f);

                    if (interestPoints.Length > 1)
                    {
                        var next = interestPoints[(i + 1) % interestPoints.Length];

                        if (next != null)
                            Gizmos.DrawLine(interestPoints[i].position, next.position);
                    }
                }
            }

            if (shelterPoints == null)
                return;

            Gizmos.color = new Color(1f, 0.72f, 0.15f, 1f);

            for (var i = 0; i < shelterPoints.Length; i++)
            {
                if (shelterPoints[i] == null)
                    continue;

                Gizmos.DrawCube(shelterPoints[i].position, Vector3.one * 0.35f);
            }
        }
    }
}
