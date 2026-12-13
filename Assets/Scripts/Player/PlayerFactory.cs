using UnityEngine;
using ArcherGame.Core;

namespace ArcherGame.Player
{
    /// <summary>Собирает персонажа-лучника из примитивов (заглушка до подключения настоящей модели).</summary>
    public static class PlayerFactory
    {
        public static ArcherController Create(Vector3 pos, ThirdPersonCamera cam)
        {
            var go = new GameObject("Player");
            go.transform.position = pos;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;

            var skin = Prims.Lit(new Color(0.85f, 0.68f, 0.55f));
            var cloth = Prims.Lit(new Color(0.18f, 0.35f, 0.2f));
            var leather = Prims.Lit(new Color(0.35f, 0.22f, 0.12f));
            var t = go.transform;
            Prims.Visual("Legs", t, Prims.Cube, leather, new Vector3(0f, 0.45f, 0f), new Vector3(0.38f, 0.9f, 0.22f), true);
            Prims.Visual("Torso", t, Prims.Cube, cloth, new Vector3(0f, 1.2f, 0f), new Vector3(0.5f, 0.6f, 0.26f), true);
            Prims.Visual("Head", t, Prims.Sphere, skin, new Vector3(0f, 1.65f, 0f), new Vector3(0.24f, 0.26f, 0.24f), true);
            Prims.Visual("Hood", t, Prims.Sphere, cloth, new Vector3(0f, 1.7f, -0.03f), new Vector3(0.28f, 0.28f, 0.28f));
            Prims.Visual("Quiver", t, Prims.Cube, leather, new Vector3(0.12f, 1.25f, -0.2f), new Vector3(0.1f, 0.5f, 0.1f));

            // лук в левой руке: три сегмента дуги + тетива
            var bow = new GameObject("Bow").transform;
            bow.SetParent(t, false);
            bow.localPosition = new Vector3(-0.35f, 1.3f, 0.35f);
            var wood = Prims.Lit(new Color(0.45f, 0.3f, 0.15f));
            Prims.Visual("BowMid", bow, Prims.Cube, wood, Vector3.zero, new Vector3(0.04f, 0.5f, 0.04f));
            var up = Prims.Visual("BowUp", bow, Prims.Cube, wood, new Vector3(0f, 0.3f, -0.05f), new Vector3(0.04f, 0.3f, 0.04f));
            up.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            var dn = Prims.Visual("BowDn", bow, Prims.Cube, wood, new Vector3(0f, -0.3f, -0.05f), new Vector3(0.04f, 0.3f, 0.04f));
            dn.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            Prims.Visual("String", bow, Prims.Cube, Prims.Lit(Color.white), new Vector3(0f, 0f, -0.1f), new Vector3(0.008f, 1.0f, 0.008f));

            var ctrl = go.AddComponent<ArcherController>();
            ctrl.cam = cam;
            ctrl.muzzleVisual = bow;
            cam.target = go.transform;
            return ctrl;
        }
    }
}
