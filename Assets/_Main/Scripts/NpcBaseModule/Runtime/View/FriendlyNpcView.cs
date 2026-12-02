using ComponentsModule;
using UnityEngine;
using UnityEngine.AI;

namespace NpcBaseModule
{
    public sealed class FriendlyNpcView : MonoBehaviour, IInteractable
    {
        [SerializeField] private FriendlyNpcSettings settings;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Transform headPoint;
        [SerializeField] private NpcWorldTextView worldText;
        [SerializeField] private NpcDialoguePresenter dialoguePresenter;
        [SerializeField] private Animator animator;

        private FriendlyNpcController _controller;

        public Transform Transform => transform;
        public float InteractionRadius => settings.InteractionRadius;

        public FriendlyNpcSettings Settings => settings;
        public NavMeshAgent Agent => agent;
        public Transform HeadPoint => headPoint;
        public NpcWorldTextView WorldText => worldText;
        public Animator Animator => animator;
        public NpcDialoguePresenter DialoguePresenter => dialoguePresenter;

        public string DisplayName => settings != null ? settings.NpcName : string.Empty;

        public string HintKey => InteractionHintKeys.Talk;
        public bool IsSheltering => _controller != null && _controller.IsSheltering;

        private void Awake()
        {
            agent ??= GetComponent<NavMeshAgent>();
            worldText ??= GetComponentInChildren<NpcWorldTextView>(true);
            animator ??= GetComponentInChildren<Animator>(true);
        }

        public void SetController(FriendlyNpcController controller) => _controller = controller;

        public void BeginRaidShelter(Transform[] shelterPoints, float sampleRadius, float stoppingDistance)
        {
            _controller?.BeginRaidShelter(shelterPoints, sampleRadius, stoppingDistance);
        }

        public void EndRaidShelter()
        {
            _controller?.EndRaidShelter();
        }

        public bool CanInteract(Transform interactor)
        {
            if (interactor == null || IsSheltering)
                return false;

            Vector3 interactorPosition = interactor.position;
            Vector3 npcPosition = transform.position;

            interactorPosition.y = 0f;
            npcPosition.y = 0f;

            float distance = Vector3.Distance(interactorPosition, npcPosition);
            return distance <= settings.InteractionRadius;
        }

        public void Interact(Transform interactor) => _controller?.OnInteract(interactor);
    }
}
