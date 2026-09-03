using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public class MainBossAI : MonoBehaviour
{
    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
    private static readonly int SwordAttackHash = Animator.StringToHash("SwordAttack1");
    private static readonly int CastSpellHash = Animator.StringToHash("CastSpell");

    [Header("References")]
    public Transform player;
    public NavMeshAgent agent;
    public Animator animator;

    [Header("Attack Ranges")]
    [Min(0f)] public float swordAttackRange = 3f;
    [Min(0f)] public float spellAttackRange = 12f;
    [Min(0f)] public float detectionRange = 25f;

    [Header("Sword Attack")]
    public float swordDamage = 25f;
    [Min(0f)] public float swordCooldown = 2f;
    [Tooltip("Seconds after the sword animation begins before damage is applied.")]
    [Min(0f)] public float swordHitDelay = 0.45f;
    [Tooltip("How long movement remains locked for the complete sword animation.")]
    [Min(0.01f)] public float swordAnimationDuration = 1.15f;

    [Header("Spell Attack")]
    public GameObject spellPrefab;
    public Transform spellSpawnPoint;
    [Min(0f)] public float spellSpeed = 15f;
    [Min(0f)] public float spellCooldown = 4f;
    [Tooltip("Seconds after the casting animation begins before the projectile is released.")]
    [Min(0f)] public float spellReleaseDelay = 0.7f;
    [Tooltip("How long movement remains locked for the complete casting animation.")]
    [Min(0.01f)] public float spellAnimationDuration = 1.6f;

    [Header("Rotation")]
    [Min(0f)] public float rotationSpeed = 6f;

    private float nextSwordAttackTime;
    private float nextSpellAttackTime;
    private bool isAttacking;
    private bool spellSpawnedThisCast;
    private bool swordDamageAppliedThisAttack;
    private bool hasWalkingParameter;
    private bool hasSwordAttackParameter;
    private bool hasCastSpellParameter;
    private bool warnedAboutNavMesh;

    private void Reset()
    {
        AutoAssignReferences();
    }

    private void Awake()
    {
        AutoAssignReferences();
        CacheAnimatorParameters();
    }

    private void OnValidate()
    {
        swordAttackRange = Mathf.Max(0f, swordAttackRange);
        spellAttackRange = Mathf.Max(swordAttackRange, spellAttackRange);
        detectionRange = Mathf.Max(spellAttackRange, detectionRange);
        swordHitDelay = Mathf.Clamp(swordHitDelay, 0f, swordAnimationDuration);
        spellReleaseDelay = Mathf.Clamp(spellReleaseDelay, 0f, spellAnimationDuration);
    }

    private void OnDisable()
    {
        isAttacking = false;
        spellSpawnedThisCast = false;
        swordDamageAppliedThisAttack = false;
    }

    private void Update()
    {
        // The old condition was reversed and returned whenever a valid player existed.
        if (player == null)
        {
            TryFindPlayer();
            StopBoss();
            return;
        }

        if (agent == null || animator == null)
        {
            AutoAssignReferences();
            CacheAnimatorParameters();

            if (agent == null || animator == null)
            {
                return;
            }
        }

        if (!agent.enabled || !agent.isOnNavMesh)
        {
            SetWalking(false);

            if (!warnedAboutNavMesh)
            {
                warnedAboutNavMesh = true;
                Debug.LogWarning(
                    "[MainBossAI] The boss NavMeshAgent is not on a baked NavMesh. " +
                    "Move the boss onto the blue NavMesh surface or rebake the FINALBOSS scene.",
                    this);
            }

            return;
        }

        warnedAboutNavMesh = false;

        if (isAttacking)
        {
            StopMovement();
            RotateTowardsPlayer();
            return;
        }

        float distance = HorizontalDistanceToPlayer();

        if (distance > detectionRange)
        {
            StopBoss();
        }
        else if (distance <= swordAttackRange)
        {
            StopMovement();
            RotateTowardsPlayer();

            if (Time.time >= nextSwordAttackTime)
            {
                nextSwordAttackTime = Time.time + swordCooldown;
                StartCoroutine(SwordAttackRoutine());
            }
        }
        else if (distance <= spellAttackRange)
        {
            StopMovement();
            RotateTowardsPlayer();

            if (Time.time >= nextSpellAttackTime)
            {
                nextSpellAttackTime = Time.time + spellCooldown;
                StartCoroutine(CastSpellRoutine());
            }
        }
        else
        {
            ChasePlayer();
        }
    }

    private void AutoAssignReferences()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        if (player == null)
        {
            TryFindPlayer();
        }
    }

    private void TryFindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    private void CacheAnimatorParameters()
    {
        hasWalkingParameter = false;
        hasSwordAttackParameter = false;
        hasCastSpellParameter = false;

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == IsWalkingHash && parameter.type == AnimatorControllerParameterType.Bool)
            {
                hasWalkingParameter = true;
            }
            else if (parameter.nameHash == SwordAttackHash && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                hasSwordAttackParameter = true;
            }
            else if (parameter.nameHash == CastSpellHash && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                hasCastSpellParameter = true;
            }
        }

        if (!hasWalkingParameter || !hasSwordAttackParameter || !hasCastSpellParameter)
        {
            Debug.LogWarning(
                "[MainBossAI] The Animator Controller must contain IsWalking (Bool), " +
                "SwordAttack1 (Trigger), and CastSpell (Trigger).",
                this);
        }
    }

    private void ChasePlayer()
    {
        agent.isStopped = false;
        agent.SetDestination(player.position);
        SetWalking(true);
    }

    private IEnumerator SwordAttackRoutine()
    {
        isAttacking = true;
        swordDamageAppliedThisAttack = false;
        StopMovement();

        if (hasCastSpellParameter)
        {
            animator.ResetTrigger(CastSpellHash);
        }

        if (hasSwordAttackParameter)
        {
            animator.SetTrigger(SwordAttackHash);
        }

        yield return new WaitForSeconds(swordHitDelay);
        SwordDamage();

        float remainingAnimationTime = Mathf.Max(0f, swordAnimationDuration - swordHitDelay);
        yield return new WaitForSeconds(remainingAnimationTime);
        isAttacking = false;
    }

    private IEnumerator CastSpellRoutine()
    {
        isAttacking = true;
        spellSpawnedThisCast = false;
        StopMovement();

        if (hasSwordAttackParameter)
        {
            animator.ResetTrigger(SwordAttackHash);
        }

        if (hasCastSpellParameter)
        {
            animator.SetTrigger(CastSpellHash);
        }

        yield return new WaitForSeconds(spellReleaseDelay);

        // This also acts as a fallback when the imported clip has no SpawnSpell animation event.
        if (!spellSpawnedThisCast)
        {
            SpawnSpell();
        }

        float remainingAnimationTime = Mathf.Max(0f, spellAnimationDuration - spellReleaseDelay);
        yield return new WaitForSeconds(remainingAnimationTime);
        isAttacking = false;
    }

    // This method remains public so it can also be called by an animation event.
    public void SpawnSpell()
    {
        if (spellSpawnedThisCast || spellPrefab == null || spellSpawnPoint == null || player == null)
        {
            return;
        }

        spellSpawnedThisCast = true;
        Vector3 targetPosition = player.position + Vector3.up;
        Vector3 direction = targetPosition - spellSpawnPoint.position;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            direction = spellSpawnPoint.forward;
        }

        direction.Normalize();
        Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
        GameObject spell = Instantiate(spellPrefab, spellSpawnPoint.position, rotation);

        Fireball fireball = spell.GetComponent<Fireball>();
        if (fireball != null)
        {
            fireball.speed = spellSpeed;
            fireball.Launch(direction);
            return;
        }

        Rigidbody body = spell.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.linearVelocity = direction * spellSpeed;
        }
    }

    // This method remains public so it can also be called by an animation event.
    public void SwordDamage()
    {
        if (swordDamageAppliedThisAttack || player == null)
        {
            return;
        }

        if (HorizontalDistanceToPlayer() <= swordAttackRange + 0.5f)
        {
            swordDamageAppliedThisAttack = true;
            player.SendMessage("TakeDamage", swordDamage, SendMessageOptions.DontRequireReceiver);
        }
    }

    private float HorizontalDistanceToPlayer()
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    private void RotateTowardsPlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime);
    }

    private void StopMovement()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        SetWalking(false);
    }

    private void StopBoss()
    {
        StopMovement();
    }

    private void SetWalking(bool isWalking)
    {
        if (animator != null && hasWalkingParameter)
        {
            animator.SetBool(IsWalkingHash, isWalking);
        }
    }
}
