using System;
using System.Collections.Generic;
using ComponentsModule;
using InventoryModule;
using PlayerModule;
using UnityEngine;
using UnityEngine.AI;
using Zenject;

namespace SettlersModule
{
    public sealed class SettlerController : IInitializable, ITickable, IDisposable
    {
        private enum DialogueState
        {
            Greeting,
            InsufficientResources,
            Accepted,
            Resident
        }

        private const float DestinationUpdateThreshold = 1f;
        private const float FollowDistanceTolerance = 0.25f;
        private const int TeleportCandidateCount = 24;
        private const float MinRemainingDistance = 0.1f;
        private const float DeathNotificationDuration = 3f;

        private readonly SettlerView _view;
        private readonly IInventoryManager _inventoryManager;
        private readonly PlayerProvider _playerProvider;
        private readonly SettlerPartyService _partyService;
        private readonly SettlerSpawnConfig _spawnConfig;
        private readonly SettlerHealthComponent _health;
        private readonly IPlayerNotificationService _notificationService;

        private Transform _interactor;
        private Transform _player;
        private IHealthComponent _playerHealth;
        private DialogueState _dialogueState;
        private bool _isDialogueOpen;
        private bool _isRecruited;
        private bool _isResident;
        private float _baseAgentSpeed;

        private SettlerResidentAreaView _residentArea;
        private Transform _currentInterestPoint;
        private bool _hasResidentDestination;
        private float _residentWaitTimer;
        private bool _residentIsSitting;
        private bool _isSheltered;
        private bool _hasShelterDestination;

        private IReadOnlyList<string> _greetingOptions;
        private IReadOnlyList<string> _continueOptions;

        public bool IsRecruited => _isRecruited || _isResident;
        public bool IsResident => _isResident;
        public bool IsAlive => _health.IsAlive;
        public bool IsSheltered => _isSheltered;
        public Transform Transform => _view.Transform;
        public string SettlerId => _view.Settings != null ? _view.Settings.SettlerId : string.Empty;
        public string DisplayName => _view.DisplayName;
        public bool CanBeEvacuated => _isRecruited && !_isResident && _view != null && _view.gameObject.activeInHierarchy;

        public SettlerController(
            SettlerView view,
            IInventoryManager inventoryManager,
            PlayerProvider playerProvider,
            SettlerPartyService partyService,
            SettlerSpawnConfig spawnConfig,
            SettlerHealthComponent health,
            [InjectOptional] IPlayerNotificationService notificationService = null)
        {
            _view = view;
            _inventoryManager = inventoryManager;
            _playerProvider = playerProvider;
            _partyService = partyService;
            _spawnConfig = spawnConfig;
            _health = health;
            _notificationService = notificationService;
        }

        public void Initialize()
        {
            _view.SetController(this);
            _health.SetDamageEnabled(false);
            _health.Died += OnSettlerDied;

            _playerProvider.TryGet(out _player);
            if (_player == null)
                _player = _playerProvider.Get<Transform>();

            if (_view.Agent != null)
                _baseAgentSpeed = _view.Agent.speed;

            _greetingOptions = new[]
            {
                _view.Settings.InvitationOption,
                _view.Settings.LeaveOption
            };

            _continueOptions = new[] { _view.Settings.ContinueOption };
            _view.DialoguePresenter?.Close();
        }

        public void MarkAsResident(SettlerResidentAreaView residentArea)
        {
            _isResident = true;
            _isRecruited = false;
            _health.SetDamageEnabled(false);
            _residentArea = residentArea;

            _partyService.Unregister(this);
            CloseDialogue();

            if (!_view.TryPrepareAgent())
            {
                Debug.LogWarning($"Settlers: resident '{DisplayName}' could not activate its NavMeshAgent.");
                return;
            }

            if (_residentArea == null || !_residentArea.HasInterestPoints)
            {
                _view.StopFollowing();
                Debug.LogWarning($"Settlers: resident area or interest points are not assigned for '{DisplayName}'.");
                return;
            }

            _view.Agent.speed = _baseAgentSpeed;
            _view.Agent.stoppingDistance = _residentArea.StoppingDistance;
            _view.Agent.isStopped = true;
            _hasResidentDestination = false;
            _residentWaitTimer = 0f;
            _residentIsSitting = false;
            _isSheltered = false;
            _hasShelterDestination = false;
            _view.SetResidentAnimation(
                _residentArea.SpeedParameter,
                _residentArea.SittingBoolParameter,
                false);
        }

        public void BeginRaidShelter()
        {
            if (!_isResident || _isSheltered)
                return;

            _isSheltered = true;
            CloseDialogue();

            _hasResidentDestination = false;
            _residentWaitTimer = 0f;
            _residentIsSitting = false;
            _hasShelterDestination = false;

            var agent = _view.Agent;

            if (agent == null || !agent.enabled || !agent.isOnNavMesh)
                return;

            agent.isStopped = true;
            agent.ResetPath();

            if (_residentArea == null || !_residentArea.HasShelterPoints)
            {
                Debug.LogWarning(
                    $"Settlers: no raid shelter points are assigned for '{DisplayName}'. The resident will stay where it is.");
                _view.StopResidentAnimation(
                    _residentArea != null ? _residentArea.SpeedParameter : "Speed",
                    _residentArea != null ? _residentArea.SittingBoolParameter : "IsSitting");
                return;
            }

            var shelterPoint = _residentArea.GetRandomShelterPoint();

            if (shelterPoint == null ||
                !NavMesh.SamplePosition(
                    shelterPoint.position,
                    out var hit,
                    _residentArea.NavMeshSampleRadius,
                    agent.areaMask))
            {
                Debug.LogWarning(
                    $"Settlers: no reachable NavMesh position was found for the raid shelter of '{DisplayName}'.");
                _view.StopResidentAnimation(
                    _residentArea.SpeedParameter,
                    _residentArea.SittingBoolParameter);
                return;
            }

            agent.isStopped = false;
            agent.stoppingDistance = _residentArea.StoppingDistance;

            if (!agent.SetDestination(hit.position))
            {
                agent.isStopped = true;
                Debug.LogWarning($"Settlers: '{DisplayName}' could not path to its raid shelter.");
                _view.StopResidentAnimation(
                    _residentArea.SpeedParameter,
                    _residentArea.SittingBoolParameter);
                return;
            }

            _hasShelterDestination = true;
            _view.SetResidentAnimation(
                _residentArea.SpeedParameter,
                _residentArea.SittingBoolParameter,
                false);
        }

        public void EndRaidShelter()
        {
            if (!_isResident || !_isSheltered)
                return;

            _isSheltered = false;
            _hasShelterDestination = false;
            _hasResidentDestination = false;
            _residentWaitTimer = 0f;
            _residentIsSitting = false;

            var agent = _view.Agent;

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            if (_residentArea != null)
            {
                _view.SetResidentAnimation(
                    _residentArea.SpeedParameter,
                    _residentArea.SittingBoolParameter,
                    false);
            }
        }

        public void OnInteract(Transform interactor)
        {
            if (interactor == null || _isDialogueOpen || _isSheltered)
                return;

            if (_view.DialoguePresenter == null)
                return;

            if (_isResident)
            {
                BeginResidentDialogue(interactor);
                return;
            }

            if (_isRecruited)
                return;

            _interactor = interactor;
            _isDialogueOpen = true;
            _dialogueState = DialogueState.Greeting;

            _view.DialoguePresenter.Begin(_view.Transform, _view.HeadPoint, OnAnswerSelected);
            RenderGreeting();
        }

        public void Tick()
        {
            if (_isResident && _isSheltered)
            {
                TickRaidShelter();
                return;
            }

            if (_isDialogueOpen)
                TickDialogue();

            if (_isRecruited && !_isResident)
                TickFollowing();
            else if (_isResident && !_isDialogueOpen)
                TickResident();
        }

        private void TickRaidShelter()
        {
            var agent = _view.Agent;

            if (agent == null || !agent.enabled || !agent.isOnNavMesh)
                return;

            if (_hasShelterDestination)
            {
                if (agent.pathPending)
                {
                    _view.SetResidentAnimation(
                        _residentArea.SpeedParameter,
                        _residentArea.SittingBoolParameter,
                        false);
                    return;
                }

                var stoppingDistance = Mathf.Max(agent.stoppingDistance, MinRemainingDistance);

                if (!agent.hasPath || agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                    agent.remainingDistance <= stoppingDistance)
                {
                    _hasShelterDestination = false;
                    agent.isStopped = true;
                    agent.ResetPath();
                }
            }

            _view.SetResidentAnimation(
                _residentArea != null ? _residentArea.SpeedParameter : "Speed",
                _residentArea != null ? _residentArea.SittingBoolParameter : "IsSitting",
                false);
        }

        public void Dispose()
        {
            _health.Died -= OnSettlerDied;

            if (_playerHealth != null)
                _playerHealth.Died -= OnPlayerDied;

            _partyService.Unregister(this);
            CloseDialogue();
        }

        private void BeginResidentDialogue(Transform interactor)
        {
            _interactor = interactor;
            _isDialogueOpen = true;
            _dialogueState = DialogueState.Resident;

            if (_view.Agent != null && _view.Agent.enabled && _view.Agent.isOnNavMesh)
                _view.StopFollowing();

            _view.StopResidentAnimation(
                _residentArea != null ? _residentArea.SpeedParameter : "Speed",
                _residentArea != null ? _residentArea.SittingBoolParameter : "IsSitting");

            _view.DialoguePresenter.Begin(_view.Transform, _view.HeadPoint, OnAnswerSelected);
            _view.DialoguePresenter.RenderOptions(
                _view.DisplayName,
                _view.Settings.GetRandomResidentDialogue(),
                _continueOptions);
        }

        private void TickDialogue()
        {
            if (_interactor == null)
            {
                CloseDialogue();
                return;
            }

            if (Vector3.Distance(_interactor.position, _view.Transform.position) > _view.Settings.ExitRadius)
            {
                CloseDialogue();
                return;
            }

            FaceTarget(_interactor.position);
        }

        private void TickResident()
        {
            var agent = _view.Agent;

            if (_residentArea == null || !_residentArea.HasInterestPoints ||
                agent == null || !agent.enabled || !agent.isOnNavMesh)
                return;

            if (!_hasResidentDestination)
            {
                if (_residentWaitTimer > 0f)
                {
                    _residentWaitTimer -= Time.deltaTime;
                    _view.SetResidentAnimation(
                        _residentArea.SpeedParameter,
                        _residentArea.SittingBoolParameter,
                        _residentIsSitting);
                    return;
                }

                TrySetNextInterestPoint();
                return;
            }

            if (agent.pathPending)
            {
                _view.UpdateMovementAnimation();
                return;
            }

            var stoppingDistance = Mathf.Max(agent.stoppingDistance, MinRemainingDistance);

            if (!agent.hasPath || agent.remainingDistance <= stoppingDistance)
            {
                _hasResidentDestination = false;
                _residentWaitTimer = _residentArea.GetRandomWaitTime();
                _residentIsSitting = _residentArea.ShouldSitAtCurrentPoint();
                agent.isStopped = true;
                agent.ResetPath();

                _view.SetResidentAnimation(
                    _residentArea.SpeedParameter,
                    _residentArea.SittingBoolParameter,
                    _residentIsSitting);
                return;
            }

            _view.SetResidentAnimation(
                _residentArea.SpeedParameter,
                _residentArea.SittingBoolParameter,
                false);
        }

        private void TrySetNextInterestPoint()
        {
            var agent = _view.Agent;
            var point = _residentArea.GetRandomInterestPoint(_currentInterestPoint);

            if (point == null)
            {
                _residentWaitTimer = 1f;
                return;
            }

            if (!NavMesh.SamplePosition(
                    point.position,
                    out var hit,
                    _residentArea.NavMeshSampleRadius,
                    agent.areaMask))
            {
                _residentWaitTimer = 1f;
                return;
            }

            agent.isStopped = false;
            agent.stoppingDistance = _residentArea.StoppingDistance;

            if (!agent.SetDestination(hit.position))
            {
                agent.isStopped = true;
                _residentWaitTimer = 1f;
                return;
            }

            _currentInterestPoint = point;
            _hasResidentDestination = true;
            _residentIsSitting = false;
        }

        private void TickFollowing()
        {
            var agent = _view.Agent;

            if (_player == null || agent == null || !agent.enabled || !agent.isOnNavMesh)
                return;

            var distance = GetHorizontalDistance(_view.Transform.position, _player.position);

            if (distance >= _spawnConfig.CatchUpDistance && TryTeleportOutsideCamera())
                distance = GetHorizontalDistance(_view.Transform.position, _player.position);

            if (distance <= _spawnConfig.FollowDistance + FollowDistanceTolerance)
            {
                _view.StopFollowing();
                _view.SetAgentSpeed(_baseAgentSpeed);
                _view.UpdateMovementAnimation();
                return;
            }

            var speedMultiplier = distance > _spawnConfig.FollowDistance * 2f
                ? _spawnConfig.CatchUpSpeedMultiplier
                : 1f;

            _view.SetAgentSpeed(_baseAgentSpeed * speedMultiplier);
            agent.isStopped = false;
            agent.stoppingDistance = _spawnConfig.FollowDistance;

            if (!NavMesh.SamplePosition(_player.position, out var playerNavMeshHit, 2f, agent.areaMask))
            {
                _view.UpdateMovementAnimation();
                return;
            }

            var destination = playerNavMeshHit.position;

            if (!agent.hasPath ||
                (agent.destination - destination).sqrMagnitude >= DestinationUpdateThreshold * DestinationUpdateThreshold)
            {
                agent.SetDestination(destination);
            }

            _view.UpdateMovementAnimation();
        }

        private bool TryTeleportOutsideCamera()
        {
            var agent = _view.Agent;
            if (agent == null || !agent.enabled || !agent.isOnNavMesh || _player == null)
                return false;

            var camera = Camera.main;
            var goldenAngle = 2.39996323f;

            for (var index = 0; index < TeleportCandidateCount; index++)
            {
                var angle = index * goldenAngle;
                var radius = Mathf.Lerp(
                    _spawnConfig.FollowDistance + 2f,
                    _spawnConfig.TeleportSearchRadius,
                    index / (float)TeleportCandidateCount);

                var offset = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                var candidate = _player.position + offset;

                if (!NavMesh.SamplePosition(candidate, out var hit, 2f, agent.areaMask))
                    continue;

                if (GetHorizontalDistance(hit.position, _player.position) <= _spawnConfig.FollowDistance + 1f)
                    continue;

                if (camera != null && IsInsideCameraView(camera, hit.position))
                    continue;

                agent.isStopped = true;
                agent.ResetPath();

                if (!agent.Warp(hit.position))
                    continue;

                agent.isStopped = false;
                agent.SetDestination(_player.position);
                return true;
            }

            return false;
        }

        private static bool IsInsideCameraView(Camera camera, Vector3 worldPosition)
        {
            var viewportPosition = camera.WorldToViewportPoint(worldPosition);

            return viewportPosition.z > 0f &&
                   viewportPosition.x >= 0f && viewportPosition.x <= 1f &&
                   viewportPosition.y >= 0f && viewportPosition.y <= 1f;
        }

        private void OnAnswerSelected(int answerIndex)
        {
            switch (_dialogueState)
            {
                case DialogueState.Greeting:
                    HandleGreetingAnswer(answerIndex);
                    return;

                case DialogueState.InsufficientResources:
                    RenderGreeting();
                    _dialogueState = DialogueState.Greeting;
                    return;

                case DialogueState.Accepted:
                case DialogueState.Resident:
                    CloseDialogue();
                    return;
            }
        }

        private void HandleGreetingAnswer(int answerIndex)
        {
            if (answerIndex == 1)
            {
                CloseDialogue();
                return;
            }

            if (answerIndex != 0)
                return;

            if (_partyService.CompanionCount >= _partyService.MaxCompanions)
            {
                ShowMessage(_view.Settings.PartyFullMessage);
                return;
            }

            if (!_view.TryPrepareAgent())
            {
                ShowMessage(_view.Settings.FollowUnavailableMessage);
                return;
            }

            if (!_partyService.TryRegister(this))
            {
                ShowMessage(_view.Settings.PartyFullMessage);
                return;
            }

            if (_view.Settings.RequiresPayment && !TryPayRecruitmentCost())
            {
                _partyService.Unregister(this);
                ShowInsufficientResources();
                return;
            }

            _isRecruited = true;
            _health.SetDamageEnabled(true);
            _dialogueState = DialogueState.Accepted;
            _view.BeginFollowing(_spawnConfig.FollowDistance);

            if (_playerProvider.TryGet<IHealthComponent>(out _playerHealth))
                _playerHealth.Died += OnPlayerDied;

            _view.DialoguePresenter.RenderOptions(
                _view.Settings.DisplayName,
                _view.Settings.Acceptance,
                _continueOptions);
        }

        private bool TryPayRecruitmentCost()
        {
            var paymentItem = _view.Settings.PaymentItem;
            var paymentCount = _view.Settings.PaymentCount;

            if (paymentItem == null || paymentCount <= 0)
                return false;

            if (_inventoryManager.GetItemCount(paymentItem) < paymentCount)
                return false;

            return _inventoryManager.TryRemoveItems(paymentItem, paymentCount);
        }

        private void RenderGreeting()
        {
            _view.DialoguePresenter.RenderOptions(
                _view.Settings.DisplayName,
                _view.Settings.Greeting,
                _greetingOptions);
        }

        private void ShowInsufficientResources()
        {
            _dialogueState = DialogueState.InsufficientResources;
            ShowMessage(_view.Settings.Refusal);
        }

        private void ShowMessage(string message)
        {
            _dialogueState = DialogueState.InsufficientResources;

            _view.DialoguePresenter.RenderOptions(
                _view.Settings.DisplayName,
                message,
                _continueOptions);
        }

        private void OnPlayerDied()
        {
            _partyService.Unregister(this);
            _isRecruited = false;
            _health.SetDamageEnabled(false);

            if (_playerHealth != null)
                _playerHealth.Died -= OnPlayerDied;

            _view.StopFollowing();
            UnityEngine.Object.Destroy(_view.gameObject);
        }

        private void OnSettlerDied()
        {
            var wasCompanion = _isRecruited && !_isResident;

            _partyService.Unregister(this);
            _isRecruited = false;
            _health.SetDamageEnabled(false);

            if (_playerHealth != null)
            {
                _playerHealth.Died -= OnPlayerDied;
                _playerHealth = null;
            }

            if (wasCompanion)
                _notificationService?.ShowMessage($"{DisplayName} погиб", DeathNotificationDuration);

            _view.StopFollowing();
            UnityEngine.Object.Destroy(_view.gameObject);
        }

        private void CloseDialogue()
        {
            _isDialogueOpen = false;
            _interactor = null;
            _view.DialoguePresenter?.Close();

            if (_isResident && _residentArea != null)
            {
                _residentWaitTimer = 0f;
                _hasResidentDestination = false;
            }
        }

        private void FaceTarget(Vector3 targetPosition)
        {
            var selfPosition = _view.Transform.position;
            var direction = targetPosition - selfPosition;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            var targetYaw = Quaternion.LookRotation(direction, Vector3.up).eulerAngles.y;
            var currentYaw = _view.Transform.eulerAngles.y;
            var newYaw = Mathf.MoveTowardsAngle(
                currentYaw,
                targetYaw,
                _view.Settings.TurnSpeed * Time.deltaTime);

            _view.Transform.rotation = Quaternion.Euler(0f, newYaw, 0f);
        }

        private static float GetHorizontalDistance(Vector3 first, Vector3 second)
        {
            first.y = 0f;
            second.y = 0f;
            return Vector3.Distance(first, second);
        }
    }
}
