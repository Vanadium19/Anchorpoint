using System;
using ComponentsModule;
using UnityEngine;

namespace SettlersModule
{
    public sealed class SettlerHealthComponent : IHealthComponent, IAttackerAwareDamageable
    {
        private readonly HealthComponent _healthComponent;
        private bool _isDamageEnabled;

        public SettlerHealthComponent(int maxHealth)
        {
            _healthComponent = new HealthComponent(maxHealth);
        }

        public event Action<float, float> HealthChanged
        {
            add => _healthComponent.HealthChanged += value;
            remove => _healthComponent.HealthChanged -= value;
        }

        public event Action<Vector3?, Vector3?> DamageTaken
        {
            add => _healthComponent.DamageTaken += value;
            remove => _healthComponent.DamageTaken -= value;
        }

        public event Action Died
        {
            add => _healthComponent.Died += value;
            remove => _healthComponent.Died -= value;
        }

        public float MaxHealth => _healthComponent.MaxHealth;
        public float CurrentHealth => _healthComponent.CurrentHealth;
        public bool IsAlive => _healthComponent.IsAlive;

        public void SetDamageEnabled(bool isDamageEnabled)
        {
            _isDamageEnabled = isDamageEnabled;
        }

        public void TakeDamage(float amount, Vector3? hitPoint = null, Vector3? force = null)
        {
            if (!_isDamageEnabled)
                return;

            _healthComponent.TakeDamage(amount, hitPoint, force);
        }

        public void TakeDamage(float amount, GameObject attacker, Vector3? hitPoint = null, Vector3? force = null)
        {
            if (!_isDamageEnabled)
                return;

            if (attacker != null && attacker.GetComponentInChildren<IPlayerOwned>(true) != null)
                return;

            _healthComponent.TakeDamage(amount, hitPoint, force);
        }

        public void Heal(float amount)
        {
            _healthComponent.Heal(amount);
        }
    }
}
