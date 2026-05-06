using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Terresquall; // Add this for Virtual Joystick support

public class BoatControllerSimple : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float turnSpeed = 60f;
    public float acceleration = 2f;
    public float deceleration = 1.5f;
    public float maxSpeed = 8f;

    [Header("Physics")]
    public float mass = 1000f;
    public float drag = 0.8f;
    public float angularDrag = 0.9f;

    [Header("Collision")]
    public float collisionBounceForce = 3f;
    public float collisionSlowdown = 0.5f;
    public LayerMask collisionLayers = -1;

    [Header("Bobbing")]
    public float bobHeight = 0.15f;
    public float bobSpeed = 1.8f;

    [Header("Input")]
    public int joystickID = 0; // ID of the joystick to use (0 for first joystick)

    [Header("Engine Stats (Auto-calculated)")]
    [SerializeField] private float currentSpeedMultiplier = 1.0f;
    [SerializeField] private float currentNoiseLevel = 0f;
    [SerializeField] private int currentPollutionPerHour = 0;

    private float baseY;
    private Vector3 velocity;
    private float currentTurnSpeed = 0f;
    private bool isColliding = false;
    private float collisionCooldown = 0f;
    private Rigidbody rb;
    
    // Engine stats cache
    private float baseMoveSpeed;
    private float baseMaxSpeed;

    // Distance tracking for engine durability
    private Vector3 lastPosition;
    private bool hasInitialPosition = false;

    // --- Add near other fields ---
    bool isDocking = false;
    Transform dockTarget;
    float dockArriveDistance = 0.35f;
    float dockMoveSpeed = 3.0f;
    float dockRotateSpeed = 140f;

    public bool IsDocked { get; private set; } = false;
    
    /// <summary>
    /// Check if the boat should be able to move (not docked and not in dock view)
    /// </summary>
    public bool CanMove()
    {
        return !IsDocked && (GameManager.Instance == null || !GameManager.Instance.IsInDockView);
    }

    // Stop all motion instantly (used on death/load safety)
    public void ForceStopMovement()
    {
        velocity = Vector3.zero;
        currentTurnSpeed = 0f;
        isDocking = false;
    }

    // Begin docking motion toward a snap point (called by GameManager)
    public void BeginDocking(Transform snapPoint, float moveSpeed = 3f, float rotateSpeed = 140f)
    {
        if (snapPoint == null) return;

        dockTarget = snapPoint;
        dockMoveSpeed = moveSpeed;
        dockRotateSpeed = rotateSpeed;

        // stop user input & velocity
        isDocking = true;
        IsDocked = false;
        velocity = Vector3.zero;
        currentTurnSpeed = 0f;
    }

    // Call to undock (GameManager will call this when leaving island UI)
    public void EndDocking()
    {
        isDocking = false;
        IsDocked = false;
    }

    void Start()
    {
        baseY = transform.position.y;

        // Cache base values before engine modifications
        baseMoveSpeed = moveSpeed;
        baseMaxSpeed = maxSpeed;

        // Add rigidbody if not present
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }

        // Configure rigidbody for boat physics
        rb.mass = mass;
        rb.linearDamping = drag;
        rb.angularDamping = angularDrag;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        // Initialize distance tracking
        lastPosition = transform.position;
        hasInitialPosition = true;

        // Calculate initial engine stats
        RefreshEngineStats();
    }

    void Update()
    {
        if (isDocking && dockTarget != null)
        {
            Vector3 previousPos = transform.position;
            transform.position = Vector3.MoveTowards(transform.position, dockTarget.position, dockMoveSpeed * Time.deltaTime);

            // Track distance during docking
            if (hasInitialPosition)
            {
                float distanceDelta = Vector3.Distance(transform.position, previousPos);
                UpdateEngineDurability(distanceDelta);
            }
            lastPosition = transform.position;

            var desiredRot = dockTarget.rotation;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRot, dockRotateSpeed * Time.deltaTime);

            var rot = transform.eulerAngles; rot.x = 0f; rot.z = 0f; transform.eulerAngles = rot;

            if (Vector3.Distance(transform.position, dockTarget.position) <= dockArriveDistance &&
                Quaternion.Angle(transform.rotation, dockTarget.rotation) <= 2f)
            {
                isDocking = false;
                IsDocked = true;
                velocity = Vector3.zero;
                currentTurnSpeed = 0f;
            }

            HandleBobbing();
            return; // skip normal control while docking
        }

        HandleInput();
        HandlePhysics();
        HandleBobbing();
        
        // Apply engine pollution over time
        ApplyEnginePollution();
    }



    void HandleInput()
    {
        // Don't allow movement if boat cannot move (docked or in dock view)
        if (!CanMove()) 
        { 
            velocity = Vector3.zero; 
            currentTurnSpeed = 0f; 
            return; 
        }

        float forwardInput = 0f;
        float turn = 0f;

        // PC controls
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) forwardInput = 1f;
            if (Keyboard.current.sKey.isPressed) forwardInput = -1f;
            if (Keyboard.current.aKey.isPressed) turn = -1f;
            if (Keyboard.current.dKey.isPressed) turn = 1f;
        }

        // Mobile controls - Touch
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            var t = Touchscreen.current.primaryTouch;
            Vector2 delta = t.delta.ReadValue();
            forwardInput = Mathf.Clamp(delta.y / 50f, -1f, 1f);
            turn = Mathf.Clamp(delta.x / 50f, -1f, 1f);
        }

        // Mobile controls - Virtual Joystick
        if (VirtualJoystick.GetAxis("Vertical", joystickID) != 0f || VirtualJoystick.GetAxis("Horizontal", joystickID) != 0f)
        {
            forwardInput = VirtualJoystick.GetAxis("Vertical", joystickID);
            turn = VirtualJoystick.GetAxis("Horizontal", joystickID);
        }

        // Apply input to physics
        if (!isColliding)
        {
            // Forward movement with momentum
            Vector3 forwardForce = transform.forward * forwardInput * moveSpeed;
            velocity += forwardForce * Time.deltaTime;

            // Clamp to max speed
            velocity = Vector3.ClampMagnitude(velocity, maxSpeed);

            // Turning with momentum
            currentTurnSpeed = Mathf.MoveTowards(currentTurnSpeed, turn * turnSpeed, turnSpeed * Time.deltaTime);
        }
    }

    void HandlePhysics()
    {
        // Apply deceleration when no input
        bool hasInput = false;

        // Check keyboard input
        if (Keyboard.current != null)
        {
            hasInput = Keyboard.current.wKey.isPressed || Keyboard.current.sKey.isPressed ||
                      Keyboard.current.aKey.isPressed || Keyboard.current.dKey.isPressed;
        }

        // Check touch input
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            hasInput = true;
        }

        // Check joystick input
        if (VirtualJoystick.GetAxis("Vertical", joystickID) != 0f || VirtualJoystick.GetAxis("Horizontal", joystickID) != 0f)
        {
            hasInput = true;
        }

        if (!hasInput)
        {
            velocity = Vector3.MoveTowards(velocity, Vector3.zero, deceleration * Time.deltaTime);
        }

        // Apply water resistance
        velocity *= (1f - drag * Time.deltaTime);

        // Move the boat
        transform.position += velocity * Time.deltaTime;
        transform.Rotate(Vector3.up, currentTurnSpeed * Time.deltaTime, Space.Self);

        // Track distance for engine durability (only when actually moving)
        if (hasInitialPosition && velocity.magnitude > 0.01f)
        {
            float distanceDelta = Vector3.Distance(transform.position, lastPosition);
            UpdateEngineDurability(distanceDelta);
            lastPosition = transform.position;
        }
        else if (!hasInitialPosition)
        {
            lastPosition = transform.position;
            hasInitialPosition = true;
        }

        // Keep boat level
        Vector3 rot = transform.eulerAngles;
        rot.x = 0f;
        rot.z = 0f;
        transform.eulerAngles = rot;

        // Update collision cooldown
        if (collisionCooldown > 0)
        {
            collisionCooldown -= Time.deltaTime;
            if (collisionCooldown <= 0)
            {
                isColliding = false;
            }
        }
    }

    void HandleBobbing()
    {
        Vector3 pos = transform.position;
        pos.y = baseY + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = pos;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collisionCooldown <= 0)
        {
            HandleCollision(collision);
        }
    }

    void HandleCollision(Collision collision)
    {
        if (collision.gameObject.CompareTag("Hazard"))
        {
            GameManager.Instance.TakeDamage(1);
        }

        // Calculate bounce direction
        Vector3 bounceDirection = Vector3.Reflect(velocity.normalized, collision.contacts[0].normal);

        // Apply bounce force
        velocity = bounceDirection * (velocity.magnitude * collisionBounceForce);

        // Slow down after collision
        velocity *= collisionSlowdown;

        // Set collision state
        isColliding = true;
        collisionCooldown = 0.5f;

        Debug.Log("Boat collided with: " + collision.gameObject.name);
    }


    void OnDrawGizmosSelected()
    {
        // Draw velocity vector
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, velocity);

        // Draw collision detection
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 1f);
    }

    // ===================== Engine System =====================
    
    /// <summary>Refresh engine stats from rig inventory and apply to boat</summary>
    public void RefreshEngineStats()
    {
        if (EngineInventoryManager.I == null) 
        {
            Debug.LogWarning("[BoatController] EngineInventoryManager.I is null!");
            return;
        }

        // Reset to base values
        currentSpeedMultiplier = 1.0f;
        currentNoiseLevel = 0f;
        currentPollutionPerHour = 0;

        // Read all engines from rig inventory
        var engines = EngineInventoryManager.I.All;
        Debug.Log($"[BoatController] Found {engines.Count} engines in rig inventory");
        
        List<int> brokenEngineIds = new List<int>();
        
        foreach (var engineItem in engines)
        {
            if (engineItem?.data == null) continue;

            // Check for broken engines and mark for removal
            if (engineItem.IsBroken())
            {
                brokenEngineIds.Add(engineItem.gridId);
                Debug.Log($"[BoatController] Engine {engineItem.data.displayName} is broken (traveled {engineItem.distanceTraveled:F2}/{engineItem.data.maxDistance:F2}) - will be removed");
                continue;
            }

            Debug.Log($"[BoatController] Processing engine: {engineItem.data.displayName} (Speed x{engineItem.data.speedMultiplier:F2}, Noise {engineItem.data.noiseLevel:F2}, Pollution {engineItem.data.pollutionPerHour}/hour, Durability: {engineItem.distanceTraveled:F2}/{engineItem.data.maxDistance:F2})");

            // Accumulate engine stats
            currentSpeedMultiplier *= engineItem.data.speedMultiplier;
            currentNoiseLevel += engineItem.data.noiseLevel;
            currentPollutionPerHour += engineItem.data.pollutionPerHour;
        }

        // Remove any broken engines found
        if (brokenEngineIds.Count > 0)
        {
            foreach (int gridId in brokenEngineIds)
            {
                EngineInventoryManager.I.RemoveByGridId(gridId);
            }
            Debug.Log($"[BoatController] Removed {brokenEngineIds.Count} broken engine(s)");
        }

        // Apply speed multiplier to boat stats
        moveSpeed = baseMoveSpeed * currentSpeedMultiplier;
        maxSpeed = baseMaxSpeed * currentSpeedMultiplier;

        Debug.Log($"[BoatController] Engine stats updated: Speed x{currentSpeedMultiplier:F2} (base: {baseMoveSpeed} -> {moveSpeed}), Noise {currentNoiseLevel:F2}, Pollution {currentPollutionPerHour}/hour");
    }

    /// <summary>Apply engine pollution to game world over time</summary>
    void ApplyEnginePollution()
    {
        if (currentPollutionPerHour <= 0) return;
        if (GameManager.Instance == null) return;

        // Convert per-hour to per-second (3600 seconds in an hour)
        float pollutionPerSecond = currentPollutionPerHour / 3600f;
        GameManager.Instance.IncreasePollution(pollutionPerSecond * Time.deltaTime);
    }

    /// <summary>Get current engine stats for UI display</summary>
    public (float speedMultiplier, float noiseLevel, int pollutionPerHour) GetEngineStats()
    {
        return (currentSpeedMultiplier, currentNoiseLevel, currentPollutionPerHour);
    }

    /// <summary>Update engine durability based on distance traveled and remove broken engines</summary>
    private void UpdateEngineDurability(float distanceDelta)
    {
        if (EngineInventoryManager.I == null || distanceDelta <= 0f) return;

        var engines = EngineInventoryManager.I.All;
        List<int> brokenEngineIds = new List<int>();

        foreach (var engineItem in engines)
        {
            if (engineItem?.data == null) continue;

            // Skip engines with infinite durability (maxDistance <= 0)
            if (engineItem.data.maxDistance <= 0f) continue;

            // Update distance traveled
            engineItem.distanceTraveled += distanceDelta;

            // Check if engine is broken
            if (engineItem.IsBroken())
            {
                brokenEngineIds.Add(engineItem.gridId);
                Debug.Log($"[BoatController] Engine {engineItem.data.displayName} has broken after traveling {engineItem.distanceTraveled:F2} units!");
            }
        }

        // Remove broken engines
        foreach (int gridId in brokenEngineIds)
        {
            EngineInventoryManager.I.RemoveByGridId(gridId);
        }

        // Refresh stats if any engines were removed
        if (brokenEngineIds.Count > 0)
        {
            RefreshEngineStats();
        }
    }
}
