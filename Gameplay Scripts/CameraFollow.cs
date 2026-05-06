using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollowSimple : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Positioning")]
    public Vector3 pivotOffset = new Vector3(0f, 2f, 0f);
    public float distance = 8f;
    public float minDistance = 3f;
    public float maxDistance = 18f;

    [Header("Speed / Sensitivity")]
    public float mouseSensitivity = 0.08f;
    public float touchSensitivity = 0.4f;
    public float zoomSpeed = 0.02f;
    public float followSmooth = 0.08f;

    [Header("Top-Down Yaw Follow")]
    public bool followTargetYawInTopDown = true;
    public float yawFollowSpeed = 8f;
    public float topDownYawOffset = 0f;

    [Header("Top-Down Viewport Anchor (0..1)")]
    [Range(0f, 1f)] public float topDownViewportY = 0.5f;
    [Header("Top-Down Fine Nudge (vertical only)")]
    [Range(-0.2f, 10f)] public float topDownNudgeViewportY = 0f;

    [Header("Mobile Touch Zones")]
    [Tooltip("Normalized left-edge of the camera input zone (0..1). 0.5 = right half only.")]
    [Range(0f, 1f)] public float cameraTouchZoneMinX = 0.5f;

    // runtime state
    float yaw;
    float pitch = 15f;
    float currentDistance;
    Vector3 velocity;

    Camera cam;
    bool isTopDown = false;
    bool inputEnabled = true;

    // saved state for dock/top-down
    float savedPitch, savedYaw, savedDistance;
    bool savedInputEnabled, savedOrtho;
    float savedOrthoSize;

    // fixed (dock) view
    bool fixedLock = false;
    Vector3 savedPos;
    Quaternion savedRot;

    // --- touch tracking for jitter-free pan ---
    int cameraFingerId = -1;                 // which finger controls the camera right now
    Vector2 lastCamFingerPos;                // last position of that finger

    void Start()
    {
        cam = GetComponent<Camera>();
        if (!cam) cam = Camera.main;

        if (target) yaw = target.eulerAngles.y;
        currentDistance = distance;
    }

    public void EnterDockView(Transform camAnchor, bool orthographic = true, float orthoSize = 10f)
    {
        if (!cam) cam = GetComponent<Camera>();

        savedPitch = pitch; savedYaw = yaw; savedDistance = distance;
        savedInputEnabled = inputEnabled;
        if (cam) { savedOrtho = cam.orthographic; savedOrthoSize = cam.orthographicSize; }
        savedPos = transform.position; savedRot = transform.rotation;

        inputEnabled = false;
        fixedLock = true;

        if (cam && orthographic)
        {
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
        }

        if (camAnchor)
        {
            transform.position = camAnchor.position;
            transform.rotation = camAnchor.rotation;
        }
    }

    public void ExitDockView()
    {
        if (!cam) cam = GetComponent<Camera>();

        inputEnabled = true;
        pitch = savedPitch; yaw = savedYaw; distance = savedDistance;

        if (cam)
        {
            cam.orthographic = savedOrtho;
            cam.orthographicSize = savedOrthoSize;
        }

        transform.position = savedPos;
        transform.rotation = savedRot;

        fixedLock = false;
    }

    // --------- helpers ----------
    bool InCameraZone(Vector2 screenPos)
    {
        float normX = screenPos.x / Mathf.Max(1f, (float)Screen.width);
        return normX >= cameraTouchZoneMinX;
    }

    UnityEngine.InputSystem.Controls.TouchControl FindTouchById(int id)
    {
        var ts = Touchscreen.current;
        if (ts == null) return null;
        foreach (var t in ts.touches)
            if (t.touchId.ReadValue() == id)
                return t;
        return null;
    }

    // Pick (or keep) the right-side camera finger.
    void UpdateCameraFingerSelection()
    {
        var ts = Touchscreen.current;
        if (ts == null) return;

        // Keep current finger if still valid.
        if (cameraFingerId != -1)
        {
            var tf = FindTouchById(cameraFingerId);
            if (tf != null && tf.isInProgress && InCameraZone(tf.position.ReadValue()))
                return;
            cameraFingerId = -1;
        }

        // No finger yet: choose a right-side touch (prefer newly pressed).
        UnityEngine.InputSystem.Controls.TouchControl candidate = null;
        foreach (var t in ts.touches)
        {
            if (!t.isInProgress) continue;
            var pos = t.position.ReadValue();
            if (!InCameraZone(pos)) continue;

            if (t.press.wasPressedThisFrame) { candidate = t; break; }
            if (candidate == null) candidate = t; // fallback
        }

        if (candidate != null)
        {
            cameraFingerId = candidate.touchId.ReadValue();
            lastCamFingerPos = candidate.position.ReadValue();
        }
    }
    // ----------------------------

    void Update()
    {
        // ------- MOUSE (editor) -------
        if (Mouse.current != null)
        {
            if (inputEnabled && Mouse.current.leftButton.isPressed)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                yaw += delta.x * mouseSensitivity;
                pitch -= delta.y * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, -10f, 60f);
            }

            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.0001f)
            {
                if (isTopDown && cam && cam.orthographic)
                {
                    cam.orthographicSize = Mathf.Max(0.1f, cam.orthographicSize - scroll * 0.02f);
                }
                else
                {
                    distance -= scroll * 0.5f;
                    distance = Mathf.Clamp(distance, minDistance, maxDistance);
                }
            }
        }

        // ------- TOUCH (right-side pan; can hold left joystick simultaneously) -------
        if (Touchscreen.current != null)
        {
            // 1) Maintain/choose the dedicated camera finger (right zone)
            UpdateCameraFingerSelection();

            // 2) Rotate with that finger only (prevents finger switching → no vibration)
            if (inputEnabled && cameraFingerId != -1)
            {
                var camTouch = FindTouchById(cameraFingerId);
                if (camTouch != null && camTouch.isInProgress)
                {
                    Vector2 pos = camTouch.position.ReadValue();
                    Vector2 delta = pos - lastCamFingerPos;
                    lastCamFingerPos = pos;

                    yaw += delta.x * touchSensitivity;
                    pitch -= delta.y * touchSensitivity;
                    pitch = Mathf.Clamp(pitch, -10f, 60f);
                }
            }

            // 3) Pinch zoom only if both touches are in right zone (won't conflict with left joystick)
            var ts = Touchscreen.current;
            int rightCount = 0;
            UnityEngine.InputSystem.Controls.TouchControl r0 = null, r1 = null;

            foreach (var t in ts.touches)
            {
                if (!t.isInProgress) continue;
                if (InCameraZone(t.position.ReadValue()))
                {
                    if (r0 == null) r0 = t;
                    else if (r1 == null) r1 = t;
                    rightCount++;
                    if (rightCount >= 2) break;
                }
            }

            if (rightCount >= 2 && r0 != null && r1 != null)
            {
                Vector2 prev0 = r0.position.ReadValue() - r0.delta.ReadValue();
                Vector2 prev1 = r1.position.ReadValue() - r1.delta.ReadValue();
                float prevMag = (prev0 - prev1).magnitude;

                float currMag = (r0.position.ReadValue() - r1.position.ReadValue()).magnitude;
                float diff = prevMag - currMag;

                if (isTopDown && cam && cam.orthographic)
                {
                    cam.orthographicSize = Mathf.Max(0.1f, cam.orthographicSize + diff * zoomSpeed);
                }
                else
                {
                    distance += diff * zoomSpeed;
                    distance = Mathf.Clamp(distance, minDistance, maxDistance);
                }
            }
        }
    }

    void LateUpdate()
    {
        if (fixedLock) return;
        if (!target) return;

        if (isTopDown && followTargetYawInTopDown)
        {
            float desiredYaw = target.eulerAngles.y + topDownYawOffset;
            yaw = Mathf.LerpAngle(yaw, desiredYaw, Time.deltaTime * yawFollowSpeed);
        }

        currentDistance = Mathf.Lerp(currentDistance, distance, Time.deltaTime * 8f);

        Vector3 targetPoint = target.position + pivotOffset;
        if (isTopDown)
        {
            Vector3 desiredPos = targetPoint + Vector3.up * distance;

            Quaternion topRot = Quaternion.Euler(90f, yaw, 0f);
            Vector3 camUp = topRot * Vector3.up;

            if (cam && cam.orthographic)
            {
                Vector3 vp = cam.WorldToViewportPoint(targetPoint);
                float dyVp = topDownViewportY - vp.y;
                float worldDY = dyVp * (2f * cam.orthographicSize);

                desiredPos -= camUp * worldDY;
                desiredPos += camUp * (topDownNudgeViewportY * 10f * cam.orthographicSize);
            }

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, followSmooth);
            transform.rotation = topRot;
        }
        else
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredPos = targetPoint - rot * Vector3.forward * currentDistance;

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, followSmooth);
            transform.LookAt(targetPoint);
        }
    }

    public void EnterTopDown(Transform newTarget, float height = 30f, bool orthographic = true, float orthoSize = 12f)
    {
        if (newTarget) target = newTarget;
        if (!cam) cam = GetComponent<Camera>();

        savedPitch = pitch;
        savedYaw = yaw;
        savedDistance = distance;
        savedInputEnabled = inputEnabled;
        if (cam)
        {
            savedOrtho = cam.orthographic;
            savedOrthoSize = cam.orthographicSize;
        }

        isTopDown = true;
        inputEnabled = false;           // keep orbit disabled while in top-down mode
        pitch = 89f;
        distance = Mathf.Max(1f, height);

        if (followTargetYawInTopDown && target)
            yaw = target.eulerAngles.y + topDownYawOffset;

        if (cam && orthographic)
        {
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
        }
    }

    public void ExitTopDown()
    {
        if (!isTopDown) return;

        pitch = savedPitch;
        yaw = savedYaw;
        distance = savedDistance;
        inputEnabled = savedInputEnabled;

        if (cam)
        {
            cam.orthographic = savedOrtho;
            cam.orthographicSize = savedOrthoSize;
        }

        isTopDown = false;
    }
}
