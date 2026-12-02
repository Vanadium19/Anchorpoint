using UnityEngine;

namespace ComponentsModule
{
    public interface IAttackerAwareDamageable : IDamageable
    {
        void TakeDamage(float amount, GameObject attacker, Vector3? hitPoint = null, Vector3? force = null);
    }
}
