using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;
using Unity.Netcode;
/// <summary>
/// This code analysies a spline relative to the car;
/// finds the neareasts points where the car currently is and predicts where the car will end up 
/// hours lost on this code - 122
/// </summary>
public class SplineAnalyser : NetworkBehaviour
{
    [Header("Spline Reference")]
    [SerializeField] private SplineContainer splineContainer;

    [Header("Sampling Settings")]
    [SerializeField, Range(50, 1000)] private int sampleCount = 300; // Limit the sample count to a reasonable range for performance and accuracy.

    [Header("Debug")]
    [SerializeField] private Transform carToDebug;

    public Vector3 nearestPoint { get; private set; } // The nearest point on the spline to the car's current position.
    public Vector3 trackDirection { get; private set; } // The direction of the track at the nearest point, used for predicting future positions.
    public float curvature { get; private set; } // The change in the tanget angle per unit distance.
    public float distanceFromRacingLine { get; private set; }
    public float nearestSplineT { get; private set; }

    #region Nearest Point Calculation
    /// <summary>
    /// updates all the results for the given world position.
    /// </summary>
    /// <param name="worldPosition"></param>
    /// <returns></returns>
    public bool FindNearestPoint(Vector3 worldPosition)
    {
        if (splineContainer == null || sampleCount < 2)
            return false;

        float closestDistance = float.MaxValue;
        float closestT = 0f;
        Vector3 closestPoint = Vector3.zero;


        for (int i = 0; i < sampleCount; i++) // Sample the spline at evenly spaced intervals
        {
            float t = i / (float)sampleCount; // diving by sampleCount to get a value between 0 and 1

            float3 localPosition = SplineUtility.EvaluatePosition( splineContainer.Spline, t); // get the local position on the spline at the parameter t

            Vector3 sampledPosition = splineContainer.transform.TransformPoint(new Vector3(localPosition.x,localPosition.y,localPosition.z));

            float distance =Vector3.SqrMagnitude(worldPosition - sampledPosition);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestT = t;
                closestPoint = sampledPosition;
            }
        }

        nearestPoint = closestPoint;
        nearestSplineT = closestT;

        distanceFromRacingLine = Vector3.Distance(worldPosition, nearestPoint); // real distance from the car's position to the nearest point on the spline.


        trackDirection = GetWorldTangent(closestT).normalized; // Calculate the track direction.

        float sampleOffset = 1f / sampleCount; // Calculate approximate track curvature.

        Vector3 beforeTangent = GetWorldTangent(Mathf.Repeat(closestT - sampleOffset, 1f)).normalized;

        Vector3 afterTangent = GetWorldTangent(Mathf.Repeat(closestT + sampleOffset, 1f)).normalized;

        float angle = Vector3.Angle(beforeTangent, afterTangent);

        Vector3 beforePosition = GetWorldPosition(Mathf.Repeat(closestT - sampleOffset, 1f));

        Vector3 afterPosition = GetWorldPosition(Mathf.Repeat(closestT + sampleOffset, 1f));

        float distanceBetweenSamples = Vector3.Distance(beforePosition, afterPosition);

        curvature = angle / Mathf.Max(distanceBetweenSamples, 0.001f); //clamp guards against a divide by 0 error.

        return true;
    }
    #endregion

    private Vector3 GetWorldPosition(float t)
    {
        float3 position = SplineUtility.EvaluatePosition(splineContainer.Spline, t);

        return splineContainer.transform.TransformPoint(new Vector3(position.x, position.y, position.z));
    }

    /// <summary>
    /// the Tanget is rotated but its not translated.
    /// this code does not normalise the values here.
    /// </summary>
    /// <param name="t"></param>
    /// <returns></returns>
    private Vector3 GetWorldTangent(float t)
    {
        float3 tangent = SplineUtility.EvaluateTangent(splineContainer.Spline, t);

        return splineContainer.transform.TransformDirection(new Vector3(tangent.x, tangent.y, tangent.z));
    }

    #region Prediction
    /// <summary>
    /// predicts where the car will be in the future based on its current speed and position relative to the racing line (spline).
    /// </summary>
    /// <param name="worldPosition"></param>
    /// <param name="speed"></param>
    /// <param name="predictionTime"></param>
    /// <param name="predictedPosition"></param>
    /// <returns></returns>
    public bool PredictAlongRacingLine(Vector3 worldPosition, float speed, float predictionTime, out Vector3 predictedPosition)
    {
        predictedPosition = worldPosition;

        if (!FindNearestPoint(worldPosition))
            return false;

        float targetDistance = Mathf.Max(0f, speed * predictionTime);// How far the car is expected to travel.

        Vector3 lateralDirection = Vector3.Cross(Vector3.up, trackDirection).normalized;// Preserve the car's position relative to the racing line.

        Vector3 offset = worldPosition - nearestPoint;

        float lateralOffset = Vector3.Dot(offset, lateralDirection);

        float verticalOffset = Vector3.Dot(offset, Vector3.up);

        Vector3 previousPosition = nearestPoint;

        float travelledDistance = 0f;
        float currentT = nearestSplineT;

        // forward motion along the closed spline until the car reaches the required prediction distance.
        for (int i = 0; i < sampleCount * 2; i++)
        {
            float nextT = Mathf.Repeat(currentT + 1f / sampleCount, 1f);

            Vector3 nextPosition = GetWorldPosition(nextT);

            float segmentDistance = Vector3.Distance(previousPosition, nextPosition);

            if (travelledDistance + segmentDistance >= targetDistance)
            {
                float remainingDistance = targetDistance - travelledDistance;

                float segmentFraction = remainingDistance / Mathf.Max(segmentDistance, 0.001f);

                Vector3 futurePoint = Vector3.Lerp(previousPosition,nextPosition,segmentFraction);

                Vector3 futureTangent = GetWorldTangent(nextT).normalized; // recalculkte the lateral axis at the future point, since the track could change by this point

                Vector3 futureLateral =Vector3.Cross(Vector3.up, futureTangent).normalized;

                predictedPosition =futurePoint + futureLateral * lateralOffset +Vector3.up * verticalOffset;

                return true;
            }

            travelledDistance += segmentDistance;
            previousPosition = nextPosition;
            currentT = nextT;
        }

        return false;
    }

    #endregion

    #region Debugging
    private bool FindOwnedCar()
    {
        if (NetworkManager.Singleton == null)
            return false;

        foreach (NetworkObject networkObject in NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
        {
            if (!networkObject.IsOwner)
                continue;

            Rigidbody ownedRb = networkObject.GetComponent<Rigidbody>();

            if (ownedRb == null)
                continue;

            carToDebug = ownedRb.transform;
            return true;
        }

        return false;
    }
    #endregion

    #region Update
    /// <summary>
    /// Updates the debug visualization for the owned car's predicted position along the racing line.
    /// </summary>
    private void Update()
    {
        if (NetworkManager.Singleton == null)
            return;

        if (!NetworkManager.Singleton.IsClient)
            return;

        if (!FindOwnedCar())
            return;

        if (carToDebug == null)
            return;

        Rigidbody debugRb = carToDebug.GetComponent<Rigidbody>();

        if (debugRb == null)
            return;

        if (FindNearestPoint(carToDebug.position))
        {
            Debug.DrawLine(carToDebug.position, nearestPoint, Color.cyan);

            Debug.DrawRay(nearestPoint,trackDirection * 5f, Color.green);
        }

        float speed = debugRb.linearVelocity.magnitude;

        if (PredictAlongRacingLine(carToDebug.position,speed, 0.5f, out Vector3 predictedPosition))
        {
            Debug.DrawLine(carToDebug.position,predictedPosition,Color.magenta);

            Debug.DrawLine(carToDebug.position, predictedPosition, Color.magenta);
        }
    }
    #endregion
}