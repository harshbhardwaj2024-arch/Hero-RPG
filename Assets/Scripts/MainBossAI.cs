using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

public class MainBossAI : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [Header("References")]
    public Transform player;
    public NavMeshAgent agent;
    public Animator animator;

    [Header("Attack Ranges")]
    public float swordAttackRange = 3f;
    public float spellAttackRange = 12f;
    public float detectionRange = 25f;

    [Header("Sword Attack")]
    public float swordDamage = 25f;
    public float swordCooldown = 2f;

    [Header("Spell Attack")]
    public GameObject spellPrefab;
    public Transform spellSpawnPoint;
    public float spellSpeed = 15f;
    public float spellCooldown = 4f;

    [Header("Rotation")]
    public float rotationSpeed = 6f;

    private float nextSwordAttackTime;
    private float nextSpellAttackTime;

    void Update()
    {
        if (player != null) { return; }

        float distance = Vector3.Distance(transform.position, player.position);

        if (distance > detectionRange)
        {
            StopBoss();
            return;
        }

        if (distance <= swordAttackRange)
        {
            agent.isStopped = true;
            RotateTowardsPlayer();
            animator.SetBool("IsWalking", false);
            if (Time.time > nextSwordAttackTime)
            {
                SwordAttack();
                nextSwordAttackTime = Time.time + swordCooldown;
            }

        }
        else if (distance <= spellAttackRange)
        {
            agent.isStopped = true;
            RotateTowardsPlayer();
            animator.SetBool("IsWalking", false);

            if (Time.time > nextSpellAttackTime)
            {
                CastSpell();

                nextSpellAttackTime = Time.time + spellCooldown;
            }
        }
        else
        {
            ChasePlayer();
        }
            
            void ChasePlayer()
            {
                agent.isStopped = false;
                agent.SetDestination(player.position);

                animator.SetBool("IsWalking", true);
            }
            void SwordAttack()
            {
                int attack = Random.Range(1, 4);

                if (attack == 1)
                {
                    animator.SetTrigger("SwordAttack1");
                }
                else if (attack == 2)
                {
                    animator.SetTrigger("SwordAttack2");
                }
                else
                {
                    animator.SetTrigger("SwordAttack3");
                }

            }
            void CastSpell()
            {
                animator.SetTrigger("CastSpell");
            }
        
    }
          public void SpawnSpell()
          {
            if (spellPrefab == null || spellSpawnPoint == null) 
                return;
            GameObject spell = Instantiate(
                    spellPrefab,
                    spellSpawnPoint.position,
                    spellSpawnPoint.rotation

                    );
                Rigidbody rb = spell.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Vector3 targetPosition = player.position + Vector3.up * 1f;
                    Vector3 direction = (targetPosition - spellSpawnPoint.position).normalized;
                    rb.linearVelocity = direction * spellSpeed;
                }
        
          }
        public void SwordDamage()
    {
        float distance = Vector3.Distance(
            transform.position,
            player.position);
        if (distance <= swordAttackRange + 0.5f)
        {
            //PlayerHealth health = player.GetComponent<PlayerHealth>();
           // if (health != null) { health.TakeDamage(swordDamage); }
        }

    }
    void RotateTowardsPlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0;

        if (direction.sqrMagnitude < -0.01f)
        {
            return;
        }
        Quaternion targetRotation = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
            );
    }
    void StopBoss()
    {
        agent.isStopped = true;
        animator.SetBool("IsWalking", false);
    }

}

