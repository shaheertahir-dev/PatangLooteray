using UnityEngine;

// The kite you throw with the THROW button. If it flies close to the rival, he is stunned.
public class ThrownKite : MonoBehaviour
{
    public RivalAI rival;
    public float hitRadius = 1.7f;
    public float stunSeconds = 3f;

    private void Update()
    {
        if (rival == null) return;

        Vector3 target = rival.transform.position + Vector3.up * 1f;
        if (Vector3.Distance(transform.position, target) <= hitRadius)
        {
            rival.Stun(stunSeconds);
            Destroy(gameObject);
        }
    }
}
