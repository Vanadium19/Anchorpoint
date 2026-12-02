using ComponentsModule;
using FSMModule;
using UnityEngine;

namespace EnemyModule
{
    public sealed class AttackState : IState
    {
        private readonly EnemyConfig _config;

        private readonly Transform _transform;

        private readonly EnemyTargetSelector _targetSelector;
        private readonly Blackboard _blackboard;

        private readonly IRangedAttackComponent _attack;
        private readonly IPathMoveComponent _movement;
        private readonly ITargetRotationComponent _rotation;
        private float _nextFireTime;

        public AttackState(EnemyConfig config,
            Transform transform,
            EnemyTargetSelector targetSelector,
            IRangedAttackComponent attack,
            Blackboard blackboard,
            IPathMoveComponent movement,
            ITargetRotationComponent rotation)
        {
            _config = config;
            _transform = transform;
            _targetSelector = targetSelector;
            _attack = attack;
            _blackboard = blackboard;
            _movement = movement;
            _rotation = rotation;
        }

        public bool NeedsReload => _attack.IsEmpty;

        public void OnEnter()
        {
            _movement.Stop();
        }

        public void OnUpdate(float deltaTime)
        {
            if (!TryUpdateVisibleTarget(out var targetPosition))
            {
                _movement.Stop();
                return;
            }

            _movement.Stop();

            _rotation.RotateTowards(targetPosition, _config.CombatTurnSpeed);

            if (Time.time < _nextFireTime)
                return;

            if (!_attack.TryAttack(targetPosition, _config.Damage, _config.BulletSpeed))
                return;

            var fireRate = Mathf.Max(_config.FireRate, 0.01f);
            _nextFireTime = Time.time + (1f / fireRate);
        }

        public void OnExit() => _movement.Stop();

        public bool ShouldExitAttack()
        {
            if (!TryUpdateVisibleTarget(out var targetPosition))
                return true;

            var maxAttackDistance = _config.AttackRange * _config.AttackExitRangeMultiplier;
            return Vector3.Distance(_transform.position, targetPosition) > maxAttackDistance;
        }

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
            return true;
        }

    }
}
