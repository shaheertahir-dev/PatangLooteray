using UnityEngine;

// The kite you throw with the THROW button. If it flies close to a guard, he is stunned.
public class ThrownKite : MonoBehaviour
{
    public EnemyAI[] enemies;
    public float hitRadius = 1.7f;
    public float stunSeconds = 3f;

    private void Update()
    {
        foreach (EnemyAI enemy in enemies)
        {
            Vector3 target = enemy.transform.position + Vector3.up * 1f;
            if (Vector3.Distance(transform.position, target) <= hitRadius)
            {
                enemy.Stun(stunSeconds);
                Destroy(gameObject);
                return;
            }
        }
    }
}
