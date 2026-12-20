using UnityEngine;
using UnityEngine.AI;

// The rival runs to a red kite on the ground floor, PICKS IT UP (it is carried above his head)
// and walks it home to deliver it. If he delivers, you lose money. If you run into him while he
// carries the kite, you tackle him: the kite goes back and he is stunned for a few seconds.
[RequireComponent(typeof(NavMeshAgent))]
public class RivalAI : MonoBehaviour
{
    public DeliveryManager manager;
    public Animator animator;
    public float catchDistance = 1f;
    public float speed = 3.5f;             // slower than the player (5)
    public float tackleDistance = 1.8f;
    public float stunTime = 3f;
    public float stealDistance = 1.5f;     // he can take the kite you carry
    public float maxSpeed = 4.8f;          // he gets faster every round, but never faster than you

    private NavMeshAgent agent;
    private Vector3 homePosition;
    private Transform carryPoint;
    private Kite carried;
    private float stunUntil;
    private float noStealUntil;
    private float noTackleUntil;           // right after a steal you cannot tackle him at once
    private float nextSprint;
    private float sprintUntil;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = speed;
        homePosition = transform.position;
        nextSprint = Time.time + 15f;

        GameObject point = new GameObject("CarryPoint");
        carryPoint = point.transform;
        carryPoint.SetParent(transform, false);
        carryPoint.localPosition = new Vector3(0f, 2.4f, 0f);
    }

    private void Update()
    {
        animator.SetFloat("Speed", agent.velocity.magnitude);
        float baseSpeed = Mathf.Min(speed + 0.35f * Mathf.Max(0, manager.RoundsStarted - 1), maxSpeed);

        // every 20 seconds he sprints for 3 seconds (faster than you!) - a warning shows first
        if (manager.RoundActive && Time.time >= nextSprint && Time.time >= stunUntil)
        {
            sprintUntil = Time.time + 3f;
            nextSprint = Time.time + 20f;
            manager.Announce("RIVAL SPRINTING!", new Color(1f, 0.55f, 0.1f));
        }
        agent.speed = Time.time < sprintUntil ? baseSpeed * 1.4f : baseSpeed;

        // stunned after a tackle
        if (Time.time < stunUntil)
        {
            agent.isStopped = true;
            animator.SetFloat("Speed", 0f);
            return;
        }
        agent.isStopped = false;

        // the manager can take the kite away (end of round)
        if (carried != null && !carried.heldByRival) carried = null;

        if (carried != null)
        {
            agent.SetDestination(homePosition);

            if (Time.time >= noTackleUntil && IsCloseToPlayer(tackleDistance))
            {
                Kite saved = carried;
                carried = null;
                manager.RivalTackled(saved);
                stunUntil = Time.time + stunTime;
                noStealUntil = Time.time + stunTime + 4f;    // a short break before he can steal from you again
                return;
            }

            if (FlatDistance(transform.position, homePosition) < 1.5f)
            {
                Kite delivered = carried;
                carried = null;
                manager.RivalDelivered(delivered);
            }
            return;
        }

        // If you carry a kite on his floor, he chases YOU and tries to take it
        if (manager.PlayerCarrying && Time.time >= noStealUntil && IsCloseToPlayer(40f))
        {
            agent.SetDestination(manager.player.position);
            if (IsCloseToPlayer(stealDistance))
            {
                Kite stolen = manager.RivalStealFromPlayer();
                if (stolen != null)
                {
                    carried = stolen;
                    stolen.transform.SetParent(carryPoint, false);
                    stolen.transform.localPosition = Vector3.zero;

                    // You are still standing next to him, so without this he is tackled on the very next frame
                    noTackleUntil = Time.time + 1.5f;
                }
            }
            return;
        }

        Kite target = manager.GetGroundRedKite();
        agent.SetDestination(target != null ? target.transform.position : homePosition);

        if (target == null) return;

        if (FlatDistance(transform.position, target.transform.position) <= catchDistance && manager.RivalPickUp(target))
        {
            carried = target;
            target.transform.SetParent(carryPoint, false);
            target.transform.localPosition = Vector3.zero;
        }
    }

    // Called when a thrown kite hits him: he drops any kite he carries and is frozen for a few seconds
    public void Stun(float seconds)
    {
        if (carried != null)
        {
            Kite dropped = carried;
            carried = null;
            manager.RivalTackled(dropped);
        }

        stunUntil = Time.time + seconds;
        noStealUntil = Time.time + seconds + 4f;
        sprintUntil = 0f;
        manager.Announce("RIVAL STUNNED!", new Color(0.4f, 0.9f, 1f));
    }

    // Used when the game is over: he stops completely
    public void Freeze()
    {
        agent.isStopped = true;
        animator.SetFloat("Speed", 0f);
        enabled = false;
    }

    private bool IsCloseToPlayer(float distance)
    {
        Transform p = manager.player;
        if (Mathf.Abs(p.position.y - transform.position.y) > 2f) return false;
        return FlatDistance(transform.position, p.position) <= distance;
    }

    private float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
