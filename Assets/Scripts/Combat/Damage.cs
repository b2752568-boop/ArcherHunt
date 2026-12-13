using System;
using UnityEngine;

namespace ArcherGame.Combat
{
    public struct DamageInfo
    {
        public float amount;
        public Vector3 point;
        public Vector3 direction;
        public float impulse;
        public bool headshot;
        public bool fromPlayer;
    }

    public interface IDamageable
    {
        bool IsDead { get; }
        void TakeDamage(in DamageInfo info);
    }

    /// <summary>Здоровье + события. Не знает ни про UI, ни про ИИ — только сообщает о факте урона/смерти.</summary>
    public sealed class Health : MonoBehaviour, IDamageable
    {
        public float Max { get; private set; } = 100f;
        public float Current { get; private set; } = 100f;
        public bool IsDead => Current <= 0f;

        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Died;
        public event Action Changed;

        public void Init(float max)
        {
            Max = max;
            Current = max;
            Changed?.Invoke();
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (IsDead || info.amount <= 0f) return;
            Current = Mathf.Max(0f, Current - info.amount);
            Changed?.Invoke();
            Damaged?.Invoke(info);
            if (Current <= 0f) Died?.Invoke(info);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(Max, Current + amount);
            Changed?.Invoke();
        }
    }

    /// <summary>Зона попадания на кости (голова ×2.5, туловище ×1, конечности ×0.7).</summary>
    public sealed class HitZone : MonoBehaviour
    {
        public Health owner;
        public Rigidbody body;
        public float multiplier = 1f;
        public bool isHead;
    }
}
