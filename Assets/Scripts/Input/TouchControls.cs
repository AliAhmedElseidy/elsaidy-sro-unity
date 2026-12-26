using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Elsaidy.Sro.Controls
{
    public enum CameraMode
    {
        Mode2D = 0,
        Mode3D = 1,
        Mode3DPlus = 2
    }

    /// <summary>
    /// Mobile touch + editor mouse controls:
    /// - Left floating joystick feeds MoveVector via SetJoystickInput().
    /// - Drag anywhere else on screen for camera yaw/pitch orbit (respects CameraMode).
    /// - Two-finger pinch (or mouse wheel) for zoom.
    /// - Short tap fires OnWorldTap(screenPos) for targeting entities.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        private const string CamModePrefKey = "elsaidy_cam_mode";

        public float Yaw { get; private set; } = 0f;
        public float Pitch { get; private set; } = 18f;
        public float Distance { get; private set; } = 13.5f;
        public CameraMode Mode { get; private set; } = CameraMode.Mode3DPlus;

        [Header("Camera Orbit")]
        public float MinPitch = 8f;
        public float MaxPitch = 62f;
        public float MinDistance = 6f;
        public float MaxDistance = 36f;

        public float TouchOrbitSensitivity = 0.22f;
        public float MouseOrbitSensitivity = 0.35f;
        public float PinchZoomSpeed = 0.03f;
        public float ScrollZoomSpeed = 4.0f;

        public Vector2 MoveVector { get; private set; }
        public bool IsJoystickActive { get; private set; }
        public bool InputEnabled { get; set; }

        public event Action<Vector2> OnWorldTap;
        public event Action<CameraMode> OnCameraModeChanged;

        private int _orbitFingerId = -1;
        private Vector2 _orbitStartPos;
        private Vector2 _orbitLastPos;
        private float _orbitStartTime;
        private bool _orbitDragged;
        private float _lastPinchDist;

        private bool _mouseActive;
        private Vector2 _mouseStartPos;
        private Vector2 _mouseLastPos;
        private float _mouseStartTime;
        private bool _mouseDragged;

        private const float TapMaxMovePx = 14f;
        private const float TapMaxDurationSec = 0.35f;

        private void Awake()
        {
            int saved = PlayerPrefs.GetInt(CamModePrefKey, (int)CameraMode.Mode3DPlus);
            Mode = (CameraMode)Mathf.Clamp(saved, 0, 2);
            ApplyCameraMode();
        }

        public void CycleCameraMode()
        {
            int next = ((int)Mode + 1) % 3;
            SetCameraMode((CameraMode)next);
        }

        public void SetCameraMode(CameraMode mode)
        {
            Mode = mode;
            PlayerPrefs.SetInt(CamModePrefKey, (int)mode);
            PlayerPrefs.Save();
            ApplyCameraMode();
            OnCameraModeChanged?.Invoke(Mode);
        }

        public string GetCameraModeLabel()
        {
            switch (Mode)
            {
                case CameraMode.Mode2D: return "2D";
                case CameraMode.Mode3D: return "3D";
                default: return "3D+";
            }
        }

        private void ApplyCameraMode()
        {
            if (Mode == CameraMode.Mode2D)
            {
                Pitch = 28f;
            }
            else if (Mode == CameraMode.Mode3D)
            {
                Pitch = 20f;
            }
            else
            {
                Pitch = Mathf.Clamp(Pitch, MinPitch, MaxPitch);
            }
        }

        private void ApplyOrbitDelta(float deltaX, float deltaY, float sensitivity)
        {
            if (Mode == CameraMode.Mode2D)
            {
                Pitch = 28f;
                return;
            }

            Yaw += deltaX * sensitivity;
            if (Mode == CameraMode.Mode3D)
            {
                Pitch = 20f;
            }
            else
            {
                Pitch = Mathf.Clamp(Pitch - deltaY * sensitivity, MinPitch, MaxPitch);
            }
        }

        public void SetJoystickInput(Vector2 normalizedMove, bool active)
        {
            MoveVector = Vector2.ClampMagnitude(normalizedMove, 1f);
            IsJoystickActive = active;
        }

        public void SetCameraAngles(float yaw, float pitch, float distance)
        {
            Yaw = yaw;
            Pitch = Mathf.Clamp(pitch, MinPitch, MaxPitch);
            Distance = Mathf.Clamp(distance, MinDistance, MaxDistance);
            ApplyCameraMode();
        }

        private void Update()
        {
            if (!InputEnabled)
            {
                MoveVector = Vector2.zero;
                IsJoystickActive = false;
                _orbitFingerId = -1;
                _mouseActive = false;
                return;
            }

            if (UnityEngine.Input.touchCount > 0)
            {
                HandleTouches();
            }
            else
            {
                _orbitFingerId = -1;
                _lastPinchDist = 0f;
                HandleMouse();
            }
        }

        private void HandleTouches()
        {
            int count = UnityEngine.Input.touchCount;

            if (count >= 2)
            {
                Touch t0 = UnityEngine.Input.GetTouch(0);
                Touch t1 = UnityEngine.Input.GetTouch(1);

                // Only pinch when neither finger is strictly starting on UI (joystick uses its own handler)
                if (!IsPointerOverUi(t0.fingerId) && !IsPointerOverUi(t1.fingerId))
                {
                    float currentDist = Vector2.Distance(t0.position, t1.position);
                    if (_lastPinchDist > 0.01f)
                    {
                        float delta = currentDist - _lastPinchDist;
                        Distance = Mathf.Clamp(Distance - delta * PinchZoomSpeed, MinDistance, MaxDistance);
                    }
                    _lastPinchDist = currentDist;
                    _orbitFingerId = -1;
                    return;
                }
            }
            else
            {
                _lastPinchDist = 0f;
            }

            for (int i = 0; i < count; i++)
            {
                Touch touch = UnityEngine.Input.GetTouch(i);

                if (touch.phase == TouchPhase.Began)
                {
                    if (_orbitFingerId == -1 && !IsPointerOverUi(touch.fingerId))
                    {
                        _orbitFingerId = touch.fingerId;
                        _orbitStartPos = touch.position;
                        _orbitLastPos = touch.position;
                        _orbitStartTime = Time.unscaledTime;
                        _orbitDragged = false;
                    }
                }
                else if (touch.fingerId == _orbitFingerId)
                {
                    if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                    {
                        Vector2 delta = touch.position - _orbitLastPos;
                        _orbitLastPos = touch.position;

                        if (Vector2.Distance(touch.position, _orbitStartPos) > TapMaxMovePx)
                            _orbitDragged = true;

                        if (_orbitDragged)
                        {
                            ApplyOrbitDelta(delta.x, delta.y, TouchOrbitSensitivity);
                        }
                    }
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        if (touch.phase == TouchPhase.Ended && !_orbitDragged &&
                            (Time.unscaledTime - _orbitStartTime) <= TapMaxDurationSec)
                        {
                            OnWorldTap?.Invoke(touch.position);
                        }
                        _orbitFingerId = -1;
                    }
                }
            }
        }

        private void HandleMouse()
        {
            float scroll = UnityEngine.Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.0001f)
            {
                Distance = Mathf.Clamp(Distance - scroll * ScrollZoomSpeed, MinDistance, MaxDistance);
            }

            if (UnityEngine.Input.GetMouseButtonDown(0) && !IsPointerOverUi(-1))
            {
                _mouseActive = true;
                _mouseStartPos = UnityEngine.Input.mousePosition;
                _mouseLastPos = _mouseStartPos;
                _mouseStartTime = Time.unscaledTime;
                _mouseDragged = false;
            }
            else if (_mouseActive && UnityEngine.Input.GetMouseButton(0))
            {
                Vector2 cur = UnityEngine.Input.mousePosition;
                Vector2 delta = cur - _mouseLastPos;
                _mouseLastPos = cur;

                if (Vector2.Distance(cur, _mouseStartPos) > TapMaxMovePx)
                    _mouseDragged = true;

                if (_mouseDragged)
                {
                    ApplyOrbitDelta(delta.x, delta.y, MouseOrbitSensitivity);
                }
            }
            else if (_mouseActive && UnityEngine.Input.GetMouseButtonUp(0))
            {
                if (!_mouseDragged && (Time.unscaledTime - _mouseStartTime) <= TapMaxDurationSec)
                {
                    OnWorldTap?.Invoke(UnityEngine.Input.mousePosition);
                }
                _mouseActive = false;
            }
        }

        private static bool IsPointerOverUi(int pointerId)
        {
            if (EventSystem.current == null) return false;
            return pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject();
        }
    }
}
