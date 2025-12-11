using UnityEngine;
using System.Linq;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class GostIA_Controller : MonoBehaviour
{
    // Detection
    [Header("Detection")]
    public float radiusDetection = 10f;
    [Range(0f, 180f)] public float fieldOfView = 120f;
    public LayerMask layerDetection;
    public LayerMask obstacleMask;

    // Combat / end
    [Header("Kill / Game Over")]
    public float killDistance = 1.5f;

    // Movement
    [Header("Movement")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float waypointReachThreshold = 0.3f;
    public float waitAtWaypointSeconds = 1f;

    // Patrol points
    [Header("Patrol")]
    public Transform[] waypoints;

    // Loss handling
    [Header("Loss Handling")]
    public float lossTimeout = 3f;
    public float moveToPointDuration = 5f; // Temps avant de retourner en patrouille

    private Transform player;
    private GostIA_Movement gostMovement;
    private bool playerDetected;
    private NavMeshAgent agent;

    private int currentWaypointIndex = 0;
    private float waitTimer = 0f;
    private float lastSeenTime = -999f;
    private float moveToPointTimer = 0f;
    private Vector3 targetPoint;

    public enum GhostState { Patrol, Chase, MoveToPoint }
    private GhostState state = GhostState.Patrol;

    private Animator animator;

    private GameManager gameManager;

    void Start()
    {
        gostMovement = GetComponent<GostIA_Movement>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
        agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.speed = patrolSpeed;
            agent.stoppingDistance = waypointReachThreshold;
            agent.autoBraking = true;
        }
        SetState(GhostState.Patrol);
        animator = GetComponent<Animator>();
        gameManager = FindObjectOfType<GameManager>();
    }

    void Update()
    {
        DetectPlayer();

        // State transitions
        if (state != GhostState.MoveToPoint) // Ne pas changer d'état si en MoveToPoint
        {
            if (playerDetected)
            {
                lastSeenTime = Time.time;
                SetState(GhostState.Chase);
            }
            else
            {
                if (Time.time - lastSeenTime > lossTimeout)
                    SetState(GhostState.Patrol);
            }
        }

        // Actions per state
        switch (state)
        {
            case GhostState.Patrol:
                PatrolUpdate();
                break;
            case GhostState.Chase:
                ChaseUpdate();
                break;
            case GhostState.MoveToPoint:
                MoveToPointUpdate();
                break;
        }

        if (gostMovement != null) gostMovement.enabled = false;
    }

    void DetectPlayer()
    {
        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > radiusDetection)
        {
            playerDetected = false;
            return;
        }

        Vector3 toPlayer = (player.position - transform.position).normalized;
        float angle = Vector3.Angle(transform.forward, toPlayer);
        if (angle > fieldOfView * 0.5f)
        {
            playerDetected = false;
            return;
        }

        int combinedMask = obstacleMask.value | layerDetection.value;
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, toPlayer, out RaycastHit hit, radiusDetection, combinedMask))
        {
            playerDetected = hit.transform.CompareTag("Player");
        }
        else
        {
            playerDetected = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radiusDetection);
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
        Vector3 left = Quaternion.Euler(0f, -fieldOfView * 0.5f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, fieldOfView * 0.5f, 0f) * transform.forward;
        Gizmos.DrawLine(transform.position, transform.position + left * radiusDetection);
        Gizmos.DrawLine(transform.position, transform.position + right * radiusDetection);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Player entered detection zone.");
            playerDetected = true;
        }
    }

    void PatrolUpdate()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        if (agent != null)
        {
            agent.speed = patrolSpeed;

            if (!agent.hasPath || agent.remainingDistance <= waypointReachThreshold)
            {
                if (waitTimer <= 0f)
                {
                    waitTimer = waitAtWaypointSeconds;
                }
                else
                {
                    waitTimer -= Time.deltaTime;
                    if (waitTimer <= 0f)
                    {
                        currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                        agent.stoppingDistance = waypointReachThreshold;
                        agent.SetDestination(waypoints[currentWaypointIndex].position);
                    }
                    if (animator != null) animator.SetBool("IsWalking", false);
                }
            }
            else
            {
                if (animator != null) animator.SetBool("IsWalking", true);
            }
        }
        else
        {
            Transform target = waypoints[currentWaypointIndex];
            MoveTowards(target.position, patrolSpeed);
            if (animator != null) animator.SetBool("IsWalking", true);

            float dist = Vector3.Distance(transform.position, target.position);
            if (dist <= waypointReachThreshold)
            {
                if (waitTimer <= 0f)
                {
                    waitTimer = waitAtWaypointSeconds;
                }
                else
                {
                    waitTimer -= Time.deltaTime;
                    if (waitTimer <= 0f)
                    {
                        currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                    }
                }
            }
        }
    }

    void ChaseUpdate()
    {
        if (agent != null)
        {
            agent.speed = chaseSpeed;
            agent.stoppingDistance = 0f;
            agent.SetDestination(player.position);
            if (animator != null) animator.SetBool("IsWalking", true);
        }
        else
        {
            MoveTowards(player.position, chaseSpeed);
            if (animator != null) animator.SetBool("IsWalking", true);

            Vector3 dir = (player.position - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
            }
        }

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist <= killDistance)
        {
            if (gameManager != null)
            {
                gameManager.triggerGameOver();

                // Restart the level after game over and 5 seconds
                Invoke("RestartLevel", 5f);
            }
            Debug.Log("Player killed by ghost.");
        }
    }

    void MoveToPointUpdate()
    {
        moveToPointTimer += Time.deltaTime;

        if (agent != null)
        {
            agent.speed = chaseSpeed;
            agent.stoppingDistance = 0.5f;
            agent.SetDestination(targetPoint);
            if (animator != null) animator.SetBool("IsWalking", true);
        }
        else
        {
            MoveTowards(targetPoint, chaseSpeed);
            if (animator != null) animator.SetBool("IsWalking", true);

            Vector3 dir = (targetPoint - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
            }
        }

        // Retour en patrouille après le timer
        if (moveToPointTimer >= moveToPointDuration)
        {
            Debug.Log("Timer écoulé, retour en patrouille");
            SetState(GhostState.Patrol);
        }
    }

    void MoveTowards(Vector3 targetPos, float speed)
    {
        Vector3 pos = transform.position;
        Vector3 to = (targetPos - pos);
        to.y = 0f;
        Vector3 step = to.normalized * speed * Time.deltaTime;

        if (step.sqrMagnitude > to.sqrMagnitude)
            step = to;

        transform.position = pos + step;
    }

    public void SetState(GhostState newState)
    {
        if (state == newState) return;
        
        Debug.Log($"Ghost {gameObject.name} changing state from {state} to {newState}");
        state = newState;
        waitTimer = 0f;

        if (agent != null)
        {
            if (state == GhostState.Patrol && waypoints != null && waypoints.Length > 0)
            {
                agent.speed = patrolSpeed;
                agent.stoppingDistance = waypointReachThreshold;
                agent.SetDestination(waypoints[currentWaypointIndex].position);
            }
            else if (state == GhostState.Chase)
            {
                agent.speed = chaseSpeed;
                agent.stoppingDistance = 0f;
                agent.SetDestination(player.position);
            }
            else if (state == GhostState.MoveToPoint)
            {
                moveToPointTimer = 0f;
                agent.speed = chaseSpeed;
                agent.stoppingDistance = 0.5f;
                agent.SetDestination(targetPoint);
            }
        }
        else
        {
            if (state == GhostState.MoveToPoint)
            {
                moveToPointTimer = 0f;
            }
        }
    }

    public void MoveToPoint(Vector3 point)
    {
        targetPoint = point;
        SetState(GhostState.MoveToPoint);
        Debug.Log($"Ghost {gameObject.name} moving to point: {point}");
    }

    void RestartLevel()
    {
        SceneManager.LoadScene("SampleScene");
    }
}