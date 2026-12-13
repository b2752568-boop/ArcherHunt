using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Combat;

namespace ArcherGame.Player
{
    /// <summary>
    /// Игрок-лучник: движение (CharacterController), перекат, натяжение лука, выстрел из пула.
    /// Стрела летит в точку, на которую смотрит центр экрана (raycast камеры), а не по оси камеры —
    /// так попадания совпадают с прицелом даже при камере «через плечо».
    /// Смерть: блокирует паузу, отключает ввод, шлёт GameEvents.PlayerDied.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ArcherController : MonoBehaviour
    {
        public static ArcherController Instance { get; private set; }

        public float walkSpeed = 3.2f, runSpeed = 5.6f, aimWalkSpeed = 1.8f;
        public float dodgeSpeed = 9f, dodgeTime = 0.35f, dodgeCooldown = 0.9f;
        public float maxDrawTime = 1.1f, minDrawTime = 0.25f;
        public float arrowSpeedMin = 22f, arrowSpeedMax = 55f;
        public float arrowDamage = 55f, arrowImpulse = 6f;
        public float fireCooldown = 0.35f;

        public ThirdPersonCamera cam;
        public Transform muzzleVisual;

        CharacterController _cc;
        Health _health;
        Vector3 _vel;
        float _drawT, _nextFire, _dodgeEnd, _nextDodge;
        Vector3 _dodgeDir;
        bool _dead;

        public bool IsDrawing { get; private set; }
        public float DrawProgress => Mathf.Clamp01(_drawT / maxDrawTime);
        public bool IsDead => _dead;
        public Health Health => _health;

        void Awake()
        {
            Instance = this;
            _cc = GetComponent<CharacterController>();
            _health = gameObject.AddComponent<Health>();
            _health.Init(100f);
            _health.Changed += OnHealthChanged;
            _health.Died += OnDied;

            // чтобы вражеские стрелы могли попадать: рейкаст видит CharacterController, а HitZone связывает его со здоровьем
            var zone = gameObject.AddComponent<HitZone>();
            zone.owner = _health;
            zone.multiplier = 1f;
        }

        void Start()
        {
            OnHealthChanged();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_health != null)
            {
                _health.Changed -= OnHealthChanged;
                _health.Died -= OnDied;
            }
        }

        void OnHealthChanged()
        {
            GameEvents.RaisePlayerHealthChanged(_health.Current, _health.Max);
        }

        void OnDied(DamageInfo info)
        {
            _dead = true;
            IsDrawing = false;
            GameStateController.BlockPause = true;
            GameEvents.RaisePlayerDied();
            Dbg.Log("Player died");
        }

        void Update()
        {
            if (_dead || GameStateController.IsPaused || Cutscene.CutsceneDirector.IsPlaying) return;
            var input = TouchInput.Instance;
            if (input == null || cam == null) return;

            cam.AddLook(input.LookDelta);

            // --- направление относительно камеры ---
            Quaternion yawRot = Quaternion.Euler(0f, cam.yaw, 0f);
            Vector3 wish = yawRot * new Vector3(input.Move.x, 0f, input.Move.y);

            // --- перекат ---
            if (input.DodgePressed && Time.time >= _nextDodge && _cc.isGrounded)
            {
                _dodgeDir = wish.sqrMagnitude > 0.01f ? wish.normalized : transform.forward;
                _dodgeEnd = Time.time + dodgeTime;
                _nextDodge = Time.time + dodgeCooldown;
                IsDrawing = false;
                _drawT = 0f;
            }
            bool dodging = Time.time < _dodgeEnd;

            // --- лук ---
            if (!dodging)
            {
                if (input.Drawing && Time.time >= _nextFire)
                {
                    IsDrawing = true;
                    _drawT += Time.deltaTime;
                }
                if (input.ReleasedThisFrame)
                {
                    if (IsDrawing && _drawT >= minDrawTime) Shoot();
                    IsDrawing = false;
                    _drawT = 0f;
                }
            }

            // --- движение ---
            float speed = IsDrawing ? aimWalkSpeed : Mathf.Lerp(walkSpeed, runSpeed, Mathf.Clamp01(input.Move.magnitude));
            Vector3 horizontal = dodging ? _dodgeDir * dodgeSpeed : wish * speed;
            if (_cc.isGrounded && _vel.y < 0f) _vel.y = -2f;
            _vel.y += -20f * Time.deltaTime;
            _cc.Move((horizontal + new Vector3(0f, _vel.y, 0f)) * Time.deltaTime);

            // --- поворот корпуса ---
            if (IsDrawing || input.Move.sqrMagnitude < 0.01f)
            {
                if (IsDrawing) RotateTowards(yawRot * Vector3.forward, 18f);
            }
            else
            {
                RotateTowards(dodging ? _dodgeDir : wish, 12f);
            }

            // лёгкий «присед» при перекате, чтобы было видно действие даже без анимаций
            float targetScaleY = dodging ? 0.6f : 1f;
            var s = transform.localScale;
            s.y = Mathf.Lerp(s.y, targetScaleY, 20f * Time.deltaTime);
            transform.localScale = s;
        }

        void RotateTowards(Vector3 dir, float speed)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir),
                1f - Mathf.Exp(-speed * Time.deltaTime));
        }

        void Shoot()
        {
            var ps = ProjectileSystem.Instance;
            if (ps == null) return;

            Transform ct = cam.transform;
            Vector3 aimPoint;
            if (PhysicsUtil.RaycastIgnoring(ct.position, ct.forward, 200f, Physics.DefaultRaycastLayers, transform, out var hit))
                aimPoint = hit.point;
            else
                aimPoint = ct.position + ct.forward * 200f;

            Vector3 origin = transform.position + Vector3.up * 1.5f + transform.forward * 0.5f;
            Vector3 dir = (aimPoint - origin).normalized;
            float power = Mathf.Clamp01(_drawT / maxDrawTime);
            float speed = Mathf.Lerp(arrowSpeedMin, arrowSpeedMax, power);
            ps.Fire(origin, dir * speed, transform, arrowDamage * Mathf.Lerp(0.5f, 1f, power), arrowImpulse * power + 1f, true);
            _nextFire = Time.time + fireCooldown;
            Dbg.Log("Shot power=" + power.ToString("F2"));
        }

        /// <summary>Возрождение на точке (после смерти, без перезагрузки сцены).</summary>
        public void Respawn(Vector3 pos)
        {
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
            _dead = false;
            _vel = Vector3.zero;
            _health.Init(_health.Max);
            GameStateController.BlockPause = false;
        }

        public void Teleport(Vector3 pos)
        {
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.5f);
        }
#endif
    }
}
