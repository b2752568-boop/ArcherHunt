using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Player;

namespace ArcherGame.UI
{
    /// <summary>
    /// HUD на IMGUI (не требует Canvas/префабов, всё создаётся кодом): здоровье, прицел, сила натяжения,
    /// задание, субтитры, стик и кнопка переката, пауза с переключателем крови, экран смерти.
    /// Размеры привязаны к dpi экрана. Строки субтитров/квеста кэшируются — аллокаций в OnGUI нет.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        public System.Action OnRespawnClicked;

        float _hp = 100f, _hpMax = 100f;
        string _quest = string.Empty;
        string _subtitle = string.Empty;
        float _subtitleUntil;
        float _hitMarker;
        bool _killMarker, _dead, _paused, _cutscene;

        Texture2D _white;
        GUIStyle _label, _center, _button, _title;
        int _lastFont;

        void Awake()
        {
            _white = new Texture2D(1, 1);
            _white.SetPixel(0, 0, Color.white);
            _white.Apply();
        }

        void OnEnable()
        {
            GameEvents.PlayerHealthChanged += OnHp;
            GameEvents.PlayerDied += OnDied;
            GameEvents.PauseChanged += OnPause;
            GameEvents.Subtitle += OnSubtitle;
            GameEvents.HitConfirmed += OnHit;
            GameEvents.QuestChanged += OnQuest;
            GameEvents.CutsceneStateChanged += OnCutscene;
        }

        void OnDisable()
        {
            GameEvents.PlayerHealthChanged -= OnHp;
            GameEvents.PlayerDied -= OnDied;
            GameEvents.PauseChanged -= OnPause;
            GameEvents.Subtitle -= OnSubtitle;
            GameEvents.HitConfirmed -= OnHit;
            GameEvents.QuestChanged -= OnQuest;
            GameEvents.CutsceneStateChanged -= OnCutscene;
        }

        void OnDestroy() { if (_white != null) Destroy(_white); }

        void OnHp(float c, float m) { _hp = c; _hpMax = m; }
        void OnDied() { _dead = true; }
        void OnPause(bool p) { _paused = p; }
        void OnQuest(string s) { _quest = s ?? string.Empty; }
        void OnCutscene(bool p) { _cutscene = p; }
        void OnSubtitle(string s, float sec)
        {
            _subtitle = s ?? string.Empty;
            _subtitleUntil = Time.unscaledTime + sec;
        }
        void OnHit(bool kill) { _hitMarker = Time.unscaledTime + 0.25f; _killMarker = kill; }

        public void ResetState()
        {
            _dead = false;
            _paused = false;
        }

        void EnsureStyles()
        {
            int font = Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.034f);
            if (_label != null && font == _lastFont) return;
            _lastFont = font;
            _label = new GUIStyle(GUI.skin.label) { fontSize = font, normal = { textColor = Color.white }, wordWrap = true };
            _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter };
            _title = new GUIStyle(_center) { fontSize = Mathf.RoundToInt(font * 1.8f), fontStyle = FontStyle.Bold };
            _button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(font * 1.1f) };
        }

        void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }

        void OnGUI()
        {
            EnsureStyles();
            float w = Screen.width, h = Screen.height;
            float u = Mathf.Min(w, h) * 0.01f; // 1% короткой стороны

            if (_cutscene)
            {
                Fill(new Rect(0, 0, w, h * 0.1f), Color.black);
                Fill(new Rect(0, h * 0.9f, w, h * 0.1f), Color.black);
                DrawSubtitle(w, h, u);
                GUI.Label(new Rect(w - 30 * u, 1 * u, 29 * u, 6 * u), "Коснитесь сверху — пропустить", _label);
                return;
            }

            // здоровье
            Fill(new Rect(2 * u, 2 * u, 30 * u, 3 * u), new Color(0f, 0f, 0f, 0.55f));
            Fill(new Rect(2 * u + 2, 2 * u + 2, (30 * u - 4) * Mathf.Clamp01(_hp / _hpMax), 3 * u - 4), new Color(0.75f, 0.1f, 0.1f, 0.95f));

            // задание
            if (_quest.Length > 0)
                GUI.Label(new Rect(2 * u, 6.5f * u, 55 * u, 30 * u), _quest, _label);

            var ctrl = ArcherController.Instance;
            // прицел и натяжение
            if (ctrl != null && !_dead)
            {
                float cx = w * 0.5f, cy = h * 0.5f;
                float gap = ctrl.IsDrawing ? 0.6f * u : 1.8f * u;
                Color cc = Color.white;
                Fill(new Rect(cx - 0.15f * u, cy - gap - 1.2f * u, 0.3f * u, 1.2f * u), cc);
                Fill(new Rect(cx - 0.15f * u, cy + gap, 0.3f * u, 1.2f * u), cc);
                Fill(new Rect(cx - gap - 1.2f * u, cy - 0.15f * u, 1.2f * u, 0.3f * u), cc);
                Fill(new Rect(cx + gap, cy - 0.15f * u, 1.2f * u, 0.3f * u), cc);

                if (ctrl.IsDrawing)
                {
                    Fill(new Rect(cx - 8 * u, cy + 5 * u, 16 * u, 0.9f * u), new Color(0, 0, 0, 0.5f));
                    Fill(new Rect(cx - 8 * u, cy + 5 * u, 16 * u * ctrl.DrawProgress, 0.9f * u),
                        Color.Lerp(Color.white, new Color(1f, 0.75f, 0.2f), ctrl.DrawProgress));
                }
                if (Time.unscaledTime < _hitMarker)
                    Fill(new Rect(cx - 1.2f * u, cy - 1.2f * u, 2.4f * u, 2.4f * u), _killMarker ? new Color(1f, 0.2f, 0.2f, 0.9f) : new Color(1f, 1f, 1f, 0.7f));
            }

            DrawControls(u);
            DrawSubtitle(w, h, u);

            if (_dead) DrawDeath(w, h, u);
            else if (_paused) DrawPause(w, h, u);
            else
            {
                // кнопка паузы
                if (GUI.Button(new Rect(w - 9 * u, 2 * u, 7 * u, 5 * u), "II", _button)) GameStateController.SetPaused(true);
            }
        }

        void DrawControls(float u)
        {
            var ti = TouchInput.Instance;
            if (ti == null) return;
            if (ti.StickActive)
            {
                Fill(new Rect(ti.StickOrigin.x - 6 * u, ti.StickOrigin.y - 6 * u, 12 * u, 12 * u), new Color(1, 1, 1, 0.12f));
                Fill(new Rect(ti.StickKnob.x - 2.5f * u, ti.StickKnob.y - 2.5f * u, 5 * u, 5 * u), new Color(1, 1, 1, 0.4f));
            }
            Fill(ti.DodgeRect, new Color(1, 1, 1, 0.14f));
            GUI.Label(ti.DodgeRect, "ПЕРЕКАТ", _center);
        }

        void DrawSubtitle(float w, float h, float u)
        {
            if (_subtitle.Length == 0 || Time.unscaledTime > _subtitleUntil) return;
            var r = new Rect(w * 0.15f, h * 0.76f, w * 0.7f, 8 * u);
            Fill(r, new Color(0, 0, 0, 0.45f));
            GUI.Label(r, _subtitle, _center);
        }

        void DrawPause(float w, float h, float u)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.6f));
            GUI.Label(new Rect(0, h * 0.18f, w, 10 * u), "ПАУЗА", _title);
            if (GUI.Button(new Rect(w * 0.5f - 15 * u, h * 0.38f, 30 * u, 8 * u), "Продолжить", _button)) GameStateController.SetPaused(false);
            string bloodLabel = GameSettings.BloodEnabled ? "Кровь: ВКЛ" : "Кровь: ВЫКЛ";
            if (GUI.Button(new Rect(w * 0.5f - 15 * u, h * 0.38f + 10 * u, 30 * u, 8 * u), bloodLabel, _button))
                GameSettings.BloodEnabled = !GameSettings.BloodEnabled;
        }

        void DrawDeath(float w, float h, float u)
        {
            Fill(new Rect(0, 0, w, h), new Color(0.25f, 0f, 0f, 0.65f));
            GUI.Label(new Rect(0, h * 0.28f, w, 12 * u), "ВЫ ПОГИБЛИ", _title);
            if (GUI.Button(new Rect(w * 0.5f - 15 * u, h * 0.5f, 30 * u, 9 * u), "Возродиться", _button))
                OnRespawnClicked?.Invoke();
        }
    }
}
