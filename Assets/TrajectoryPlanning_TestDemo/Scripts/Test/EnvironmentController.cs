using System;
using TrajectoryPlanning_TestDemo.CarControl;
using UnityEngine;

namespace TrajectoryPlanning_TestDemo.Test
{
    public class EnvironmentController : MonoBehaviour
    {
        private static EnvironmentController _instance;

        public static EnvironmentController Instance
        {
            get
            {
                if(!_instance)
                    _instance = FindFirstObjectByType<EnvironmentController>();
                return _instance;
            }
        }
        
        [SerializeField] private Transform carTransform;
        [SerializeField] private Transform targetSpotTransform;
        
        [SerializeField] private float carPosYOffset = 0.02f;
        [SerializeField] private Vector2 carStartPosition;
        [SerializeField] private float carStartRotation;
        [SerializeField] private int obstacleCount;
        [SerializeField] private Transform[] obstacles;
        [SerializeField] private TrailRenderer trailRenderer;
        
        private CarController _carController;
        private bool _episodeActive = false;
        
        public static event Action<EndState> OnEpisodeEnd; 
        
        private void Awake()
        {
            _carController = carTransform.GetComponent<CarController>();
        }

        public void SetupEnvironment()
        {
            SetupCarPosition();
            SetupCarRotation();
            _carController.StopCar();
            SetupObstacles();
        }
        
        public void AutoSetup(Vector2 carPos, float carRot, int obsCount)
        {
            carStartPosition = carPos;
            carStartRotation = carRot;
            obstacleCount = obsCount;
            SetupEnvironment();
        }

        public void StartEpisode()
        {
            //if(_episodeActive) return;
            Logger.Instance.StartEpisode();
            _carController.StartCar();
            _episodeActive = true;
            trailRenderer.time = 1000f;
            trailRenderer.Clear();
            trailRenderer.emitting = true;
            //Debug.Log($"Episode Started {_episodeActive}");
        }
        
        public void EndEpisode(EndState endState)
        {
            if(!_episodeActive) return;
            _episodeActive = false;
            trailRenderer.emitting = false;
            _carController.StopCar();
            Logger.Instance.EndEpisode(endState, obstacleCount);
            OnEpisodeEnd?.Invoke(endState);
            //Debug.Log($"Episode Ended: {endState}");
        }

        private void Update()
        {
            if (!_episodeActive) return;
            if(IsParked())
                EndEpisode(EndState.Parked);
            
            var logger = Logger.Instance;
            if (logger.ElapsedTime >= logger.MaxEpisodeTime)
                EndEpisode(EndState.TimeOut);
        }

        private bool IsParked()
        {
            var carPos = new Vector2(carTransform.position.x, carTransform.position.z);
            var targetPos = new Vector2(targetSpotTransform.position.x, targetSpotTransform.position.z);
            var posSatisfied = Vector2.Distance(carPos, targetPos) < 0.05f;
            
            var dot = Vector3.Dot(carTransform.forward, targetSpotTransform.forward);
            var dotAbs = Mathf.Abs(dot);
            var rot = Mathf.Acos(dotAbs) * Mathf.Rad2Deg;
            var rotSatisfied = rot < 10f;
            return posSatisfied && rotSatisfied;
        }

        private void SetupCarPosition()
        {
            var posDiff = new Vector3(carStartPosition.x / 100, carPosYOffset, carStartPosition.y / 100);
            carTransform.position = targetSpotTransform.position + posDiff;
        }
        private void SetupCarRotation()
        {
            carTransform.eulerAngles = new Vector3(0f, carStartRotation, 0f);
        }

        private void SetupObstacles()
        {
            foreach (var obstacle in obstacles)
            {
                obstacle.gameObject.SetActive(false);
            }
            for (var i = 0; i < obstacleCount && i < obstacles.Length; i++)
            {
                obstacles[i].gameObject.SetActive(true);
            }
        }
    }
}