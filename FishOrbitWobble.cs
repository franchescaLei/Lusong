using UnityEngine;

/// Orbit an object around a center with bob/sway/bank,
/// no Animator required. Handles models that are not facing +Z.
[ExecuteAlways]
public class FishOrbitWobble : MonoBehaviour
{
    public enum CenterMode { UseTransform, UseParentPosition, UseInitialPosition }
    public enum AxisSpace { World, Local }
    public enum LocalAxis { PlusX, MinusX, PlusY, MinusY, PlusZ, MinusZ }

    [Header("Orbit Path")]
    public CenterMode centerMode = CenterMode.UseParentPosition;
    public Transform center;                     // when CenterMode = UseTransform
    public AxisSpace axisSpace = AxisSpace.World;
    public Vector3 orbitAxis = Vector3.up;     // axis of the circle
    [Min(0)] public float radius = 8f;
    [Min(0)] public float speedDegPerSec = 35f;
    public float startAngleDeg = 0f;

    [Header("Look & Model Orientation")]
    public bool faceAlongPath = true;             // face tangent while orbiting
    [Tooltip("Choose which LOCAL axis of your model should be considered 'forward'.")]
    public LocalAxis modelForward = LocalAxis.PlusZ;
    [Tooltip("Extra local rotation applied AFTER facing tangent (use when the file is pitched e.g., -90° X).")]
    public Vector3 modelCorrectionEuler = Vector3.zero;

    [Header("Bank / Wobble")]
    [Range(0f, 40f)] public float baseBankDeg = 10f;   // constant inward lean
    [Range(0f, 40f)] public float bankWobbleDeg = 10f;
    public float bankWobbleHz = 0.45f;
    public float bobAmplitude = 0.25f;                   // vertical bob (meters)
    public float bobHz = 0.3f;
    public float swayYawDeg = 6f;                       // small heading sway (deg)
    public float swayYawHz = 0.5f;

    [Header("Randomize")]
    public int randomSeed = 0;     // 0 = deterministic from instance id
    [Range(0, 1)] public float phaseJitter = 0.6f;

    // ---- runtime ----
    float _angle;
    float _t0;
    float _ph1, _ph2, _ph3;
    Vector3 _upWorld;                 // world up of orbit plane
    Vector3 _basisRightWorld;         // world right for circle plane
    Quaternion _forwardFix;           // rotates +Z to the chosen local forward
    Quaternion _modelExtraFix;        // extra Euler correction
    Vector3 _frozenCenter;
    bool _inited;

    void OnEnable() { Init(true); }
    void OnValidate()
    {
        radius = Mathf.Max(0, radius);
        speedDegPerSec = Mathf.Max(0, speedDegPerSec);
        bobHz = Mathf.Max(0, bobHz);
        swayYawHz = Mathf.Max(0, swayYawHz);
        bankWobbleHz = Mathf.Max(0, bankWobbleHz);
        if (!Application.isPlaying) Init(false);
    }

    void Init(bool snapNow)
    {
        // Orbit axis → world
        var axis = (orbitAxis.sqrMagnitude < 1e-6f) ? Vector3.up : orbitAxis.normalized;
        _upWorld = (axisSpace == AxisSpace.World) ? axis : transform.TransformDirection(axis);

        // Make a stable plane basis in world
        Vector3 any = (Mathf.Abs(Vector3.Dot(_upWorld, Vector3.forward)) < 0.99f) ? Vector3.forward : Vector3.right;
        _basisRightWorld = Vector3.Cross(_upWorld, any).normalized;
        if (_basisRightWorld.sqrMagnitude < 1e-6f) _basisRightWorld = Vector3.right;

        // Forward axis correction (+Z -> your chosen local axis)
        _forwardFix = Quaternion.FromToRotation(Vector3.forward, GetLocalAxisVector(modelForward));
        _modelExtraFix = Quaternion.Euler(modelCorrectionEuler);

        // Random phases
        int seed = (randomSeed != 0) ? randomSeed : GetInstanceID();
        var rng = new System.Random(seed);
        float R() => (float)rng.NextDouble(); // 0..1
        _ph1 = (R() * 2f - 1f) * phaseJitter * Mathf.PI * 2f;
        _ph2 = (R() * 2f - 1f) * phaseJitter * Mathf.PI * 2f;
        _ph3 = (R() * 2f - 1f) * phaseJitter * Mathf.PI * 2f;
        _t0 = R() * 1000f;

        if (centerMode == CenterMode.UseInitialPosition) _frozenCenter = transform.position;

        _angle = startAngleDeg;
        if (snapNow) SnapToCircle();
        _inited = true;
    }

    void Update()
    {
        if (!_inited) Init(true);

        _angle = Mathf.Repeat(_angle + speedDegPerSec * Time.deltaTime, 360f);

        Vector3 c = GetCenter();
        Quaternion rotAroundUp = Quaternion.AngleAxis(_angle, _upWorld);
        Vector3 onCircle = rotAroundUp * (_basisRightWorld * radius);

        float t = (Application.isPlaying ? Time.time : Time.realtimeSinceStartup) + _t0;
        float bob = bobAmplitude * Mathf.Sin((t * Mathf.PI * 2f * bobHz) + _ph1);

        transform.position = c + onCircle + _upWorld * bob;

        if (faceAlongPath)
        {
            Vector3 tangent = Vector3.Cross(_upWorld, onCircle).normalized;
            float yaw = swayYawDeg * Mathf.Sin((t * Mathf.PI * 2f * swayYawHz) + _ph2);
            float roll = baseBankDeg + bankWobbleDeg * Mathf.Sin((t * Mathf.PI * 2f * bankWobbleHz) + _ph3);

            // Look along tangent with world up, add yaw around up, then roll around local forward
            Quaternion look = Quaternion.LookRotation(tangent, _upWorld);
            Quaternion yawQ = Quaternion.AngleAxis(yaw, _upWorld);
            Quaternion rollQ = Quaternion.AngleAxis(roll, Vector3.forward);

            // Apply model forward fix and extra local correction last
            transform.rotation = look * yawQ * rollQ * _forwardFix * _modelExtraFix;
        }
    }

    void SnapToCircle()
    {
        Vector3 c = GetCenter();
        Quaternion rotAroundUp = Quaternion.AngleAxis(_angle, _upWorld);
        Vector3 onCircle = rotAroundUp * (_basisRightWorld * radius);
        transform.position = c + onCircle;

        if (faceAlongPath)
        {
            Vector3 tangent = Vector3.Cross(_upWorld, onCircle).normalized;
            transform.rotation = Quaternion.LookRotation(tangent, _upWorld)
                               * Quaternion.AngleAxis(baseBankDeg, Vector3.forward)
                               * _forwardFix * _modelExtraFix;
        }
    }

    Vector3 GetCenter()
    {
        switch (centerMode)
        {
            case CenterMode.UseTransform: return center ? center.position : transform.position;
            case CenterMode.UseParentPosition: return transform.parent ? transform.parent.position : transform.position;
            case CenterMode.UseInitialPosition: return _frozenCenter;
            default: return transform.position;
        }
    }

    // Local basis vectors (in object local space)
    static Vector3 GetLocalAxisVector(LocalAxis a)
    {
        switch (a)
        {
            case LocalAxis.PlusX: return Vector3.right;
            case LocalAxis.MinusX: return Vector3.left;
            case LocalAxis.PlusY: return Vector3.up;
            case LocalAxis.MinusY: return Vector3.down;
            case LocalAxis.PlusZ: return Vector3.forward;
            case LocalAxis.MinusZ: return Vector3.back;
            default: return Vector3.forward;
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!enabled) return;
        Vector3 c = GetCenter();
        Vector3 n = (axisSpace == AxisSpace.World)
            ? (orbitAxis.sqrMagnitude < 1e-6f ? Vector3.up : orbitAxis.normalized)
            : transform.TransformDirection((orbitAxis.sqrMagnitude < 1e-6f ? Vector3.up : orbitAxis.normalized));

        UnityEditor.Handles.color = new Color(0f, 1f, 1f, 0.6f);
        UnityEditor.Handles.DrawWireDisc(c, n, radius);
    }
#endif
}
