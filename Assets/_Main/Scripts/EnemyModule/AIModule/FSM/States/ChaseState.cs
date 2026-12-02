using ComponentsModule;
using FSMModule;
using UnityEngine;

namespace EnemyModule
{
    public sealed class ChaseState : IState
    {
        private readonly EnemyConfig _config;
        private readonly Transform _transform;

        private readonly EnemyTargetSelector _targetSelector;
        private readonly Blackboard _blackboard;

        private readonly IPathMoveComponent _movement;
        private float _chaseTimer;

        public ChaseState(EnemyConfig config,
            Transform transform,
            EnemyTargetSelector targetSelector,
            Blackboard blackboard,
            IPathMoveComponent movement)
        {
            _config = config;
            _transform = transform;
            _targetSelector = targetSelector;
            _blackboard = blackboard;
            _movement = movement;
        }

        public void OnEnter()
        {
            _chaseTimer = _config.MemoryTime;

            if (_blackboard.TryGetValue(BlackboardTag.TargetPosition, out Vector3 targetPosition))
                _movement.MoveTo(targetPosition);
            else
                _movement.Stop();
        }

        public void OnUpdate(float deltaTime)
        {
            var canSeeTarget = TryUpdateVisibleTarget(out _);

            if (_blackboard.TryGetValue(BlackboardTag.TargetPosition, out Vector3 targetPosition))
                _movement.MoveTo(targetPosition);
            else
                _movement.Stop();

            if (canSeeTarget)
                return;

            if (!HasReachedLastKnownPosition())
                return;

            _chaseTimer -= deltaTime;
        }

        public void OnExit() { }

        public bool CanEnterAttack()
        {
            if (!TryUpdateVisibleTarget(out var targetPosition))
                return false;

            return Vector3.Distance(_transform.position, targetPosition) <= _config.AttackRange;
        }

        public bool ShouldReturnToPatrol() => _chaseTimer <= 0f && HasReachedLastKnownPosition();

        private bool TryUpdateVisibleTarget(out Vector3 targetPosition)
        {
            targetPosition = default;

            if (!_targetSelector.TryGetVisibleTarget(
                    _transform,
                    _config.SightDistance,
                    _config.ViewAngle,
                    out var target,
                    out targetPosition))
                return false;

            _blackboard.SetValue(BlackboardTag.TargetPosition, targetPosition);
            _blackboard.SetObject(BlackboardTag.TargetTransform, target);
            _chaseTimer = _config.MemoryTime;
            return true;
        }

        private bool HasReachedLastKnownPosition()
        {
            if (!_blackboard.TryGetValue(BlackboardTag.TargetPosition, out Vector3 targetPosition))
                return true;

            return Vector3.Distance(_transform.position, targetPosition) <= _config.LostTargetReachDistance;
        }
    }
}
