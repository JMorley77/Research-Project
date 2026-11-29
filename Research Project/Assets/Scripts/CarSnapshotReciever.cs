using Unity.Netcode;
using UnityEngine;

/// <summary>
/// this scipt is a client side cache for the latest car snapshot reciveed from the server.
/// it stores the latest snapshot and the time it was received, and provides methods to get the age of the snapshot and the time since the last snapshot was received.
/// </summary>
public class CarSnapshotReciever : NetworkBehaviour
{
    public CarSnapshot latestSnapshot { get; private set; }

    public bool hasSnapshot { get; private set; } // sets to true once first snapshot is received, and remains true until the object is destroyed.

    public double lastReceiveTime { get; private set; } //local recieve time NOT the senders timestamp.

    private bool hasReceivedSnapshot;


    public void ReceiveSnapshot(CarSnapshot snapshot)
    {

        if (hasSnapshot && snapshot.timeStamp <= latestSnapshot.timeStamp)  // Ignore older snapshots
            return;

        latestSnapshot = snapshot;
        
        lastReceiveTime = Time.realtimeSinceStartupAsDouble; //reset timer age

        hasSnapshot = true;
        hasReceivedSnapshot = true;
    }

    public double GetSnapshotAge()
    {
        if (!hasReceivedSnapshot)
            return 0;

        return Time.realtimeSinceStartupAsDouble - lastReceiveTime;
    }

    public float GetTimeSinceLastReceive()
    {
        if (!hasReceivedSnapshot)
            return float.MaxValue;

        return (float)(Time.realtimeSinceStartupAsDouble - lastReceiveTime);
    }
    public bool HasReceivedSnapshot() // returns true if the client has received at least one snapshot from the server, false otherwise.
    {
        return hasReceivedSnapshot;
    }
    private void Update()
    {
        if (!IsSpawned || IsServer || !hasSnapshot)
            return;

        Debug.Log("Snapshot age: " + GetSnapshotAge().ToString("F3") + " | Velocity: " + latestSnapshot.velocity);
    }
}
