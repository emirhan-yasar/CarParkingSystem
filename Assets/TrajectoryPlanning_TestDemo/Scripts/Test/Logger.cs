using System;
using TMPro;
using UnityEngine;

namespace TrajectoryPlanning_TestDemo.Test
{
    public enum EndState
    {
        Parked,
        HitObstacle,
        TimeOut
    }
    public class Logger : MonoBehaviour
    {
        private static Logger _instance;

        public static Logger Instance
        {
            get
            {
                if(!_instance)
                    _instance = FindFirstObjectByType<Logger>();
                return _instance;
            }
        }
        
        [SerializeField] private Transform carTransform;
        [SerializeField] private Transform targetSpotTransform;
     
        [Header("Parameters")]
        [SerializeField] private float maxEpisodeTime = 30f;
        [SerializeField] private int maxObstacleCount = 4;
        [SerializeField] private float minTime;
        
        [Header("UI References")]
        [SerializeField] private TMP_Text distanceText;
        [SerializeField] private TMP_Text angleText;
        [SerializeField] private TMP_Text elapsedTimeText;
        [SerializeField] private TMP_Text scoreText;
        
        private bool _episodeBegin = false;

        private float _elapsedTime;
        private float _startDistance;
        private float _score;
        
        public float ElapsedTime => _elapsedTime;
        public float MaxEpisodeTime => maxEpisodeTime;
        public float Score => _score;

        private void Awake()
        {
            SetUI(0,0,0,0);
        }

        public void StartEpisode()
        {
            _episodeBegin = true;
            _elapsedTime = 0f;
            distanceText.text = "Distance: 0.00 m";
            
            _startDistance = CarDistance();
            minTime = _startDistance / 0.5f;
        }
        public void EndEpisode(EndState endState, int obstacleCount)
        {
            _episodeBegin = false;
            var finalDistance = CarDistance();
            var angle = Vector3.Angle(carTransform.forward, targetSpotTransform.forward);

            var score = CalculateScore(endState, _elapsedTime, obstacleCount, _startDistance, finalDistance, angle);
            _score = score;
            SetUI(finalDistance, angle, _elapsedTime, score);
            //AutoTest.Instance.EndEpisode(score);
        }

        private float CarDistance()
        {
            var carPos = new Vector2(carTransform.position.x, carTransform.position.z);
            var targetPos = new Vector2(targetSpotTransform.position.x, targetSpotTransform.position.z);
            return Vector2.Distance(carPos, targetPos);
        }
        
        private void Update()
        {
            if(!_episodeBegin) return;
            
            var distance = CarDistance();
            
            var angle = Vector3.Angle(carTransform.forward, targetSpotTransform.forward);
            
            _elapsedTime += Time.deltaTime;
            
            SetUI(distance, angle, _elapsedTime, -1f);
        }

        private void SetUI(float distance, float angle, float elapsedTime, float score)
        {
            distanceText.text = $"Distance: {(distance*100):F2} cm";
            angleText.text = $"Angle: {angle:F2} °";
            elapsedTimeText.text = $"Time: {elapsedTime:F2} s";
            if(score >= 0)
                scoreText.text = $"Score: {score:F2}";
        }

        private float CalculateScore(EndState endState, float elapsedTime, int obstacleCount, float startDistance, float finalDistance, float angleOfOrientation)
        {
            //Debug.Log($"Start Distance: {startDistance}, Final Distance: {finalDistance}, Angle: {angleOfOrientation}, Time: {elapsedTime}, Obstacles: {obstacleCount}");
            
            var distanceScore = ((startDistance - finalDistance) / startDistance);
            var angleScore = Mathf.Abs((angleOfOrientation - 90f) / 90f);
            
            switch (endState)
            {
                case EndState.Parked:
                    return 100 - ((elapsedTime - minTime) / maxEpisodeTime) * 50;
                case EndState.HitObstacle:
                    return ((float)obstacleCount / maxObstacleCount) * distanceScore * 100 * 0.2f;
                case EndState.TimeOut:
                    return distanceScore * 25 + angleScore * 25;
                default:
                    throw new ArgumentOutOfRangeException(nameof(endState), endState, null);
            }
        }
        
        //  0 90 180
        // 1 0 1
        // -90 0 90
        // -1 0 1
        // 1 0 1
    }
}