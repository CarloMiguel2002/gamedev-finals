using Unity.Cinemachine;
using UnityEngine;

namespace Showrunner.Player
{
    [RequireComponent(typeof(PlayerMovement))]
    [DefaultExecutionOrder(MovementOrder.CameraFov)]
    public class PlayerSpeedFov : MonoBehaviour
    {
        [SerializeField] CinemachineVirtualCameraBase followCamera;

        [SerializeField, Range(60f, 120f)] float horizontalFov = 90f;
        [SerializeField, Range(0f, 30f)] float speedKick = 12f;
        [SerializeField, Min(0f)] float smoothTime = 0.25f;
        [SerializeField, Min(0f)] float startFovSpeed = 8f;
        [SerializeField, Min(0.1f)] float fullFovSpeed = 20f;

        public float HorizontalFov
        {
            get => horizontalFov;
            set => horizontalFov = Mathf.Clamp(value, 60f, 120f);
        }

        PlayerMovement movement;
        float kick, kickVelocity;

        void Awake() => movement = GetComponent<PlayerMovement>();

        void OnDisable() => kick = kickVelocity = 0f;

        void LateUpdate()
        {
            if (!CameraUtility.TryResolve(ref followCamera)) return;

            float t = Mathf.InverseLerp(startFovSpeed, fullFovSpeed, movement.Pose.HorizontalSpeed);
            kick = Mathf.SmoothDamp(kick, speedKick * MovementUtility.SmootherStep(t), ref kickVelocity, smoothTime);

            float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
            CameraUtility.SetVerticalFov(followCamera, CameraUtility.HorizontalToVertical(horizontalFov + kick, aspect));
        }
    }
}
