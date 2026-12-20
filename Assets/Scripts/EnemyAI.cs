using UnityEngine;
using UnityEngine.AI;

// A guard that walks along a patrol route.
// If he SEES the player he chases him. If he touches the player, the player is caught (game over).
// He "sees" the player when: the player is on the same floor, close enough, in front of him,
// and no obstacle is in between (checked with a raycast). So the player can HIDE behind obstacles.
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    public DeliveryManager manager;
    public Animator animator;
    public Vector3[] patrolPoints;        // the route he walks (set in the Inspector)

    public float patrolSpeed = 2.5f;
    public float chaseSpeed = 4.2f;       // slower than the player (5), so you can escape
    public float viewDistance = 12f;
    public float viewAngle = 55f;         // how far left/right of "forward" he can see
    public float hearDistance = 2.5f;     // this close he notices you even from behind
    public float catchDistance = 1.2f;
    public float searchTime = 3f;         // after losing you he searches this long
    public float waitAtPoint = 1.5f;      // pause at each patrol point

    private NavMeshAgent agent;
    private Transform player;
    private Renderer marker;              // ball above his head: yellow = patrol, red = chasing, blue = stunned
    private int pointIndex;
    private bool waiting;
    private float waitUntil;
    private bool chasing;
    private Vector3 lastSeenPosition;
    private float giveUpTime;
    private float stunUntil;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        player = manager.player;

        // the coloured ball above his head
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(ball.GetComponent<Collider>());
        ball.transform.SetParent(transform, false);
        ball.transform.localPosition = new Vector3(0f, 2.3f, 0f);
        ball.transform.localScale = Vector3.one * 0.3f;
        marker = ball.GetComponent<Renderer>();

        if (patrolPoints.Length > 0) agent.SetDestination(patrolPoints[0]);
    }

    private void Update()
    {
        animator.SetFloat("Speed", agent.velocity.magnitude);

        // stunned by a thrown kite: stand still
        if (Time.time < stunUntil)
        {
            agent.isStopped = true;
            animator.SetFloat("Speed", 0f);
            marker.material.color = Color.cyan;
            return;
        }
        agent.isStopped = false;

        if (CanSeePlayer())
        {
            if (!chasing) manager.Announce("SPOTTED! RUN AND HIDE!", new Color(1f, 0.25f, 0.2f));
            chasing = true;
            lastSeenPosition = player.position;
            giveUpTime = Time.time + searchTime;
        }

        if (chasing) Chase();
        else Patrol();
    }

    private void Chase()
    {
        marker.material.color = Color.red;
        agent.speed = chaseSpeed;
        agent.SetDestination(lastSeenPosition);   // he runs to where he last saw you

        if (IsOnMyFloor() && FlatDistance(transform.position, player.position) <= catchDistance)
        {
            manager.PlayerCaught();
            return;
        }

        // he lost you for a few seconds: go back to the patrol route
        if (Time.time > giveUpTime)
        {
            chasing = false;
            waiting = false;
            manager.Announce("You lost him...", new Color(0.6f, 1f, 0.6f));
            if (patrolPoints.Length > 0) agent.SetDestination(patrolPoints[pointIndex]);
        }
    }

    private void Patrol()
    {
        marker.material.color = Color.yellow;
        agent.speed = patrolSpeed;
        if (patrolPoints.Length == 0) return;

        // still walking to the point
        if (agent.pathPending || agent.remainingDistance > 0.5f) return;

        // arrived: wait a moment, then go to the next point
        if (!waiting)
        {
            waiting = true;
            waitUntil = Time.time + waitAtPoint;
        }
        else if (Time.time >= waitUntil)
        {
            waiting = false;
            pointIndex = (pointIndex + 1) % patrolPoints.Length;
            agent.SetDestination(patrolPoints[pointIndex]);
        }
    }

    private bool CanSeePlayer()
    {
        if (!IsOnMyFloor()) return false;

        float distance = FlatDistance(transform.position, player.position);
        if (distance <= hearDistance) return true;
        if (distance > viewDistance) return false;

        // is the player in front of him?
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (Vector3.Angle(transform.forward, toPlayer) > viewAngle) return false;

        // is anything in between? (the ray goes from his eyes to the player's chest)
        Vector3 eyes = transform.position + Vector3.up * 1.6f;
        Vector3 chest = player.position + Vector3.up * 0.5f;
        Vector3 direction = chest - eyes;
        if (Physics.Raycast(eyes, direction, out RaycastHit hit, direction.magnitude + 0.5f, ~0, QueryTriggerInteraction.Ignore))
            return hit.collider.CompareTag("Player");

        return false;
    }

    // Each floor is 4 m higher. The player's position is the middle of his body (1 m above his feet).
    private bool IsOnMyFloor()
    {
        float heightDifference = player.position.y - 1f - transform.position.y;
        return Mathf.Abs(heightDifference) < 1.5f;
    }

    // Called when a thrown kite hits him
    public void Stun(float seconds)
    {
        stunUntil = Time.time + seconds;
        chasing = false;
        waiting = false;
        if (patrolPoints.Length > 0) agent.SetDestination(patrolPoints[pointIndex]);
        manager.Announce("GUARD STUNNED!", new Color(0.4f, 0.9f, 1f));
    }

    // Used when the game is over: he stops completely
    public void Freeze()
    {
        if (agent != null) agent.isStopped = true;
        animator.SetFloat("Speed", 0f);
        enabled = false;
    }

    private float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
