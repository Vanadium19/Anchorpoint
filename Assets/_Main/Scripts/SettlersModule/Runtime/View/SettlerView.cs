using ComponentsModule;
using NpcBaseModule;
using UnityEngine;
using UnityEngine.AI;

namespace SettlersModule
{
    [RequireComponent(typeof(Entity))]
    public sealed class SettlerView : MonoBehaviour, IInteractable
    {
        [SerializeField] private SettlerSettings settings = new();
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Transform headPoint;
        [SerializeField] private NpcDialoguePresenter dialoguePresenter;
        [SerializeField] private Animator animator;

        private SettlerController _controller;
        private string _displayNameOverride;

        public Transform Transform => transform;
        public Transform HeadPoint => headPoint;
        public NavMeshAgent Agent => agent;
        public Animator Animator => animator;
        public NpcDialoguePresenter DialoguePresenter => dialoguePresenter;
        public SettlerSettings Settings => settings;
        public string DisplayName => !string.IsNullOrWhiteSpace(_displayNameOverride)
            ? _displayNameOverride
            : settings != null ? settings.DisplayName : string.Empty;
        public string HintKey => InteractionHintKeys.Talk;
        public bool IsSheltered => _controller != null && _controller.IsSheltered;

        private void Awake()
        {
            CacheReferences();
        }

        private void OnValidate()
        {
            CacheReferences();
        }

        public void SetController(SettlerController controller) => _controller = controller;

        public void SetDisplayNameOverride(string displayName)
        {
            _displayNameOverride = displayName;
        }

        public void MarkAsResident(SettlerResidentAreaView residentArea)
        {
            _controller?.MarkAsResident(residentArea);
        }

        public void BeginRaidShelter()
        {
            _controller?.BeginRaidShelter();
        }

        public void EndRaidShelter()
        {
            _controller?.EndRaidShelter();
        }

        public bool CanInteract(Transform interactor)
        {
            if (interactor == null || settings == null || _controller == null || _controller.IsSheltered)
                return false;

            if (!_controller.IsResident && _controller.IsRecruited)
                return false;

            var interactorPosition = interactor.position;
            var settlerPosition = transform.position;

            interactorPosition.y = 0f;
            settlerPosition.y = 0f;

            return Vector3.Distance(interactorPosition, settlerPosition) <= settings.InteractionRadius;
        }

        public void Interact(Transform interactor) => _controller?.OnInteract(interactor);

        public bool TryPrepareAgent()
        {
            if (agent == null)
                return false;

            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
                return true;
            }

            if (!NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas))
                return false;

            transform.position = hit.position;
            agent.enabled = true;

            if (!agent.isOnNavMesh && !agent.Warp(hit.position))
            {
                agent.enabled = false;
                return false;
            }

            agent.isStopped = true;
            agent.ResetPath();
            return true;
        }

        public void BeginFollowing(float stoppingDistance)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh)
                return;

            agent.stoppingDistance = stoppingDistance;
            agent.isStopped = false;
        }

        public void StopFollowing()
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh)
                return;

            agent.isStopped = true;
            agent.ResetPath();
        }

        public void SetAgentSpeed(float speed)
        {
            if (agent != null)
                agent.speed = speed;
        }

        public void UpdateMovementAnimation()
        {
            if (animator == null || agent == null || !agent.enabled)
                return;

            SetFloatIfPresent(animator, Animator.StringToHash("Speed"), agent.velocity.magnitude);
        }

        public void SetResidentAnimation(string speedParameter, string sittingParameter, bool isSitting)
        {
            if (animator == null)
                return;

            if (!string.IsNullOrWhiteSpace(speedParameter) &&
                HasParameter(animator, speedParameter, AnimatorControllerParameterType.Float))
            {
                var speed = agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
                animator.SetFloat(speedParameter, speed);
            }

            if (!string.IsNullOrWhiteSpace(sittingParameter) &&
                HasParameter(animator, sittingParameter, AnimatorControllerParameterType.Bool))
            {
                animator.SetBool(sittingParameter, isSitting);
            }
        }

        public void StopResidentAnimation(string speedParameter, string sittingParameter)
        {
            if (animator == null)
                return;

            if (!string.IsNullOrWhiteSpace(speedParameter) &&
                HasParameter(animator, speedParameter, AnimatorControllerParameterType.Float))
            {
                animator.SetFloat(speedParameter, 0f);
            }

            if (!string.IsNullOrWhiteSpace(sittingParameter) &&
                HasParameter(animator, sittingParameter, AnimatorControllerParameterType.Bool))
            {
                animator.SetBool(sittingParameter, false);
            }
        }

        private static void SetFloatIfPresent(Animator targetAnimator, int parameterHash, float value)
        {
            var parameters = targetAnimator.parameters;

            for (var i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash != parameterHash ||
                    parameters[i].type != AnimatorControllerParameterType.Float)
                    continue;

                targetAnimator.SetFloat(parameterHash, value);
                return;
            }
        }

        private static bool HasParameter(
            Animator targetAnimator,
            string parameterName,
            AnimatorControllerParameterType parameterType)
        {
            var parameters = targetAnimator.parameters;

            for (var i = 0; i < parameters.Length; i++)
                if (parameters[i].name == parameterName && parameters[i].type == parameterType)
                    return true;

            return false;
        }

        private void CacheReferences()
        {
            agent ??= GetComponent<NavMeshAgent>();
            animator ??= GetComponentInChildren<Animator>(true);
            dialoguePresenter ??= GetComponentInChildren<NpcDialoguePresenter>(true);

            if (headPoint == null)
            {
                var headTransform = transform.Find("HeadPoint");

                if (headTransform != null)
                    headPoint = headTransform;
            }
        }
    }
}
