using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Player;

namespace ArcherGame.Quests
{
    /// <summary>NPC: поворачивается к игроку вблизи, произносит реплики субтитрами и уведомляет QuestManager.</summary>
    public sealed class Npc : MonoBehaviour
    {
        public string npcId = "elder";
        public string displayName = "Старейшина";
        public string[] lines = { "Привет, путник." };
        public float talkRadius = 3.2f;
        public string questToStart;      // задание, которое выдаёт NPC при первом разговоре
        public string onTalkLine;        // фраза в конце

        bool _talked;
        float _nextCheck, _nextLine;
        int _lineIdx;

        void Update()
        {
            if (Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.2f;
            var p = ArcherController.Instance;
            if (p == null || p.IsDead) return;

            Vector3 d = p.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > talkRadius * talkRadius) return;

            // красиво повернуться к игроку
            if (d.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 0.4f);

            if (!_talked && Time.time >= _nextLine)
            {
                if (_lineIdx < lines.Length)
                {
                    GameEvents.RaiseSubtitle(displayName + ": " + lines[_lineIdx], 3.2f);
                    _lineIdx++;
                    _nextLine = Time.time + 3.4f;
                }
                if (_lineIdx >= lines.Length)
                {
                    _talked = true;
                    if (!string.IsNullOrEmpty(questToStart) && QuestManager.Instance != null)
                        QuestManager.Instance.Begin(questToStart);
                    QuestManager.Instance?.NotifyTalk(npcId);
                }
            }
        }
    }
}
