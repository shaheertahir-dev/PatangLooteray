using UnityEngine;

public class Kite : MonoBehaviour
{
    public DeliveryManager manager;
    public int spawnIndex;
    public bool isRed;
    public bool isGolden;
    public bool heldByRival;   // true while the rival carries this kite

    public void SetRed(bool value)
    {
        isGolden = false;
        heldByRival = false;
        isRed = value;
        GetComponent<Renderer>().material.color = value ? Color.red : Color.green;
    }

    // A golden kite is also collectable (isRed = true) but pays double and has a shorter delivery timer
    public void SetGolden()
    {
        isRed = true;
        isGolden = true;
        GetComponent<Renderer>().material.color = new Color(1f, 0.84f, 0f);
    }

    private void Update()
    {
        // The golden kite spins so it is easy to spot
        if (isGolden)
            transform.Rotate(0f, 150f * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerStay(Collider other)
    {
        if (manager != null && other.CompareTag("Player"))
            manager.TryCollect(this);
    }
}
