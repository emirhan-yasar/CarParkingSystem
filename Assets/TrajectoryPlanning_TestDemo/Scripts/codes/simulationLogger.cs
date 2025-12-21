using UnityEngine;
using System.IO;
using System;
using System.Globalization;

public static class SimulationLogger
{
    // --- CONSTANTS FROM PDF ---
    private const float Max_Time = 30.0f; // Source 186
    private const float Min_Time = 0.0f;  
    private const int Max_Obstacles = 3;  // Source 175

    private static string filePath;
    private static bool isInitialized = false;

    public static void Initialize()
    {
        if (isInitialized) return;

        // Save file in the project folder (outside Assets)
        string fileName = "SimulationResults_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm") + ".csv";
        filePath = Path.Combine(Application.dataPath, "../", fileName);

        if (!File.Exists(filePath))
        {
            // Header for CSV (Using Semicolons for Excel)
            string header = "Time;Phase;Offset(X);Dist(Z);Obstacles;Trial;Outcome;Duration;Avg_Speed;Final_Dist_Err;Final_Angle_Err;SCORE (%)";
            File.WriteAllText(filePath, header + Environment.NewLine);
        }
        isInitialized = true;
    }

    public static void LogTrialResult(
        string phaseName, float configX, float configZ, int obstacleCount, int trialNum, 
        string outcome, 
        float timeTaken, float avgSpeed, float distError, float angleError,
        float startDistance 
    )
    {
        Initialize(); 
        
        // 1. Calculate Score (0-100 scale)
        float finalScore = 0f;

        switch (outcome)
        {
            case "Success":
                // Formula A: Score = 100 - ((Time - Min) / Max * 100)
                float timeRatio = (timeTaken - Min_Time) / Max_Time;
                finalScore = 100f - (timeRatio * 100f);
                break;

            case "Crash":
                // Formula B: Score = (ObsCount / MaxObs) * DistScore * 0.2
                float distTraveled = Mathf.Max(0, startDistance - distError);
                float distScore = (distTraveled / startDistance) * 100f; 
                
                // Fixed: Removed the 'if' check to prevent "Unreachable code" warning
                finalScore = (obstacleCount / (float)Max_Obstacles) * distScore * 0.2f;
                break;

            case "Timeout":
                // Formula C: Score = (Dist / MaxDist)*50 + (Angle / MaxAngle)*50
                float progressRatio = Mathf.Clamp01((startDistance - distError) / startDistance);
                float angleRatio = Mathf.Clamp01((180f - Mathf.Abs(angleError)) / 180f);
                
                finalScore = (progressRatio * 50f) + (angleRatio * 50f);
                break;
        }

        // Clamp score 0-100
        finalScore = Mathf.Clamp(finalScore, 0f, 100f);

        // 2. Save to CSV (Using Commas for decimals to fix the "1.Eki" date error in Excel)
        // We create a custom culture that forces ',' as the decimal separator.
        CultureInfo ci = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        ci.NumberFormat.NumberDecimalSeparator = ",";

        // We use string.Format with this culture 'ci'
        string line = string.Format(ci, "{0};{1};{2:F2};{3:F2};{4};{5};{6};{7:F2};{8:F2};{9:F2};{10:F2};{11:F2}",
            DateTime.Now.ToString("HH:mm:ss"),
            phaseName, 
            configX, 
            configZ, 
            obstacleCount, 
            trialNum + 1,
            outcome,      
            timeTaken,
            avgSpeed,     
            distError,
            angleError,
            finalScore
        );

        File.AppendAllText(filePath, line + Environment.NewLine);
        Debug.Log($"Logged: {outcome} | Score: {finalScore.ToString("F2", ci)}%");
    }
}