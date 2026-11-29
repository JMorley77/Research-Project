using System;
using System.Collections.Generic;
using Unity.Multiplayer.PlayMode;
using Unity.Multiplayer.Tools.NetworkSimulator.Runtime; // gives access to NetworkSimulator and NetworkSimulatorPresets
using System.Linq;
using UnityEngine;


/// <summary>
/// This code applies a simulated bad network connection to clients who have a "laggedClient" tag.
/// This is useful for testing how the game behaves under poor network conditions compared to a client under normnal network conditions.
/// </summary>
public class ClientLag : MonoBehaviour
{
    //The code below runs when the game starts, and checks if the current player has a "laggedClient" tag. If they do, it applies a network simulation preset that simulates a bad connection.
    private void Start()
    {
        Debug.Log("lag start running"); //debug marker to see if the code is running

        var playerTags = CurrentPlayer.Tags; // tags are assigned per player in the multiplayer play mode window

        Debug.Log("Player tags: " + string.Join(", ", playerTags));

        NetworkSimulator simulator = GetComponent<NetworkSimulator>();

        Debug.Log("found: " + (simulator != null));

        if (simulator == null)
        {
            Debug.LogError("here missing.");
            return;
        }

        bool isLaggedClient = playerTags.Contains("LaggedClient"); // case sensitive

        Debug.Log("Is lagged client: " + isLaggedClient);

        if (isLaggedClient)
        {
            simulator.ConnectionPreset = NetworkSimulatorPresets.Mobile2_5G; // change this to other presets to simulate different network conditions

            Debug.Log("here enabled");
        }
        else
        {
            simulator.ConnectionPreset = NetworkSimulatorPresets.None; // no network simulation, normal connection or change to other presets to simulate different network conditions

            Debug.Log("normal connection");
        }
    }
}