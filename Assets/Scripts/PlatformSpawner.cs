using System.Collections.Generic;
using UnityEngine;

public class PlatformSpawner : MonoBehaviour
{
    public Transform player;
    public GameObject platformPrefab;
    public GameObject coinPrefab;

    public float platformSize = 6f;
    public float minGap = 1.5f;
    public float maxGap = 3f;
    public float aheadDistance = 60f;
    public float behindDistance = 20f;
    public float finishZ = 250f;
    public float finalSize = 14f;

    // Position of the big final rooftop. -1 until it has been created.
    public float FinalZ { get; private set; } = -1f;

    private readonly List<GameObject> platforms = new List<GameObject>();
    private float nextEdgeZ = 5f; // front edge of the start rooftop
    private bool finalSpawned;

    private void Start()
    {
        if (player == null) player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    private void Update()
    {
        // Keep spawning until there are platforms far enough ahead of the player
        while (!finalSpawned && nextEdgeZ - player.position.z < aheadDistance)
        {
            if (nextEdgeZ >= finishZ) SpawnFinalPlatform();
            else SpawnPlatform();
        }

        // Remove platforms far behind the player
        for (int i = platforms.Count - 1; i >= 0; i--)
        {
            if (platforms[i].transform.position.z < player.position.z - behindDistance)
            {
                Destroy(platforms[i]);
                platforms.RemoveAt(i);
            }
        }
    }

    private void SpawnPlatform()
    {
        float gap = Random.Range(minGap, maxGap);
        float z = nextEdgeZ + gap + platformSize / 2f;
        float x = Random.Range(-3f, 3f);
        float y = Random.Range(-0.8f, -0.2f);

        GameObject platform = Instantiate(platformPrefab, new Vector3(x, y, z), Quaternion.identity);
        platforms.Add(platform);

        // Most platforms get a kite pickup floating above them
        if (coinPrefab != null && Random.value < 0.6f)
        {
            Vector3 pickupPos = new Vector3(x, y + 1.7f, z);
            Instantiate(coinPrefab, pickupPos, coinPrefab.transform.rotation);
        }

        nextEdgeZ = z + platformSize / 2f;
    }

    // The last rooftop is wider, and the cut kite lands on it
    private void SpawnFinalPlatform()
    {
        float z = nextEdgeZ + minGap + finalSize / 2f;

        GameObject platform = Instantiate(platformPrefab, new Vector3(0f, -0.5f, z), Quaternion.identity);
        platform.transform.localScale = new Vector3(finalSize, 1f, finalSize);
        platforms.Add(platform);

        FinalZ = z;
        finalSpawned = true;
    }
}