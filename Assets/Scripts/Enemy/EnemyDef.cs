using UnityEngine;

namespace ArcherGame.Enemies
{
    /// <summary>Конфиг типа врага (Data-driven). Создавайте ассеты: Create → ArcherGame → Enemy Def.</summary>
    [CreateAssetMenu(menuName = "ArcherGame/Enemy Def", fileName = "EnemyDef")]
    public sealed class EnemyDef : ScriptableObject
    {
        public string id = "bandit";
        public string displayName = "Бандит";
        public float maxHealth = 100f;
        public float walkSpeed = 1.6f;
        public float chaseSpeed = 4.2f;
        public float sightRange = 22f;
        public float loseRange = 32f;
        public float fovDegrees = 140f;
        public float attackRange = 1.7f;
        public float attackDamage = 12f;
        public float attackInterval = 1.2f;
        public bool ranged;
        public float rangedRange = 16f;
        public float arrowSpeed = 32f;
        public Color skin = new Color(0.8f, 0.62f, 0.5f);
        public Color cloth = new Color(0.45f, 0.18f, 0.15f);
        public float scale = 1f;

        public static EnemyDef Bandit()
        {
            var d = CreateInstance<EnemyDef>();
            d.name = "Bandit";
            return d;
        }

        public static EnemyDef Archer()
        {
            var d = CreateInstance<EnemyDef>();
            d.name = "BanditArcher";
            d.id = "bandit_archer";
            d.displayName = "Лучник-бандит";
            d.maxHealth = 70f;
            d.ranged = true;
            d.attackDamage = 9f;
            d.attackInterval = 2.2f;
            d.cloth = new Color(0.25f, 0.25f, 0.4f);
            return d;
        }

        public static EnemyDef Brute()
        {
            var d = CreateInstance<EnemyDef>();
            d.name = "Brute";
            d.id = "brute";
            d.displayName = "Громила";
            d.maxHealth = 220f;
            d.chaseSpeed = 3.4f;
            d.attackDamage = 24f;
            d.attackInterval = 1.8f;
            d.attackRange = 2.0f;
            d.scale = 1.25f;
            d.cloth = new Color(0.2f, 0.2f, 0.2f);
            return d;
        }
    }
}
