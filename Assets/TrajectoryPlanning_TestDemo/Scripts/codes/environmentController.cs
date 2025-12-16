using System.Collections.Generic;
using UnityEngine;

public class EnvironmentController : MonoBehaviour
{
    public static EnvironmentController Instance;

    [Header("References")]
    public GameObject carObject;
    public Transform targetSpot;
    public GameObject obstaclePrefab;

    [Header("Test Configuration")]
    public TestPhase currentPhase = TestPhase.DistanceTest;
    public int trialsPerPoint = 5; 
    
    // --- INPUTS ---
    [Header("Phase A: Distance Test Table")]
    public List<float> pdfDistances = new List<float> { 0.10f, 0.60f, 1.10f, 1.50f };
    public List<float> pdfOffsets = new List<float> { -0.75f, -0.25f, 0.25f, 0.50f };
    
    [Header("Phase B & C Settings")]
    public float angleStart = 0f;
    public float angleEnd = 360f;
    public float angleStep = 45f;
    public Vector3 orientationFixedPos = new Vector3(0, 0, -0.75f); 
    public int obstacleCountStart = 0;
    public int obstacleCountEnd = 3;
    public Vector3 obstacleFixedPos = new Vector3(0, 0, -0.75f); 

    [Header("Obstacle Spawn Area")]
    public Vector3 obstacleAreaMin = new Vector3(-1.0f, 0, -2.0f);
    public Vector3 obstacleAreaMax = new Vector3(1.0f, 0, 0.0f);

    public enum TestPhase { DistanceTest, OrientationTest, ObstacleTest }
    private List<Vector3> generatedPoints = new List<Vector3>();
    private List<float> generatedAngles = new List<float>();
    private List<int> generatedCounts = new List<int>();
    private List<GameObject> activeObstacles = new List<GameObject>();

    public int currentTestIndex = 0;
    public int currentTrial = 0;

    // Logging Data
    private float currentConfigX, currentConfigZ;
    private int currentObsCount;
    private float startTime;
    private float startDistanceToTarget; 
    private bool trialRunning = false;
    private const float MAX_TIME = 30.0f;

    private void Awake() { if (Instance == null) Instance = this; }

    private void Start()
    {
        // --- FIX: UNPAUSE THE GAME ---
        Time.timeScale = 1.0f; 
        // -----------------------------

        GenerateTestData();
        if (carObject != null) ResetEnvironmentForEpisode(carObject.transform);
    }

    private void Update()
    {
        if (trialRunning && Time.time - startTime > MAX_TIME)
        {
            float distErr = Vector3.Distance(carObject.transform.position, targetSpot.position);
            float angleErr = Vector3.Angle(carObject.transform.forward, targetSpot.forward);
            EndTrialAndLog("Timeout", distErr, angleErr);
        }
    }

    private void GenerateTestData()
    {
        generatedPoints.Clear(); generatedAngles.Clear(); generatedCounts.Clear();
        foreach (float offset in pdfOffsets)
            foreach (float dist in pdfDistances)
                generatedPoints.Add(new Vector3(offset, 0, -dist));

        for (float a = angleStart; a <= angleEnd; a += (angleStep > 0 ? angleStep : 361f))
            generatedAngles.Add(a);

        for (int c = obstacleCountStart; c <= obstacleCountEnd; c++)
            generatedCounts.Add(c);
    }
    
    public void ResetEnvironmentForEpisode(Transform carTransform)
    {
        CleanupObstacles();
        trialRunning = false; 

        Vector3 spawnOffset = Vector3.zero;
        float spawnAngle = 0f;
        int obsCount = 0;
        bool isPhaseComplete = false;

        switch (currentPhase)
        {
            case TestPhase.DistanceTest:
                if (currentTestIndex < generatedPoints.Count) 
                {
                    spawnOffset = generatedPoints[currentTestIndex];
                    spawnAngle = 90f; 
                    obsCount = 0;
                }
                else isPhaseComplete = true;
                break;

            case TestPhase.OrientationTest:
                if (currentTestIndex < generatedAngles.Count) 
                {
                    spawnAngle = generatedAngles[currentTestIndex];
                    spawnOffset = orientationFixedPos; 
                    obsCount = 0;
                }
                else isPhaseComplete = true;
                break;

            case TestPhase.ObstacleTest:
                if (currentTestIndex < generatedCounts.Count) 
                {
                    obsCount = generatedCounts[currentTestIndex];
                    spawnOffset = obstacleFixedPos; 
                    spawnAngle = 90f;
                }
                else isPhaseComplete = true;
                break;
        }

        if (isPhaseComplete)
        {
            Debug.Log($"<color=green>PHASE {currentPhase} COMPLETE! Stopping Simulation.</color>");
            Time.timeScale = 0; // Pause only when fully done
            return; 
        }

        currentConfigX = spawnOffset.x;
        currentConfigZ = -spawnOffset.z;
        currentObsCount = obsCount;

        Vector3 finalPos = targetSpot.position + spawnOffset;
        finalPos += new Vector3(Random.Range(-0.005f, 0.005f), 0, Random.Range(-0.005f, 0.005f));
        spawnAngle += Random.Range(-1f, 1f);
        finalPos.y = 0.01f; 
        
        carTransform.position = finalPos;
        carTransform.rotation = Quaternion.Euler(0, spawnAngle, 0);

        Rigidbody rb = carTransform.GetComponent<Rigidbody>();
        if (rb != null) { 
            rb.linearVelocity = Vector3.zero; 
            rb.angularVelocity = Vector3.zero; 
            // rb.Sleep(); // REMOVED: Sleeping might be causing the freeze if physics doesn't wake up
        }

        SpawnObstacles(obsCount, finalPos);

        startTime = Time.time;
        startDistanceToTarget = Vector3.Distance(finalPos, targetSpot.position); 
        trialRunning = true;
    }

    public void EndTrialAndLog(string outcome, float finalDistError, float finalAngleError)
    {
        if (!trialRunning) return; 
        trialRunning = false;

        float timeTaken = Mathf.Clamp(Time.time - startTime, 0, MAX_TIME);
        float distTraveled = Mathf.Max(0, startDistanceToTarget - finalDistError);
        float avgSpeed = (timeTaken > 0) ? distTraveled / timeTaken : 0;

        SimulationLogger.LogTrialResult(
            currentPhase.ToString(), currentConfigX, currentConfigZ, currentObsCount, currentTrial,
            outcome, timeTaken, avgSpeed, finalDistError, finalAngleError, startDistanceToTarget
        );

        currentTrial++;
        if (currentTrial >= trialsPerPoint)
        {
            currentTrial = 0;
            currentTestIndex++;
        }
        
        if (carObject != null) ResetEnvironmentForEpisode(carObject.transform);
    }

    private void CleanupObstacles() { foreach (var obs in activeObstacles) if (obs != null) Destroy(obs); activeObstacles.Clear(); }

    private void SpawnObstacles(int count, Vector3 carPos)
    {
        if (obstaclePrefab == null) return;
        Vector3 carSafetySize = new Vector3(1.2f, 1.0f, 2.0f);
        Vector3 obsSize = new Vector3(0.6f, 1.0f, 0.6f);

        for (int i = 0; i < count; i++) {
            for (int attempt = 0; attempt < 100; attempt++) {
                float rX = Random.Range(obstacleAreaMin.x, obstacleAreaMax.x);
                float rZ = Random.Range(obstacleAreaMin.z, obstacleAreaMax.z);
                Vector3 worldPoint = targetSpot.position + new Vector3(rX, 0.25f, rZ);
                Bounds newObsBounds = new Bounds(worldPoint, obsSize);
                Bounds carBounds = new Bounds(carPos, carSafetySize);
                Bounds targetBounds = new Bounds(targetSpot.position, new Vector3(1.0f, 1.0f, 1.0f));

                bool safe = true;
                if (newObsBounds.Intersects(carBounds)) safe = false;
                if (newObsBounds.Intersects(targetBounds)) safe = false;
                if (safe) {
                    foreach (var other in activeObstacles) {
                        if (newObsBounds.Intersects(new Bounds(other.transform.position, obsSize))) { safe = false; break; }
                    }
                }
                if (safe) {
                    GameObject obs = Instantiate(obstaclePrefab, worldPoint, Quaternion.identity);
                    activeObstacles.Add(obs);
                    break; 
                }
            }
        }
    }
}