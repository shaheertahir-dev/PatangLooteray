using UnityEngine;

public class Coin : MonoBehaviour
{
    public float spinSpeed = 180f;

    private void Start()
    {
        // Cleans up coins the player has left far behind
        Destroy(gameObject, 60f);
    }

    private void Update()
    {
        // Spin around the world up axis, frame-rate independent
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        Level2Manager.Instance.AddCoin();
        Destroy(gameObject);
    }
}