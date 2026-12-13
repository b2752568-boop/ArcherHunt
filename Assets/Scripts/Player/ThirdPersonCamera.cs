using UnityEngine;
using ArcherGame.Core;

namespace ArcherGame.Player
{
    /// <summary>
    /// Камера от третьего лица через плечо. Yaw/Pitch ведёт сам игрок. При натяжении лука — приближение (FOV).
    /// SphereCast от цели к камере не даёт камере уйти в стены. Во время катсцены камера отдана режиссёру.
    /// LateUpdate — чтобы двигаться после перемещения персонажа и не дрожать.
    /// </summary>
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public float yaw, pitch = 12f;
        public float distance = 4.2f;
        public Vector3 shoulderOffset = new Vector3(0.55f, 1.6f, 0f);
        public float aimDistance = 2.4f;
        public float normalFov = 62f, aimFov = 44f;

        Camera _cam;
        float _curDist, _curFov;

        public Camera Cam => _cam;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _curDist = distance;
            _curFov = normalFov;
        }

        public void AddLook(Vector2 delta)
        {
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -25f, 60f);
        }

        void LateUpdate()
        {
            if (target == null || Cutscene.CutsceneDirector.IsPlaying) return;

            bool aiming = Player.ArcherController.Instance != null && Player.ArcherController.Instance.IsDrawing;
            float wantDist = aiming ? aimDistance : distance;
            float wantFov = aiming ? aimFov : normalFov;
            float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            _curDist = Mathf.Lerp(_curDist, wantDist, k);
            _curFov = Mathf.Lerp(_curFov, wantFov, k);
            _cam.fieldOfView = _curFov;

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + new Vector3(0f, shoulderOffset.y, 0f) + rot * new Vector3(shoulderOffset.x, 0f, 0f);
            Vector3 back = rot * Vector3.back;

            float dist = _curDist;
            if (PhysicsUtil.SphereCastIgnoring(pivot, 0.25f, back, _curDist, Physics.DefaultRaycastLayers, target, out var hit))
                dist = Mathf.Max(0.6f, hit.distance - 0.05f);

            transform.SetPositionAndRotation(pivot + back * dist, rot);
        }
    }
}
