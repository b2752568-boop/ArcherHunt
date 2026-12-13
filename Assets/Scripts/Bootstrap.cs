using System.Collections.Generic;
using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Combat;
using ArcherGame.Cutscene;
using ArcherGame.Enemies;
using ArcherGame.FX;
using ArcherGame.Player;
using ArcherGame.Quests;
using ArcherGame.UI;
using ArcherGame.World;

namespace ArcherGame
{
    /// <summary>
    /// Точка входа. Срабатывает автоматически при старте любой сцены (RuntimeInitializeOnLoadMethod),
    /// поэтому сцену вручную настраивать не нужно: достаточно одной пустой сцены в Build Settings.
    /// Создаёт камеру, свет, мир, игрока, квесты и запускает вступительную катсцену.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        const string RespawnKey = "archer.intro";

        ArcherController _player;
        ThirdPersonCamera _cam;
        Hud _hud;
        Vector3 _spawn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<Bootstrap>() != null) return;
            new GameObject("Bootstrap").AddComponent<Bootstrap>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            GameEvents.ClearAll();
        }

        void Start()
        {
            BuildEnvironment();
            gameObject.AddComponent<GameStateController>();
            gameObject.AddComponent<TouchInput>();
            gameObject.AddComponent<ProjectileSystem>();
            gameObject.AddComponent<BloodFx>();
            var em = gameObject.AddComponent<EnemyManager>();
            var quests = gameObject.AddComponent<QuestManager>();
            var director = gameObject.AddComponent<CutsceneDirector>();
            var world = gameObject.AddComponent<WorldStreamer>();

            // лагеря для сюжета
            world.AddCamp(new Camp { xz = new Vector2(70f, 55f), bandits = 3, archers = 1 });
            world.AddCamp(new Camp { xz = new Vector2(-110f, 140f), bandits = 3, archers = 2, brutes = 1 });

            _spawn = new Vector3(0f, WorldStreamer.Height(0f, 0f) + 0.1f, -4f);
            world.PreloadAround(_spawn, 2);

            _player = PlayerFactory.Create(_spawn, _cam);
            world.SetFocus(_player.transform);
            director.Bind(_cam.Cam);

            BuildVillage();
            RegisterQuests(quests);

            _hud = gameObject.AddComponent<Hud>();
            _hud.OnRespawnClicked = Respawn;

            // старт: интро-катсцена при первом запуске сессии
            director.PlayIntro(_spawn, () => Dbg.Log("Intro finished"));
        }

        void BuildEnvironment()
        {
            var camGo = new GameObject("MainCamera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.76f, 0.9f);
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 220f;
            camGo.AddComponent<AudioListener>();
            _cam = camGo.AddComponent<ThirdPersonCamera>();

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.85f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.None; // тени отключены ради FPS на слабых телефонах
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.55f, 0.6f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.66f, 0.78f, 0.9f);
            RenderSettings.fogStartDistance = 80f;
            RenderSettings.fogEndDistance = 200f;
        }

        void BuildVillage()
        {
            var elder = CreateNpc("Elder", new Vector3(5f, 0f, 3f), new Color(0.5f, 0.45f, 0.7f));
            var npc = elder.AddComponent<Npc>();
            npc.npcId = "elder";
            npc.displayName = "Старейшина";
            npc.lines = new[]
            {
                "Лучник! Наконец-то ты пришёл.",
                "Разбойники захватили дорогу на восток. Они грабят торговцев.",
                "Покажи им, на что способна твоя стрела.",
            };
            npc.questToStart = "q1_bandits";

            // пара домиков из примитивов
            MakeHouse(new Vector3(-9f, 0f, 6f), 0f);
            MakeHouse(new Vector3(11f, 0f, -2f), 40f);
            MakeHouse(new Vector3(-4f, 0f, 14f), 15f);
        }

        GameObject CreateNpc(string name, Vector3 xz, Color cloth)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(xz.x, WorldStreamer.Height(xz.x, xz.z), xz.z);
            var skin = Prims.Lit(new Color(0.85f, 0.7f, 0.58f));
            var c = Prims.Lit(cloth);
            Prims.Visual("Body", go.transform, Prims.Cube, c, new Vector3(0f, 0.9f, 0f), new Vector3(0.5f, 1.2f, 0.28f));
            Prims.Visual("Head", go.transform, Prims.Sphere, skin, new Vector3(0f, 1.65f, 0f), new Vector3(0.26f, 0.28f, 0.26f));
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = 0.3f; col.height = 1.8f;
            return go;
        }

        void MakeHouse(Vector3 xz, float yaw)
        {
            var g = new GameObject("House");
            g.transform.position = new Vector3(xz.x, WorldStreamer.Height(xz.x, xz.z), xz.z);
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var wall = Prims.Lit(new Color(0.72f, 0.62f, 0.45f));
            var roof = Prims.Lit(new Color(0.5f, 0.2f, 0.15f));
            var body = Prims.Visual("Walls", g.transform, Prims.Cube, wall, new Vector3(0f, 1.5f, 0f), new Vector3(5f, 3f, 4f));
            body.AddComponent<BoxCollider>();
            var r = Prims.Visual("Roof", g.transform, Prims.Cube, roof, new Vector3(0f, 3.4f, 0f), new Vector3(5.6f, 0.4f, 4.6f));
            r.transform.localRotation = Quaternion.identity;
        }

        void RegisterQuests(QuestManager q)
        {
            var q1 = new QuestDef
            {
                id = "q1_bandits",
                title = "Дорога свободы",
                startLine = "Задание: очистить дорогу от разбойников.",
                endLine = "Лагерь разбойников разгромлен!",
                nextQuestId = "q2_stronghold",
            };
            q1.objectives.Add(new Objective { type = ObjectiveType.Reach, label = "Дойти до лагеря на востоке", position = new Vector3(70f, 0f, 55f), radius = 25f });
            q1.objectives.Add(new Objective { type = ObjectiveType.Kill, label = "Убить бандитов", targetId = "", required = 4 });
            q.Register(q1);

            var q2 = new QuestDef
            {
                id = "q2_stronghold",
                title = "Крепость громил",
                startLine = "Новая цель: крепость к северо-западу.",
                endLine = "Эрдвальд свободен. Пока что...",
            };
            q2.objectives.Add(new Objective { type = ObjectiveType.Reach, label = "Найти крепость громил", position = new Vector3(-110f, 0f, 140f), radius = 25f });
            q2.objectives.Add(new Objective { type = ObjectiveType.Kill, label = "Убить громилу", targetId = "brute", required = 1 });
            q.Register(q2);
        }

        void Respawn()
        {
            EnemyManager.Instance?.ClearAll();
            _player.Respawn(_spawn);
            _hud.ResetState();
            _cam.yaw = 0f;
        }
    }
}
