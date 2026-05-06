using UnityEngine;
using System.Collections;

/// <summary>
/// Controls individual creature behavior in the survival system.
/// Handles movement, stalking, attacking, and disappearing.
/// Uses collision detection to damage the boat's existing lives system.
/// </summary>
public class SurvivalCreature : MonoBehaviour
{
    public enum BehaviorType
    {
        Observe,           // Just observe, then disappear
        StalkThenAttack,   // Stalk for a while, then attack once
        DirectAttack       // Attack immediately after spawning
    }
    
    [Header("Creature Settings")]
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float observeRange = 8f; // Distance to maintain while observing
    [SerializeField] private float disappearTime = 2f;
    [SerializeField] private int damageAmount = 1; // Damage to boat lives
    
    [Header("Visual Effects")]
    [SerializeField] private GameObject attackEffect;
    [SerializeField] private GameObject disappearEffect;
    
    [Header("Collision")]
    [SerializeField] private bool isTrigger = true; // Use trigger collider for collision detection
    
    
    private BehaviorType currentBehavior;
    private float behaviorTimer;
    private float movementSpeed;
    private float observeTime; // Store the observe time for this creature
    private float stalkTime; // Store the stalk time for this creature
    private Transform boatTransform;
    private bool hasAttacked = false;
    private bool isDisappearing = false;
    private Collider creatureCollider;
    
    // State tracking
    private enum CreatureState
    {
        Surfacing,
        MovingToBoat,
        Observing,
        Stalking,
        Attacking,
        Disappearing
    }
    
    private CreatureState currentState = CreatureState.Surfacing;
    
    void Start()
    {
        // Find the boat
        var gameManager = GameManager.Instance;
        if (gameManager != null && gameManager.player != null)
        {
            boatTransform = gameManager.player.transform;
        }
        else
        {
            Debug.LogWarning("[SurvivalCreature] Could not find boat transform!");
            Destroy(gameObject);
            return;
        }
        
        // Set up collider for collision detection
        SetupCollider();
        
        // Start surfacing from below water
        StartCoroutine(SurfaceFromBelow());
    }
    
    void SetupCollider()
    {
        // Get or add a collider
        creatureCollider = GetComponent<Collider>();
        if (creatureCollider == null)
        {
            // Add a sphere collider by default
            creatureCollider = gameObject.AddComponent<SphereCollider>();
        }
        
        // Set as trigger for collision detection
        creatureCollider.isTrigger = isTrigger;
        
        // Set collision layer to avoid conflicts
        gameObject.layer = LayerMask.NameToLayer("Default"); // Adjust as needed
        
        Debug.Log("[SurvivalCreature] Collider setup complete");
    }
    
    void Update()
    {
        if (isDisappearing) return;
        
        // Update behavior timer
        behaviorTimer -= Time.deltaTime;
        
        // Handle state transitions
        HandleStateTransitions();
    }
    
    void HandleStateTransitions()
    {
        switch (currentState)
        {
            case CreatureState.Surfacing:
                // Surfacing is handled in the SurfaceFromBelow coroutine
                break;
                
            case CreatureState.MovingToBoat:
                // Check if we're close enough to the boat
                float requiredDistance = (currentBehavior == BehaviorType.Observe || currentBehavior == BehaviorType.StalkThenAttack) ? observeRange : attackRange;
                if (Vector3.Distance(transform.position, boatTransform.position) <= requiredDistance)
                {
                    TransitionToBehavior();
                }
                break;
                
            case CreatureState.Observing:
                // Face the boat while observing
                FaceBoat();
                if (behaviorTimer <= 0)
                {
                    StartDisappearing();
                }
                break;
                
            case CreatureState.Stalking:
                // Follow the boat while stalking
                FollowBoat();
                if (behaviorTimer <= 0)
                {
                    StartAttacking();
                }
                break;
                
            case CreatureState.Attacking:
                // Attack only happens on collision, not timer
                // Keep moving toward boat until collision occurs
                break;
        }
    }
    
    void TransitionToBehavior()
    {
        switch (currentBehavior)
        {
            case BehaviorType.Observe:
                currentState = CreatureState.Observing;
                // Stop moving towards boat - just observe from current position
                StopCoroutine(MoveTowardsBoat());
                // Start the observation timer now that we're actually observing
                behaviorTimer = observeTime;
                Debug.Log("[SurvivalCreature] Started observing boat from distance");
                break;
                
            case BehaviorType.StalkThenAttack:
                currentState = CreatureState.Stalking;
                // Start the stalking timer now that we're actually stalking
                behaviorTimer = stalkTime;
                Debug.Log("[SurvivalCreature] Started stalking boat");
                break;
                
            case BehaviorType.DirectAttack:
                StartAttacking();
                break;
        }
    }
    
    void StartAttacking()
    {
        currentState = CreatureState.Attacking;
        Debug.Log("[SurvivalCreature] Started attacking boat - rushing toward collision");
        
        // Face the boat
        Vector3 directionToBoat = (boatTransform.position - transform.position).normalized;
        transform.rotation = Quaternion.LookRotation(directionToBoat);
        
        // Start moving toward boat at high speed for attack
        StartCoroutine(AttackRush());
    }
    
    void PerformAttack()
    {
        if (hasAttacked) return;
        
        hasAttacked = true;
        
        Debug.Log("[SurvivalCreature] Attacking boat!");
        
        // Play attack effect
        if (attackEffect != null)
        {
            Instantiate(attackEffect, transform.position, transform.rotation);
        }
        
        // Play BoatCrash sound effect
        PlayBoatCrashSound();
        
        // Trigger boat shaking physics
        TriggerBoatShake();
        
        // Deal damage to boat using existing lives system
        DealDamageToBoat();
        
        // Start disappearing immediately after attack
        StartDisappearing();
    }
    
    void DealDamageToBoat()
    {
        // Use GameManager's existing TakeDamage method
        var gameManager = GameManager.Instance;
        if (gameManager != null)
        {
            gameManager.TakeDamage(damageAmount);
            Debug.Log($"[SurvivalCreature] Dealt {damageAmount} damage to boat. Lives remaining: {gameManager.currentLives}");
        }
        else
        {
            Debug.LogWarning("[SurvivalCreature] GameManager not found - cannot deal damage");
        }
    }
    
    void PlayBoatCrashSound()
    {
        // Play BoatCrash sound effect using SoundEffectsManager
        var soundEffectsManager = SoundEffectsManager.Instance;
        if (soundEffectsManager != null)
        {
            soundEffectsManager.PlaySoundEffect("BoatCrash");
            Debug.Log("[SurvivalCreature] Playing BoatCrash sound effect");
        }
        else
        {
            Debug.LogWarning("[SurvivalCreature] SoundEffectsManager not found - cannot play BoatCrash sound");
        }
    }
    
    void TriggerBoatShake()
    {
        // Get the boat controller to apply collision-like physics
        var boatController = boatTransform.GetComponent<BoatControllerSimple>();
        if (boatController != null)
        {
            // Apply a small bounce force to simulate collision
            Vector3 attackDirection = (boatTransform.position - transform.position).normalized;
            float shakeForce = 2f; // Similar to collisionBounceForce but smaller
            
            // Use reflection to get the boat to shake away from the creature
            Vector3 shakeDirection = Vector3.Reflect(attackDirection, Vector3.up);
            shakeDirection.y = 0; // Keep it horizontal
            
            // Apply the shake force to the boat's velocity
            var rb = boatTransform.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity += shakeDirection * shakeForce;
                Debug.Log("[SurvivalCreature] Applied boat shake force");
            }
        }
        else
        {
            Debug.LogWarning("[SurvivalCreature] BoatController not found - cannot apply shake physics");
        }
    }
    
    void FaceBoat()
    {
        // Make creature face the boat while observing
        if (boatTransform != null)
        {
            Vector3 directionToBoat = (boatTransform.position - transform.position).normalized;
            if (directionToBoat != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToBoat);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 2f);
            }
        }
    }
    
    void FollowBoat()
    {
        // Follow the boat while maintaining observation distance
        if (boatTransform != null)
        {
            Vector3 directionToBoat = (boatTransform.position - transform.position).normalized;
            float distanceToBoat = Vector3.Distance(transform.position, boatTransform.position);
            
            // If we're too far, move closer
            if (distanceToBoat > observeRange + 1f) // Add small buffer
            {
                // Move towards boat
                transform.position += directionToBoat * movementSpeed * Time.deltaTime;
            }
            // If we're too close, move away
            else if (distanceToBoat < observeRange - 1f) // Add small buffer
            {
                // Move away from boat
                transform.position -= directionToBoat * movementSpeed * Time.deltaTime;
            }
            // If we're at the right distance, match boat's speed
            else
            {
                // Get boat's velocity to match its movement
                var boatRb = boatTransform.GetComponent<Rigidbody>();
                if (boatRb != null)
                {
                    // Match boat's horizontal movement
                    Vector3 boatVelocity = boatRb.linearVelocity;
                    boatVelocity.y = 0; // Keep creature at water level
                    transform.position += boatVelocity * Time.deltaTime;
                }
            }
            
            // Face the boat while following
            if (directionToBoat != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToBoat);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 2f);
            }
        }
    }
    
    // Collision detection for attacks
    void OnTriggerEnter(Collider other)
    {
        if (isDisappearing || hasAttacked) return;
        
        // Check if we collided with the boat
        if (other.transform == boatTransform)
        {
            Debug.Log("[SurvivalCreature] Collided with boat!");
            
            // Attack on collision if we're in attacking state
            if (currentState == CreatureState.Attacking)
            {
                PerformAttack();
            }
        }
    }
    
    void StartDisappearing()
    {
        if (isDisappearing) return;
        
        isDisappearing = true;
        currentState = CreatureState.Disappearing;
        
        Debug.Log("[SurvivalCreature] Starting to disappear");
        
        // Play disappear effect
        if (disappearEffect != null)
        {
            Instantiate(disappearEffect, transform.position, transform.rotation);
        }
        
        // Start disappear animation/coroutine
        StartCoroutine(DisappearCoroutine());
    }
    
    IEnumerator DisappearCoroutine()
    {
        // Sink down a little then disappear immediately when below water
        float sinkDistance = 1f; // Only sink 1 unit down
        float sinkDuration = 0.5f; // Quick sink
        Vector3 originalPosition = transform.position;
        Vector3 sinkTarget = originalPosition + Vector3.down * sinkDistance;
        
        for (float t = 0; t < sinkDuration; t += Time.deltaTime)
        {
            float progress = t / sinkDuration;
            // Sink down smoothly
            transform.position = Vector3.Lerp(originalPosition, sinkTarget, progress);
            
            // Check if creature is below water level (assuming water is at y=0)
            if (transform.position.y <= 0f)
            {
                // Disappear immediately when below water
                Destroy(gameObject);
                yield break;
            }
            
            yield return null;
        }
        
        // If we reach here, destroy the creature
        Destroy(gameObject);
    }
    
    IEnumerator DisappearAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartDisappearing();
    }
    
    IEnumerator SurfaceFromBelow()
    {
        // Store the final position (current spawn position)
        Vector3 finalPosition = transform.position;
        
        // Start from below water (assuming water level is at y=0)
        Vector3 startPosition = finalPosition + Vector3.down * 3f; // Start 3 units below
        transform.position = startPosition;
        
        // Surface up to final position
        float surfaceDuration = 1.5f; // Time to surface
        float elapsedTime = 0f;
        
        while (elapsedTime < surfaceDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / surfaceDuration;
            
            // Smooth surfacing animation
            transform.position = Vector3.Lerp(startPosition, finalPosition, progress);
            
            yield return null;
        }
        
        // Ensure we're at the exact final position
        transform.position = finalPosition;
        
        // Now start moving towards the boat
        currentState = CreatureState.MovingToBoat;
        StartCoroutine(MoveTowardsBoat());
        
        Debug.Log("[SurvivalCreature] Surfaced and ready to move toward boat");
    }
    
    IEnumerator MoveTowardsBoat()
    {
        while (currentState == CreatureState.MovingToBoat && boatTransform != null)
        {
            Vector3 directionToBoat = (boatTransform.position - transform.position).normalized;
            
            // Move towards boat
            transform.position += directionToBoat * movementSpeed * Time.deltaTime;
            
            // Face movement direction
            if (directionToBoat != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(directionToBoat);
            }
            
            yield return null;
        }
    }
    
    IEnumerator AttackRush()
    {
        // Rush toward the boat at high speed for attack
        float attackSpeed = movementSpeed * 3f; // 3x faster for attack
        
        while (currentState == CreatureState.Attacking && boatTransform != null)
        {
            Vector3 directionToBoat = (boatTransform.position - transform.position).normalized;
            
            // Rush towards boat at high speed
            transform.position += directionToBoat * attackSpeed * Time.deltaTime;
            
            // Face movement direction
            if (directionToBoat != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(directionToBoat);
            }
            
            yield return null;
        }
    }
    
    /// <summary>
    /// Called by SurvivalManager to configure this creature's behavior
    /// </summary>
    public void SetBehavior(BehaviorType behavior, float timer, float speed)
    {
        currentBehavior = behavior;
        movementSpeed = speed;
        
        // Store the timer value for this creature's behavior
        switch (behavior)
        {
            case BehaviorType.Observe:
                observeTime = timer;
                break;
            case BehaviorType.StalkThenAttack:
                stalkTime = timer;
                break;
            case BehaviorType.DirectAttack:
                // No timer needed for direct attack - attacks on collision
                break;
        }
        
        Debug.Log($"[SurvivalCreature] Set behavior: {behavior}, timer: {timer}, speed: {speed}");
    }
    
    /// <summary>
    /// Called by SurvivalManager to make creature disappear
    /// </summary>
    public void Disappear()
    {
        StartDisappearing();
    }
    
    void OnDrawGizmosSelected()
    {
        // Draw attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        // Draw movement direction
        if (boatTransform != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, boatTransform.position);
        }
    }
}
