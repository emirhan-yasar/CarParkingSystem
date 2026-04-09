using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace TrajectoryPlanning_TestDemo.Test
{
    public enum TestType
    {
        Distance,
        Orientation,
        Obstacle
    }
    public class AutoTest : MonoBehaviour
    {
        private static AutoTest _instance;

        public static AutoTest Instance
        {
            get
            {
                if(!_instance)
                    _instance = FindFirstObjectByType<AutoTest>();
                return _instance;
            }
        }
        
        [SerializeField] private TestType testType;
        [SerializeField] private float timeScale = 1f;
        [SerializeField] private int trialCount;
        
        [Header("Distance Test")]
        [SerializeField] private Vector2[] carPositionsDT;
        [SerializeField] private float orientationAngleDT = 0f;
        [SerializeField] private int obstacleCountDT = 0;

        
        [Header("Orientation Test")] 
        [SerializeField] private Vector2 carPositionOT;
        [SerializeField] private float[] orientationAnglesOT;
        [SerializeField] private int obstacleCountForOT = 0;
        
        [Header("Obstacle Test")]
        [SerializeField] private Vector2 carPositionObstacleTest;
        [SerializeField] private float orientationAngleObstacleTest = 0f;
        [SerializeField] private int[] obstacleCountsObstacleTest;
        
        [SerializeField] private List<float> testScores;
        
        private bool _episodeActive = false;
        private int _currentTestIndex = 0;
        private int _currentTrialIndex;
        private float _totalScore;
        private float _oldTimeScale;
        
        private bool _autoTestActive = false;

        private void OnEnable()
        {
            EnvironmentController.OnEpisodeEnd += EndEpisode;
        }
        private void OnDisable()
        {
            EnvironmentController.OnEpisodeEnd -= EndEpisode;
        }

        public void StartTest()
        {
            _autoTestActive = true;
            _oldTimeScale = Time.timeScale;
            Time.timeScale = timeScale;
            testScores.Clear();
            _currentTestIndex = 0;
            _currentTrialIndex = 0;
            StartEpisode();
        }

        private void EndTest()
        {
            _episodeActive = false;
            Time.timeScale = _oldTimeScale;
        }
        
        public void EndEpisode(EndState endState)
        {
            if(!_autoTestActive) return;
            var score = Logger.Instance.Score;
            _totalScore += score;
            _episodeActive = false;
            StartEpisode();
        }

        private void StartTrial()
        {
            _totalScore = 0f;
            _currentTrialIndex = 0;
        }

        private void EndTrial()
        {
            testScores.Add(_totalScore / trialCount);
            _currentTestIndex++;
        }
        
        public void StartEpisode()
        {
            if(_currentTrialIndex >= trialCount)
            {
                EndTrial();
                StartTrial();
            }
            _currentTrialIndex++;
            
            
            switch (testType)
            {
                case TestType.Distance:
                    if(!StartDistanceEpisode()) return;
                    break;
                case TestType.Orientation:
                    if(!StartOrientationEpisode()) return;
                    break;
                case TestType.Obstacle:
                    if(!StartObstacleEpisode()) return;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            
            EnvironmentController.Instance.StartEpisode();
            _episodeActive = true;
        }

        private bool StartDistanceEpisode()
        {
            if(_currentTestIndex >= carPositionsDT.Length)
            {
                Debug.Log("Distance Test Completed");
                Debug.Log("Scores: " + string.Join(", ", testScores));
                EndTest();
                return false;
            }
            EnvironmentController.Instance.AutoSetup(carPositionsDT[_currentTestIndex], orientationAngleDT, obstacleCountDT);
            return true;
        }

        private bool StartOrientationEpisode()
        {
            if(_currentTestIndex >= orientationAnglesOT.Length)
            {
                Debug.Log("Orientation Test Completed");
                Debug.Log("Scores: " + string.Join(", ", testScores));
                EndTest();
                return false;
            }
            EnvironmentController.Instance.AutoSetup(carPositionOT, orientationAnglesOT[_currentTestIndex], obstacleCountForOT);
            return true;
        }
        
        private bool StartObstacleEpisode()
        {
            if(_currentTestIndex >= obstacleCountsObstacleTest.Length)
            {
                Debug.Log("Obstacle Test Completed");
                Debug.Log("Scores: " + string.Join(", ", testScores));
                EndTest();
                return false;
            }
            EnvironmentController.Instance.AutoSetup(carPositionObstacleTest, orientationAngleObstacleTest, obstacleCountsObstacleTest[_currentTestIndex]);
            return true;
        }
    }
}