using Unity.Cinemachine;
using UnityEngine;

namespace Showrunner.Player
{
    public static class CameraUtility
    {
        public static bool TryResolve(ref CinemachineVirtualCameraBase camera)
        {
            if (camera != null) return true;
            Camera main = Camera.main;
            if (main != null && main.TryGetComponent(out CinemachineBrain brain))
                camera = brain.ActiveVirtualCamera as CinemachineVirtualCameraBase;
            if (camera == null) camera = Object.FindAnyObjectByType<CinemachineVirtualCameraBase>();
            return camera != null;
        }

#pragma warning disable 0618
        public static void SetVerticalFov(CinemachineVirtualCameraBase camera, float fov)
        {
            if (camera is CinemachineCamera cam) cam.Lens.FieldOfView = fov;
            else if (camera is CinemachineVirtualCamera legacy) legacy.m_Lens.FieldOfView = fov;
        }

        public static void SetNearClip(CinemachineVirtualCameraBase camera, float near)
        {
            if (camera is CinemachineCamera cam) cam.Lens.NearClipPlane = near;
            else if (camera is CinemachineVirtualCamera legacy) legacy.m_Lens.NearClipPlane = near;
            Camera main = Camera.main;
            if (main != null) main.nearClipPlane = near;
        }
#pragma warning restore 0618

        public static float HorizontalToVertical(float horizontal, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(horizontal * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
    }
}
