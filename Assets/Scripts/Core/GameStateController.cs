using UnityEngine;

namespace ArcherGame.Core
{
    /// <summary>
    /// Пауза и крайние случаи: потеря фокуса, сворачивание приложения, кнопка «Назад» на Android.
    /// Во время смерти игрока пауза блокируется (BlockPause), чтобы не конфликтовать с экраном смерти.
    /// </summary>
    public sealed class GameStateController : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }
        public static bool BlockPause { get; set; }

        void Awake()
        {
            IsPaused = false;
            BlockPause = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void OnDestroy()
        {
            IsPaused = false;
            BlockPause = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        public static void SetPaused(bool paused)
        {
            if (paused && BlockPause) return;
            if (IsPaused == paused) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            GameEvents.RaisePauseChanged(paused);
            Dbg.Log("Pause = " + paused);
        }

        public static void Toggle() { SetPaused(!IsPaused); }

        void Update()
        {
            // Кнопка «Назад» на Android приходит как Escape
            if (Input.GetKeyDown(KeyCode.Escape)) Toggle();
        }

        void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SetPaused(true);
        }

#if !UNITY_EDITOR
        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) SetPaused(true);
        }
#endif
    }
}
