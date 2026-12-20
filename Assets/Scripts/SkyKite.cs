using UnityEngine;

// Decoration only: a kite in the sky that drifts and sways a little (Basant festival feel)
public class SkyKite : MonoBehaviour
{
    private Vector3 startPosition;
    private Quaternion startRotation;
    private float offset;

    private void Start()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        offset = Random.Range(0f, 10f);   // so all kites do not move together
    }

    private void Update()
    {
        float t = Time.time + offset;
        transform.position = startPosition + new Vector3(Mathf.Sin(t * 0.4f) * 1.5f, Mathf.Sin(t * 1.1f) * 0.6f, 0f);
        transform.rotation = startRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 12f);
    }
}
