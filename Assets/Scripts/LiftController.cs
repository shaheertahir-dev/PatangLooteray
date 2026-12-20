using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class LiftController : MonoBehaviour
{
    public float floorHeight = 4f;
    public float liftSpeed = 2f;
    public float rayLength = 2.5f;

    private float groundY;
    private bool isMoving;

    private void Start()
    {
        groundY = transform.position.y;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.gKey.wasPressedThisFrame) GoToFloor(0);
        else if (keyboard.digit1Key.wasPressedThisFrame) GoToFloor(1);
        else if (keyboard.digit2Key.wasPressedThisFrame) GoToFloor(2);
    }

    public void GoToFloor(int floor)
    {
        if (isMoving) return;

        CharacterController rider = FindRider();
        if (rider == null) return;

        StartCoroutine(MoveLift(groundY + floor * floorHeight, rider));
    }

    // A 9 x 9 grid of rays (81 in total) goes upward from the lift floor to find the player.
    // The rays are only 0.35 apart, so the player is detected anywhere on the platform.
    private CharacterController FindRider()
    {
        float spacing = 0.35f;
        int steps = 4;

        for (int x = -steps; x <= steps; x++)
        {
            for (int z = -steps; z <= steps; z++)
            {
                Vector3 origin = transform.position + new Vector3(x * spacing, 0.11f, z * spacing);

                if (Physics.Raycast(origin, Vector3.up, out RaycastHit hit, rayLength)
                    && hit.collider.CompareTag("Player"))
                {
                    return hit.collider.GetComponent<CharacterController>();
                }
            }
        }

        return null;
    }

    private IEnumerator MoveLift(float targetY, CharacterController rider)
    {
        isMoving = true;

        while (!Mathf.Approximately(transform.position.y, targetY))
        {
            float newY = Mathf.MoveTowards(transform.position.y, targetY, liftSpeed * Time.deltaTime);
            Vector3 step = Vector3.up * (newY - transform.position.y);

            if (step.y > 0f) rider.Move(step);
            transform.position += step;
            Physics.SyncTransforms();
            if (step.y < 0f) rider.Move(step);

            yield return null;
        }

        isMoving = false;
    }
}