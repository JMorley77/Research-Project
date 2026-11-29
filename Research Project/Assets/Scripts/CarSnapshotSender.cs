using UnityEngine;
using Unity.Netcode;

/// <summary>
/// server side sends a snapshot tof the car to all clients at a fixed interval.
/// </summary>
public class CarSnapshotSender : NetworkBehaviour
{
    [SerializeField] private Rigidbody rb;
    [SerializeField] private CarInputNetwork carInput;
    [SerializeField] private CarSnapshotReciever receiver;

    [SerializeField, Min(0.02f)]private float snapshotInterval = 0.05f; //seconds between snapshots.

    private float elapsed; // time since last snapshot was sent.

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        if (carInput == null)
            carInput = GetComponent<CarInputNetwork>();

        if (receiver == null)
            receiver = GetComponent<CarSnapshotReciever>();
    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer) // only the server sends snapshots
            return;

        if (rb == null || carInput == null)
            return;

        elapsed += Time.fixedDeltaTime; // wait until interval passed.

        if (elapsed < snapshotInterval)
            return;

        elapsed = 0f;

        CarSnapshot snapshot = new CarSnapshot(rb,NetworkManager.ServerTime.Time,carInput);

        DistributeSnapshotRpc(snapshot);
    }

    [Rpc(SendTo.Everyone)] // runs on everyones pc.
    private void DistributeSnapshotRpc(CarSnapshot snapshot)
    {
        if (receiver == null)
            return;

        receiver.ReceiveSnapshot(snapshot);
    }
}
