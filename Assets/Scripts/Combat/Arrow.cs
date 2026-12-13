using UnityEngine;
using ArcherGame.Core;
using ArcherGame.FX;

namespace ArcherGame.Combat
{
    /// <summary>
    /// Стрела без Rigidbody: баллистика интегрируется вручную в FixedUpdate, столкновение — Raycast по шагу
    /// (нет туннелирования на высокой скорости, дёшево для мобильных). Объект живёт в пуле.
    /// Pivot стрелы — остриё, древко уходит в -Z.
    /// </summary>
    public sealed class Arrow : MonoBehaviour
    {
        const float Gravity = 9.81f;
        const float MaxFlightTime = 6f;
        const float StuckTime = 12f;

        ProjectileSystem _sys;
        Transform _tr;
        Transform _owner;
        Vector3 _vel;
        float _damage, _impulse, _age, _stuckTimer;
        bool _flying, _fromPlayer;

        public void Setup(ProjectileSystem sys)
        {
            _sys = sys;
            _tr = transform;
        }

        public void Launch(Vector3 pos, Vector3 vel, Transform owner, float damage, float impulse, bool fromPlayer)
        {
            _owner = owner;
            _vel = vel;
            _damage = damage;
            _impulse = impulse;
            _fromPlayer = fromPlayer;
            _age = 0f;
            _flying = true;
            _tr.SetPositionAndRotation(pos, Quaternion.LookRotation(vel));
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (!_flying)
            {
                _stuckTimer -= dt;
                if (_stuckTimer <= 0f) _sys.Release(this);
                return;
            }

            _age += dt;
            _vel.y -= Gravity * dt;

            Vector3 pos = _tr.position;
            Vector3 step = _vel * dt;
            float dist = step.magnitude;
            if (dist > 0.0001f)
            {
                Vector3 dir = step / dist;
                if (PhysicsUtil.RaycastIgnoring(pos, dir, dist, Physics.DefaultRaycastLayers, _owner, out var hit))
                {
                    OnHit(hit, dir);
                    return;
                }
                _tr.rotation = Quaternion.LookRotation(_vel);
            }

#if UNITY_EDITOR
            Debug.DrawLine(pos, pos + step, Color.yellow, 2f);
#endif
            _tr.position = pos + step;
            if (_age > MaxFlightTime || _tr.position.y < -50f) _sys.Release(this);
        }

        void OnHit(RaycastHit hit, Vector3 dir)
        {
            _flying = false;
            _stuckTimer = StuckTime;
            _tr.position = hit.point + dir * 0.08f; // чуть «вонзаем»

            if (hit.collider.TryGetComponent(out HitZone zone) && zone.owner != null)
            {
                bool wasDead = zone.owner.IsDead;
                if (!wasDead)
                {
                    var info = new DamageInfo
                    {
                        amount = _damage * zone.multiplier,
                        point = hit.point,
                        direction = dir,
                        impulse = _impulse,
                        headshot = zone.isHead,
                        fromPlayer = _fromPlayer
                    };
                    zone.owner.TakeDamage(info);
                    bool killed = zone.owner.IsDead;
                    if (_fromPlayer) GameEvents.RaiseHitConfirmed(killed);
                    BloodFx.Hit(hit.point, -dir, zone.isHead, killed);
                }
                else if (zone.body != null && !zone.body.isKinematic)
                {
                    // труп уже в рэгдолле — просто толкаем
                    zone.body.AddForceAtPosition(dir * _impulse, hit.point, ForceMode.Impulse);
                }
                _tr.SetParent(zone.transform, true); // стрела торчит из кости и едет вместе с телом
            }
            else
            {
                BloodFx.Impact(hit.point, hit.normal);
            }
        }

        void OnDisable()
        {
            _flying = false;
        }
    }
}
