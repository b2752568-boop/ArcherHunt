using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Combat;
using ArcherGame.Player;

namespace ArcherGame.Enemies
{
    /// <summary>
    /// Враг: конечный автомат Idle/Patrol/Chase/Attack/Dead. Движение — CharacterController + простое обходное
    /// рулевое поведение лучами (без NavMesh, чтобы не зависеть от запекания на мобильном CI).
    /// При смерти включается ragdoll (см. RagdollBuilder). Мёртвые тела ограничены лимитом в EnemyManager.
    /// Тяжёлая логика восприятия тикается не каждый кадр, а с интервалом (с разбросом между врагами).
    /// </summary>
    public sealed class EnemyAI : MonoBehaviour
    {
        enum State { Idle, Patrol, Chase, Attack, Dead }

        public EnemyDef def;
        public Health health;
        public Vector3 home;

        CharacterController _cc;
        State _state;
        Transform _player;
        Vector3 _patrolTarget;
        float _nextThink, _nextAttack, _stateTimer, _yVel;
        Vector3 _lastKnown;

        public bool IsDead => _state == State.Dead;

        public void Init(EnemyDef definition, Health h, CharacterController cc)
        {
            def = definition;
            health = h;
            _cc = cc;
            home = transform.position;
            _state = State.Idle;
            _nextThink = Time.time + Random.value * 0.3f;
            health.Died += OnDied;
            health.Damaged += OnDamaged;
        }

        void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= OnDied;
                health.Damaged -= OnDamaged;
            }
        }

        void Update()
        {
            if (_state == State.Dead || GameStateController.IsPaused || Cutscene.CutsceneDirector.IsPlaying) return;

            if (_player == null && ArcherController.Instance != null) _player = ArcherController.Instance.transform;
            bool playerAlive = ArcherController.Instance != null && !ArcherController.Instance.IsDead;

            if (Time.time >= _nextThink)
            {
                _nextThink = Time.time + 0.2f + Random.value * 0.1f;
                Think(playerAlive);
            }

            Vector3 desired = Vector3.zero;
            float speed = 0f;
            switch (_state)
            {
                case State.Patrol:
                    desired = _patrolTarget - transform.position;
                    speed = def.walkSpeed;
                    if (FlatSqr(desired) < 1.5f) { _state = State.Idle; _stateTimer = Time.time + Random.Range(1.5f, 4f); }
                    break;
                case State.Chase:
                    desired = _lastKnown - transform.position;
                    speed = def.chaseSpeed;
                    break;
                case State.Attack:
                    if (_player != null) FaceTowards(_player.position - transform.position, 14f);
                    TryAttack(playerAlive);
                    break;
            }

            Move(desired, speed);
        }

        void Think(bool playerAlive)
        {
            if (_state == State.Dead) return;
            if (_player == null || !playerAlive)
            {
                if (_state == State.Chase || _state == State.Attack) { _state = State.Idle; _stateTimer = Time.time + 1f; }
                IdleOrPatrol();
                return;
            }

            Vector3 eye = transform.position + Vector3.up * 1.6f * def.scale;
            Vector3 toPlayer = _player.position + Vector3.up * 1.3f - eye;
            float dist = toPlayer.magnitude;
            bool sees = false;
            if (dist < def.sightRange)
            {
                float angle = Vector3.Angle(transform.forward, toPlayer);
                if (angle < def.fovDegrees * 0.5f || dist < 5f)
                    sees = !PhysicsUtil.RaycastIgnoring(eye, toPlayer / dist, dist, Physics.DefaultRaycastLayers, transform, out var h)
                           || h.collider.transform.IsChildOf(_player);
            }

            float attackRange = def.ranged ? def.rangedRange : def.attackRange;
            switch (_state)
            {
                case State.Idle:
                case State.Patrol:
                    if (sees) { _state = State.Chase; _lastKnown = _player.position; }
                    else IdleOrPatrol();
                    break;
                case State.Chase:
                    if (sees) _lastKnown = _player.position;
                    if (sees && dist <= attackRange) _state = State.Attack;
                    else if (!sees && dist > def.loseRange) { _state = State.Idle; _stateTimer = Time.time + 1f; }
                    else if (!sees && FlatSqr(_lastKnown - transform.position) < 2f) { _state = State.Idle; _stateTimer = Time.time + 1.5f; }
                    break;
                case State.Attack:
                    if (!sees || dist > attackRange * 1.25f) { _state = State.Chase; _lastKnown = _player.position; }
                    break;
            }
        }

        void IdleOrPatrol()
        {
            if (_state == State.Idle && Time.time >= _stateTimer)
            {
                Vector2 r = Random.insideUnitCircle * 8f;
                _patrolTarget = home + new Vector3(r.x, 0f, r.y);
                _state = State.Patrol;
            }
        }

        void TryAttack(bool playerAlive)
        {
            if (!playerAlive || Time.time < _nextAttack) return;
            _nextAttack = Time.time + def.attackInterval;

            if (def.ranged)
            {
                var ps = ProjectileSystem.Instance;
                if (ps == null) return;
                Vector3 origin = transform.position + Vector3.up * 1.5f * def.scale + transform.forward * 0.5f;
                Vector3 target = _player.position + Vector3.up * 1.2f;
                // небольшое упреждение по высоте на падение стрелы
                float flight = Vector3.Distance(origin, target) / def.arrowSpeed;
                target.y += 0.5f * 9.81f * flight * flight;
                Vector3 dir = (target - origin).normalized;
                dir = Quaternion.Euler(Random.Range(-2f, 2f), Random.Range(-3f, 3f), 0f) * dir;
                ps.Fire(origin, dir * def.arrowSpeed, transform, def.attackDamage, 2f, false);
            }
            else
            {
                Vector3 to = _player.position - transform.position;
                if (to.magnitude <= def.attackRange + 0.4f)
                {
                    var info = new DamageInfo
                    {
                        amount = def.attackDamage,
                        point = _player.position + Vector3.up,
                        direction = to.normalized,
                        impulse = 2f,
                        fromPlayer = false
                    };
                    ArcherController.Instance.Health.TakeDamage(info);
                }
            }
        }

        void Move(Vector3 desired, float speed)
        {
            Vector3 flat = new Vector3(desired.x, 0f, desired.z);
            Vector3 vel = Vector3.zero;
            if (speed > 0f && flat.sqrMagnitude > 0.04f)
            {
                Vector3 dir = Steer(flat.normalized);
                FaceTowards(dir, 10f);
                vel = dir * speed;
            }
            if (_cc.isGrounded && _yVel < 0f) _yVel = -2f;
            _yVel -= 20f * Time.deltaTime;
            vel.y = _yVel;
            _cc.Move(vel * Time.deltaTime);
        }

        /// <summary>Простое обтекание препятствий: если впереди стена, пробуем отклониться влево/вправо.</summary>
        Vector3 Steer(Vector3 dir)
        {
            Vector3 origin = transform.position + Vector3.up * 0.6f;
            if (!Physics.Raycast(origin, dir, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return dir;
            Vector3 l = Quaternion.Euler(0f, -50f, 0f) * dir;
            Vector3 r = Quaternion.Euler(0f, 50f, 0f) * dir;
            bool lb = Physics.Raycast(origin, l, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool rb = Physics.Raycast(origin, r, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (!lb) return l;
            if (!rb) return r;
            return Quaternion.Euler(0f, 110f, 0f) * dir;
        }

        void FaceTowards(Vector3 dir, float speed)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir),
                1f - Mathf.Exp(-speed * Time.deltaTime));
        }

        static float FlatSqr(Vector3 v) { return v.x * v.x + v.z * v.z; }

        void OnDamaged(DamageInfo info)
        {
            // получил урон — узнаём, где игрок
            if (_state == State.Dead || !info.fromPlayer || _player == null) return;
            if (_state != State.Attack) { _state = State.Chase; }
            _lastKnown = _player.position;
        }

        void OnDied(DamageInfo info)
        {
            _state = State.Dead;
            _cc.enabled = false;
            GameEvents.RaiseEnemyKilled(def.id);
            EnemyManager.Instance?.OnEnemyDied(this, info);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (def == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, def.sightRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, def.ranged ? def.rangedRange : def.attackRange);
        }
#endif
    }
}
