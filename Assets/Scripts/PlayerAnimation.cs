using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerAnimation : MonoBehaviour
{
    public Animator animator;

    private CharacterController controller;
    private bool wasGrounded = true;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        Vector3 flatVelocity = controller.velocity;
        flatVelocity.y = 0f;
        animator.SetFloat("Speed", flatVelocity.magnitude, 0.1f, Time.deltaTime);

        if (wasGrounded && !controller.isGrounded && controller.velocity.y > 3f)
            animator.SetTrigger("Jump");

        wasGrounded = controller.isGrounded;
    }

    public void PlayGrab()
    {
        animator.SetTrigger("Grab");
    }

    public void PlayThrow()
    {
        animator.SetTrigger("Throw");
    }
}