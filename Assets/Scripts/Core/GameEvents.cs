using System;

namespace ArcherGame.Core
{
    /// <summary>
    /// Шина событий (Observer). Логика и UI не знают друг о друге — только об этих событиях.
    /// ClearAll() вызывается при перезапуске уровня, чтобы не остались «висящие» подписчики.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<float, float> PlayerHealthChanged; // текущее, максимум
        public static event Action PlayerDied;
        public static event Action<string> EnemyKilled;               // id типа врага
        public static event Action<bool> PauseChanged;
        public static event Action<string, float> Subtitle;           // текст, длительность
        public static event Action<bool> HitConfirmed;                // true = убийство
        public static event Action<string> QuestChanged;              // строка для HUD
        public static event Action<bool> CutsceneStateChanged;

        public static void RaisePlayerHealthChanged(float cur, float max) { PlayerHealthChanged?.Invoke(cur, max); }
        public static void RaisePlayerDied() { PlayerDied?.Invoke(); }
        public static void RaiseEnemyKilled(string id) { EnemyKilled?.Invoke(id); }
        public static void RaisePauseChanged(bool paused) { PauseChanged?.Invoke(paused); }
        public static void RaiseSubtitle(string text, float seconds) { Subtitle?.Invoke(text, seconds); }
        public static void RaiseHitConfirmed(bool kill) { HitConfirmed?.Invoke(kill); }
        public static void RaiseQuestChanged(string line) { QuestChanged?.Invoke(line); }
        public static void RaiseCutsceneState(bool playing) { CutsceneStateChanged?.Invoke(playing); }

        public static void ClearAll()
        {
            PlayerHealthChanged = null;
            PlayerDied = null;
            EnemyKilled = null;
            PauseChanged = null;
            Subtitle = null;
            HitConfirmed = null;
            QuestChanged = null;
            CutsceneStateChanged = null;
        }
    }
}
