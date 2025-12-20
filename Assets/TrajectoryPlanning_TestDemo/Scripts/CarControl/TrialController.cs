using CarPark_CarMovement.CarControl;
using TMPro;
using Unity.MLAgents;
using UnityEngine;

namespace TrajectoryPlanning_TestDemo.CarControl
{
    public enum EndEpisodeState
    {
        Parked,
        HitObstacle,
        TimeOut
    }
    public class TrialController : MonoBehaviour
    {
        [SerializeField] private CarAgentController carAgent;
        [SerializeField] private Transform parkingPlace;
        
        [SerializeField] private Vector2 carPosition;
        [SerializeField] private float carRotation;
        [SerializeField] private int obstacleCount;
        [SerializeField] private float maxTrialTime = 60f;

        [SerializeField] private TMP_Text distanceText;
        [SerializeField] private TMP_Text elapsedTimeText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text angleText;
        
        private float trialTimer = 0f;
        private float startDistance;
        private DecisionRequester _decisionRequester;

        private void Awake()
        {
            _decisionRequester = carAgent.GetComponent<DecisionRequester>();
        }

        private void Start()
        {
            carAgent.enabled = false;
            _decisionRequester.enabled = false;

        }

        public void SetCarInitialPosition()
        {
            carAgent.transform.localPosition = new Vector3(carPosition.x / 10f, 0f, carPosition.y/ 10f);
            carAgent.transform.localEulerAngles = new Vector3(0f, carRotation - 90, 0f);
        }

        public void StartTrial()
        {
            _decisionRequester.enabled = true;
            carAgent.enabled = true;
            trialTimer = 0f;
            carAgent.OnEpisodeBegin();

            startDistance = (Vector3.Distance(carAgent.transform.position, new Vector3(parkingPlace.position.x,
                carAgent.transform.position.y, parkingPlace.position.z)) / 10f);
        }

        private void Update()
        {
            trialTimer += Time.deltaTime;
            if (trialTimer >= maxTrialTime)
            {
                EndEpisode(EndEpisodeState.TimeOut);
                trialTimer = 0f;
            }
        }

        public void EndEpisode(EndEpisodeState state)
        {
            Debug.Log("End Episode");
            carAgent.OnEpisodeBegin();
            _decisionRequester.enabled = false;
            carAgent.enabled = false;
            var distance = (Vector3.Distance(carAgent.transform.position, new Vector3(parkingPlace.position.x,
                carAgent.transform.position.y, parkingPlace.position.z)) / 10f);
            distanceText.text = $"Distance: {distance:F4} m";
            elapsedTimeText.text = $"Elapsed Time: {trialTimer:F4} s";

            var angle = Vector3.Angle(parkingPlace.transform.forward, carAgent.transform.forward);
            angleText.text = $"Angle: {angle:F2}";

            var score = CalculateScore(state, distance, angle);
            scoreText.text = $"Score: {score:F2}";
        }

        private float CalculateScore(EndEpisodeState state, float distError, float angleError)
        {
            float finalScore = 0f;

            switch (state)
            {
                case EndEpisodeState.Parked:
                    // Formula A: Score = 100 - ((Time - Min) / Max * 100)
                    float timeRatio = (trialTimer - 0) / maxTrialTime;
                    finalScore = 100f - (timeRatio * 100f);
                    break;

                case EndEpisodeState.HitObstacle:
                    // Formula B: Score = (ObsCount / MaxObs) * DistScore * 0.2
                    float distTraveled = Mathf.Max(0, startDistance - distError);
                    float distScore = (distTraveled / startDistance) * 100f; 
                
                    // Fixed: Removed the 'if' check to prevent "Unreachable code" warning
                    finalScore = (obstacleCount / (float)6) * distScore * 0.2f;
                    break;

                case EndEpisodeState.TimeOut:
                    // Formula C: Score = (Dist / MaxDist)*50 + (Angle / MaxAngle)*50
                    float progressRatio = Mathf.Clamp01((startDistance - distError) / startDistance);
                    float angleRatio = Mathf.Clamp01((180f - Mathf.Abs(angleError)) / 180f);
                
                    finalScore = (progressRatio * 50f) + (angleRatio * 50f);
                    break;
            }

            return finalScore;
        }
    }
}