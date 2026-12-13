using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Player;

namespace ArcherGame.Cutscene
{
    /// <summary>Один кадр катсцены: камера плавно едет от A к B, смотрит на точку, показывает субтитр.</summary>
    public sealed class Shot
    {
        public Vector3 from, to, lookAt;
        public float duration = 3f;
        public string subtitle;
        public float fov = 55f;
    }

    /// <summary>
    /// Режиссёр катсцен на корутине (без пакета Timeline, чтобы проект собирался сразу).
    /// Во время катсцены: ввод и ИИ заморожены (они проверяют IsPlaying), пауза разрешена только как пропуск.
    /// Катсцену можно пропустить касанием/клавишей. Работает на unscaled time, чтобы пауза не ломала хронометраж.
    /// Замена на Timeline: вызовите PlayShots из PlayableDirector.stopped либо подпишитесь на CutsceneStateChanged.
    /// </summary>
    public sealed class CutsceneDirector : MonoBehaviour
    {
        public static CutsceneDirector Instance { get; private set; }
        public static bool IsPlaying { get; private set; }

        public bool SkipRequested { get; set; }

        Camera _cam;
        Coroutine _routine;

        void Awake()
        {
            Instance = this;
            IsPlaying = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            IsPlaying = false;
        }

        public void Bind(Camera cam) { _cam = cam; }

        public void Play(List<Shot> shots, System.Action onDone = null)
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Run(shots, onDone));
        }

        IEnumerator Run(List<Shot> shots, System.Action onDone)
        {
            IsPlaying = true;
            SkipRequested = false;
            GameEvents.RaiseCutsceneState(true);
            float savedFov = _cam.fieldOfView;

            for (int i = 0; i < shots.Count && !SkipRequested; i++)
            {
                var s = shots[i];
                if (!string.IsNullOrEmpty(s.subtitle)) GameEvents.RaiseSubtitle(s.subtitle, s.duration);
                _cam.fieldOfView = s.fov;
                float t = 0f;
                while (t < s.duration && !SkipRequested)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / s.duration);
                    Vector3 pos = Vector3.Lerp(s.from, s.to, k);
                    _cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation((s.lookAt - pos).normalized));
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            _cam.fieldOfView = savedFov;
            IsPlaying = false;
            _routine = null;
            GameEvents.RaiseCutsceneState(false);
            GameEvents.RaiseSubtitle(string.Empty, 0f);
            onDone?.Invoke();
        }

        void Update()
        {
            if (!IsPlaying) return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
                (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began && Input.GetTouch(0).position.y > Screen.height * 0.75f))
                SkipRequested = true;
        }

        /// <summary>Вступительная катсцена: облёт стартовой деревни и героя.</summary>
        public void PlayIntro(Vector3 heroPos, System.Action onDone)
        {
            Vector3 c = heroPos + Vector3.up * 1.4f;
            var shots = new List<Shot>
            {
                new Shot { from = heroPos + new Vector3(-30f, 22f, -30f), to = heroPos + new Vector3(30f, 18f, -20f), lookAt = heroPos + Vector3.up * 3f, duration = 4.5f, fov = 50f,
                    subtitle = "Земли Эрдвальда. Когда-то мирный край..." },
                new Shot { from = heroPos + new Vector3(8f, 3f, 8f), to = heroPos + new Vector3(4f, 2.2f, 5f), lookAt = c, duration = 3.5f, fov = 45f,
                    subtitle = "Теперь по дорогам бродят разбойники." },
                new Shot { from = heroPos + new Vector3(0f, 1.6f, 3.5f), to = heroPos + new Vector3(0f, 1.7f, 2.4f), lookAt = c + Vector3.up * 0.2f, duration = 3.2f, fov = 38f,
                    subtitle = "Один лучник способен всё изменить." },
            };
            Play(shots, onDone);
        }
    }
}
