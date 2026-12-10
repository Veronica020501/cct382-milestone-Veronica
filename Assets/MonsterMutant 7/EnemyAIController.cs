using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAIController : MonoBehaviour
{
    public enum AIState
    {
        Patrol,
        Alert,
        Investigate,
        Chase,
        Attack
    }

    [Header("State & References")]
    public AIState currentState = AIState.Patrol;
    public Transform player;
    public Transform[] patrolPoints;
    public Renderer telegraphRenderer; // Optional body/indicator material for visual state cue

    [Header("Movement Speeds")]
    public float patrolSpeed = 2.0f;
    public float investigateSpeed = 2.5f;
    public float chaseSpeed = 4.5f;

    [Header("Detection (FOV + LOS)")]
    public float eyeHeight = 1.6f;
    public float viewRadius = 14f;
    [Range(0f, 180f)] public float viewAngle = 90f;
    public LayerMask playerMask;
    public LayerMask obstacleMask;

    [Header("Timing & Combat")]
    public float alertDuration = 1.0f;
    public float investigateDuration = 4.0f;
    public float attackRange = 2.2f;
    public float attackCooldown = 1.4f;
    public int attackDamage = 15;

    private NavMeshAgent agent;
    private Animator animator;
    private int patrolIndex;
    private float stateTimer;
    private float nextAttackTime;
    private Vector3 lastKnownPlayerPos;
    private bool canSeePlayer;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    //private static readonly int InvestigateHash = Animator.StringToHash("Investigate");
    private static readonly int IsInvestigatingHash = Animator.StringToHash("IsInvestigating");

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        EnterState(AIState.Patrol);
    }

    void Update()
    {
        canSeePlayer = CheckLineOfSight();

        switch (currentState)
        {
            case AIState.Patrol: UpdatePatrol(); break;
            case AIState.Alert: UpdateAlert(); break;
            case AIState.Investigate: UpdateInvestigate(); break;
            case AIState.Chase: UpdateChase(); break;
            case AIState.Attack: UpdateAttack(); break;
        }

        UpdateAnimatorLocomotion();
    }

    private void EnterState(AIState newState)
    {
        currentState = newState;
        stateTimer = 0f;
        UpdateTelegraphColor(newState);

        switch (newState)
        {
            case AIState.Patrol:
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                MoveToCurrentPatrolPoint();
                break;

            case AIState.Alert:
                agent.isStopped = true;
                break;

            case AIState.Investigate:
                agent.isStopped = false;
                agent.speed = investigateSpeed;
                agent.SetDestination(lastKnownPlayerPos);
                break;

            case AIState.Chase:
                agent.isStopped = false;
                agent.speed = chaseSpeed;
                break;

            case AIState.Attack:
                agent.isStopped = true;
                break;
        }
        //if (animator != null)
        //{
        //    if (newState == AIState.Alert)
        //    {
        //        animator.ResetTrigger(InvestigateHash);
        //    }
        //    else if (newState == AIState.Investigate)
        //    {
        //        animator.SetTrigger(InvestigateHash);
        //    }
        //    else if (newState == AIState.Patrol || newState == AIState.Chase)
        //    {
        //        animator.ResetTrigger(InvestigateHash);
        //    }
        //}
        if (animator != null) animator.SetBool(IsInvestigatingHash, false);

    }

    // --- State Behaviors ---

    private void UpdatePatrol()
    {
        if (canSeePlayer)
        {
            lastKnownPlayerPos = player.position;
            EnterState(AIState.Alert);
            return;
        }

        if (patrolPoints != null && patrolPoints.Length > 0 &&
            !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            MoveToCurrentPatrolPoint();
        }
    }

    private void UpdateAlert()
    {
        FaceTarget(lastKnownPlayerPos);
        stateTimer += Time.deltaTime;

        if (canSeePlayer)
        {
            lastKnownPlayerPos = player.position;
            if (stateTimer >= alertDuration * 0.5f)
            {
                EnterState(AIState.Chase);
            }
            return;
        }

        if (stateTimer >= alertDuration)
        {
            EnterState(AIState.Investigate);
        }
    }

    //private void UpdateInvestigate()
    //{
    //    if (canSeePlayer)
    //    {
    //        lastKnownPlayerPos = player.position;
    //        EnterState(AIState.Chase);
    //        return;
    //    }

    //    if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
    //    {
    //        transform.Rotate(0f, 120f * Time.deltaTime, 0f);
    //        stateTimer += Time.deltaTime;

    //        if (stateTimer >= investigateDuration)
    //        {
    //            EnterState(AIState.Patrol);
    //        }
    //    }
    //}

    private void UpdateInvestigate()
    {
        if (canSeePlayer)
        {
            lastKnownPlayerPos = player.position;
            EnterState(AIState.Chase);
            return;
        }

        bool arrived = !agent.pathPending &&
                       agent.remainingDistance <= agent.stoppingDistance + 0.3f;

        if (animator != null) animator.SetBool(IsInvestigatingHash, arrived);

        if (arrived)
        {
            //transform.Rotate(0f, 120f * Time.deltaTime, 0f); // remove this if your clip already turns the character
            float sweep = Mathf.Sin(stateTimer * 1.5f) * 60f * Time.deltaTime * 1.5f;
            transform.Rotate(0f, sweep, 0f);
            stateTimer += Time.deltaTime;

            if (stateTimer >= investigateDuration)
            {
                EnterState(AIState.Patrol);
            }
        }
    }
    private void UpdateChase()
    {
        if (canSeePlayer)
        {
            lastKnownPlayerPos = player.position;
            agent.SetDestination(player.position);

            float distToPlayer = Vector3.Distance(transform.position, player.position);
            if (distToPlayer <= attackRange)
            {
                EnterState(AIState.Attack);
            }
        }
        else
        {
            // Player broke line of sight behind cover -> search last known position
            EnterState(AIState.Investigate);
        }
    }

    private void UpdateAttack()
    {
        FaceTarget(player.position);

        float distToPlayer = Vector3.Distance(transform.position, player.position);
        if (!canSeePlayer || distToPlayer > attackRange * 1.15f)
        {
            EnterState(canSeePlayer ? AIState.Chase : AIState.Investigate);
            return;
        }

        if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            if (animator != null) animator.SetTrigger(AttackHash);
            PerformAttack();
        }
    }

    private void PerformAttack()
    {
        if (player != null)
        {
            player.SendMessage("TakeDamage", attackDamage, SendMessageOptions.DontRequireReceiver);
        }
    }

    // --- Animation & Detection Helpers ---

    private void UpdateAnimatorLocomotion()
    {
        if (animator == null) return;

        // Normalize speed into 0 (Idle), ~0.5 (Walk), and 1.0 (Run) for the Mixamo Blend Tree
        float normalizedSpeed = agent.isStopped ? 0f : Mathf.Clamp01(agent.velocity.magnitude / chaseSpeed);
        animator.SetFloat(SpeedHash, normalizedSpeed, 0.12f, Time.deltaTime);
    }

    private void MoveToCurrentPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;
        Transform targetPoint = patrolPoints[patrolIndex];
        if (targetPoint != null)
        {
            agent.SetDestination(targetPoint.position);
        }
    }

    private void FaceTarget(Vector3 worldPos)
    {
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 10f * Time.deltaTime);
        }
    }

    private bool CheckLineOfSight()
    {
        if (player == null) return false;

        Vector3 eyeOrigin = transform.position + Vector3.up * eyeHeight;
        Vector3 targetPoint = player.position + Vector3.up * 2.0f;
        Vector3 toTarget = targetPoint - eyeOrigin;
        float distance = toTarget.magnitude;

        if (distance > viewRadius) return false;

        Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z).normalized;
        float angle = Vector3.Angle(transform.forward, flatDir);
        if (angle > viewAngle * 0.5f) return false;

        if (Physics.Raycast(eyeOrigin, toTarget.normalized, out RaycastHit hit, distance, obstacleMask | playerMask))
        {
            return ((1 << hit.collider.gameObject.layer) & playerMask) != 0;
        }

        return false;
    }

    private void UpdateTelegraphColor(AIState state)
    {
        if (telegraphRenderer == null) return;

        switch (state)
        {
            case AIState.Patrol: telegraphRenderer.material.color = Color.cyan; break;
            case AIState.Alert: telegraphRenderer.material.color = Color.yellow; break;
            case AIState.Investigate: telegraphRenderer.material.color = new Color(1f, 0.5f, 0f); break;
            case AIState.Chase: telegraphRenderer.material.color = new Color(1f, 0.25f, 0.25f); break;
            case AIState.Attack: telegraphRenderer.material.color = Color.red; break;
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + Vector3.up * eyeHeight;

        Gizmos.color = new Color(1f, 1f, 0f, 0.25f);
        Gizmos.DrawWireSphere(origin, viewRadius);

        Vector3 leftBoundary = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
        Vector3 rightBoundary = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(origin, leftBoundary * viewRadius);
        Gizmos.DrawRay(origin, rightBoundary * viewRadius);

        Vector3 attackGizmoCenter = transform.position + Vector3.up * 4f;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackGizmoCenter, attackRange);

        if (player != null)
        {
            Gizmos.color = canSeePlayer ? Color.green : Color.gray;
            Gizmos.DrawLine(origin, player.position + Vector3.up * 1.0f);
        }
    }
}