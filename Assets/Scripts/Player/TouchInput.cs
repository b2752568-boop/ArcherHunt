using UnityEngine;
using ArcherGame.Core;

namespace ArcherGame.Player
{
    /// <summary>
    /// Мобильное управление: левая половина экрана — виртуальный стик движения (появляется под пальцем),
    /// правая половина — свайп = прицел, удержание = натяжение лука, отпускание = выстрел.
    /// Кнопка прыжка/переката — правый нижний угол. В редакторе дублируется WASD + мышь.
    /// Читает Input.touches без аллокаций (GetTouch по индексу).
    /// </summary>
    public sealed class TouchInput : MonoBehaviour
    {
        public static TouchInput Instance { get; private set; }

        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool Drawing { get; private set; }
        public bool ReleasedThisFrame { get; private set; }
        public bool DodgePressed { get; private set; }

        // экранная геометрия для HUD (в пикселях, y сверху вниз)
        public bool StickActive { get; private set; }
        public Vector2 StickOrigin { get; private set; }
        public Vector2 StickKnob { get; private set; }
        public Rect DodgeRect { get; private set; }

        int _moveFinger = -1, _aimFinger = -1;
        Vector2 _moveStart;
        float _stickRadius;
        const float LookSensitivity = 0.22f; // градусов на пиксель

        void Awake()
        {
            Instance = this;
            RecalcLayout();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void RecalcLayout()
        {
            _stickRadius = Mathf.Max(Screen.dpi > 0 ? Screen.dpi * 0.35f : 90f, 70f);
            float s = Mathf.Min(Screen.width, Screen.height) * 0.16f;
            DodgeRect = new Rect(Screen.width - s * 1.4f, Screen.height - s * 1.8f, s, s);
        }

        void Update()
        {
            ReleasedThisFrame = false;
            DodgePressed = false;
            LookDelta = Vector2.zero;

            if (GameStateController.IsPaused || Cutscene.CutsceneDirector.IsPlaying)
            {
                // сбрасываем состояние, чтобы после паузы лук не остался «натянутым»
                Move = Vector2.zero;
                Drawing = false;
                StickActive = false;
                _moveFinger = _aimFinger = -1;
                return;
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            EditorInput();
#else
            TouchLoop();
#endif
        }

        void EditorInput()
        {
            Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Move.sqrMagnitude > 1f) Move.Normalize();
            LookDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3f;
            bool down = Input.GetMouseButton(0);
            if (Drawing && !down) ReleasedThisFrame = true;
            Drawing = down;
            DodgePressed = Input.GetKeyDown(KeyCode.Space);
        }

        void TouchLoop()
        {
            int halfW = Screen.width / 2;
            bool aimStillDown = false, moveStillDown = false;
            bool wasDrawing = Drawing;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 p = new Vector2(t.position.x, Screen.height - t.position.y);

                if (t.phase == TouchPhase.Began)
                {
                    if (DodgeRect.Contains(p)) { DodgePressed = true; continue; }
                    if (p.x < halfW && _moveFinger < 0)
                    {
                        _moveFinger = t.fingerId;
                        _moveStart = p;
                        StickOrigin = p;
                    }
                    else if (p.x >= halfW && _aimFinger < 0)
                    {
                        _aimFinger = t.fingerId;
                    }
                }

                if (t.fingerId == _moveFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                    moveStillDown = true;
                    Vector2 d = p - _moveStart;
                    float len = d.magnitude;
                    if (len > _stickRadius) d *= _stickRadius / len;
                    Move = new Vector2(d.x, -d.y) / _stickRadius; // экран y вниз -> вперёд = вверх
                    StickKnob = _moveStart + d;
                }
                else if (t.fingerId == _aimFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                    aimStillDown = true;
                    LookDelta = new Vector2(t.deltaPosition.x, t.deltaPosition.y) * LookSensitivity;
                }
            }

            if (!moveStillDown) { _moveFinger = -1; Move = Vector2.zero; }
            if (!aimStillDown) _aimFinger = -1;
            StickActive = moveStillDown;
            Drawing = aimStillDown;
            if (wasDrawing && !Drawing) ReleasedThisFrame = true;
        }
    }
}
