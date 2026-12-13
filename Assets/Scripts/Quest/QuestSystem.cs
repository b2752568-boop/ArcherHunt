using System;
using System.Collections.Generic;
using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Player;

namespace ArcherGame.Quests
{
    public enum ObjectiveType { Kill, Reach, Talk }

    /// <summary>Одна цель задания. Данные отделены от прогресса — их легко вынести в ScriptableObject/JSON.</summary>
    [Serializable]
    public sealed class Objective
    {
        public ObjectiveType type;
        public string label;       // «Убить бандитов»
        public string targetId;    // id врага / NPC
        public int required = 1;
        public Vector3 position;   // для Reach
        public float radius = 4f;
        [NonSerialized] public int progress;

        public bool Done => progress >= required;
    }

    [Serializable]
    public sealed class QuestDef
    {
        public string id;
        public string title;
        public string startLine;   // реплика/субтитр при старте
        public string endLine;
        public List<Objective> objectives = new List<Objective>();
        public string nextQuestId;
    }

    /// <summary>
    /// Менеджер заданий: слушает события (убийство врага), каждые 0.25 с проверяет достижение точки,
    /// сообщает HUD через GameEvents.QuestChanged. Сохранение — PlayerPrefs (id задания + прогресс).
    /// </summary>
    public sealed class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        readonly Dictionary<string, QuestDef> _all = new Dictionary<string, QuestDef>(8);
        QuestDef _active;
        float _nextCheck;

        public QuestDef Active => _active;

        void Awake() { Instance = this; }

        void OnEnable() { GameEvents.EnemyKilled += OnEnemyKilled; }
        void OnDisable() { GameEvents.EnemyKilled -= OnEnemyKilled; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Register(QuestDef q) { _all[q.id] = q; }

        public void Begin(string id)
        {
            if (!_all.TryGetValue(id, out var q)) { Dbg.Log("Unknown quest " + id); return; }
            for (int i = 0; i < q.objectives.Count; i++) q.objectives[i].progress = 0;
            _active = q;
            if (!string.IsNullOrEmpty(q.startLine)) GameEvents.RaiseSubtitle(q.startLine, 4f);
            PlayerPrefs.SetString("archer.quest", id);
            Refresh();
        }

        /// <summary>Вызывается NPC при разговоре.</summary>
        public void NotifyTalk(string npcId)
        {
            if (_active == null) return;
            bool changed = false;
            for (int i = 0; i < _active.objectives.Count; i++)
            {
                var o = _active.objectives[i];
                if (o.type == ObjectiveType.Talk && !o.Done && o.targetId == npcId) { o.progress = o.required; changed = true; }
            }
            if (changed) AfterProgress();
        }

        void OnEnemyKilled(string enemyId)
        {
            if (_active == null) return;
            bool changed = false;
            for (int i = 0; i < _active.objectives.Count; i++)
            {
                var o = _active.objectives[i];
                if (o.type == ObjectiveType.Kill && !o.Done && (string.IsNullOrEmpty(o.targetId) || o.targetId == enemyId))
                {
                    o.progress++;
                    changed = true;
                }
            }
            if (changed) AfterProgress();
        }

        void Update()
        {
            if (_active == null || Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.25f;
            var p = ArcherController.Instance;
            if (p == null) return;
            bool changed = false;
            for (int i = 0; i < _active.objectives.Count; i++)
            {
                var o = _active.objectives[i];
                if (o.type != ObjectiveType.Reach || o.Done) continue;
                Vector3 d = p.transform.position - o.position;
                d.y = 0f;
                if (d.sqrMagnitude <= o.radius * o.radius) { o.progress = o.required; changed = true; }
            }
            if (changed) AfterProgress();
        }

        void AfterProgress()
        {
            for (int i = 0; i < _active.objectives.Count; i++)
                if (!_active.objectives[i].Done) { Refresh(); return; }

            // всё выполнено
            var finished = _active;
            if (!string.IsNullOrEmpty(finished.endLine)) GameEvents.RaiseSubtitle(finished.endLine, 4f);
            _active = null;
            if (!string.IsNullOrEmpty(finished.nextQuestId)) Begin(finished.nextQuestId);
            else GameEvents.RaiseQuestChanged("Все задания выполнены");
        }

        void Refresh()
        {
            if (_active == null) { GameEvents.RaiseQuestChanged(string.Empty); return; }
            // единичная аллокация строки при смене прогресса — не горячий путь
            var sb = new System.Text.StringBuilder(96);
            sb.Append(_active.title);
            for (int i = 0; i < _active.objectives.Count; i++)
            {
                var o = _active.objectives[i];
                sb.Append('\n').Append(o.Done ? "[x] " : "[ ] ").Append(o.label);
                if (o.required > 1) sb.Append(" (").Append(o.progress).Append('/').Append(o.required).Append(')');
            }
            GameEvents.RaiseQuestChanged(sb.ToString());
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (_active == null) return;
            Gizmos.color = Color.green;
            for (int i = 0; i < _active.objectives.Count; i++)
            {
                var o = _active.objectives[i];
                if (o.type == ObjectiveType.Reach) Gizmos.DrawWireSphere(o.position, o.radius);
            }
        }
#endif
    }
}
