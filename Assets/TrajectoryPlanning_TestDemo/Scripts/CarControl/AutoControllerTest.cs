using System.Linq;
using TrajectoryPlanning_TestDemo.SensingUnit;
using TrajectoryPlanning_TestDemo.Test;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace TrajectoryPlanning_TestDemo.CarControl
{
    public class AutoControllerTest : Agent
    {
        [Header("Target Settings")] 
        [SerializeField] private BoxCollider targetCollider;
        [SerializeField] private SensingController sensingController;
        [SerializeField] private Vector2 relativePositionToTarget;
        
        private PlayerControls _playerControls;
        private Vector2 _moveInput;
        
        private CarController _carController;
        
        
        private float _lessonIndex;
        protected override void Awake()
        {
            base.Awake();
            _carController = GetComponent<CarController>();
            _playerControls = new PlayerControls();
        }
        protected override void OnEnable()
        {
            base.OnEnable();
            _playerControls.Player.Enable();
            _playerControls.Player.Move.performed += ctx => _moveInput = ctx.ReadValue<Vector2>();
            _playerControls.Player.Move.canceled += ctx => _moveInput = Vector2.zero;
        }
        protected override void OnDisable()
        {
            base.OnDisable();
            _playerControls.Player.Disable();
        }
        
        public override void OnEpisodeBegin()
        {
        }
        
        public override void CollectObservations(VectorSensor sensor)
        {
            var relativePosition = sensingController.RelativeTargetPosition;
            sensor.AddObservation(relativePosition.x); // -0.9 to 0.9
            sensor.AddObservation(relativePosition.y); // -1.3 to 0

            var distance = sensingController.Distance;
            sensor.AddObservation(distance); // 0 to 1.6

            var relativeTargetForward = sensingController.RelativeTargetForward;
            sensor.AddObservation(relativeTargetForward.x); // -1 to 1
            sensor.AddObservation(relativeTargetForward.y); // -1 to 1

            var headingDot = sensingController.HeadingDot;
            var headingCrossY = sensingController.HeadingCrossY;
            sensor.AddObservation(headingDot); // -1 to 1
            sensor.AddObservation(headingCrossY); // -1 to 1

            var localVelocity = sensingController.LocalVelocity;
            sensor.AddObservation(localVelocity.x); // -0.4 to 0.4
            sensor.AddObservation(localVelocity.y); // -0.07 to 0.07
            
            Debug.Log(localVelocity);
            
            var yawRate = sensingController.YawRate;
            sensor.AddObservation(yawRate); // -0.5 to 0.5
            
            // 10 Sensors
            
            var distanceSensors = new float[]
            {
                sensingController.DistanceSensor1,
                sensingController.DistanceSensor2,
                sensingController.DistanceSensor3,
                sensingController.DistanceSensor4,
                sensingController.DistanceSensor5,
                sensingController.DistanceSensor6,
                sensingController.DistanceSensor7,
                sensingController.DistanceSensor8
            };
            foreach (var distanceSensor in distanceSensors)
            {
                sensor.AddObservation(distanceSensor); // 0 to 1
                // 8 Sensors
            }
            
            // Total Observations: 18
        }
        
        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            var moveAction = actionBuffers.ContinuousActions[0];
            var steerAction = actionBuffers.ContinuousActions[1];
            
            var verticalInput = Mathf.Clamp(moveAction, -1f, 1f);
            var horizontalInput = Mathf.Clamp(steerAction, -1f, 1f);
            
            _carController.SetInput(verticalInput, horizontalInput, false);
        }
        
        private void OnTriggerEnter(Collider other)
        {
            if(other.CompareTag("Obstacle") || other.CompareTag("Wall"))
            {
                Test.EnvironmentController.Instance.EndEpisode(EndState.HitObstacle);
            }
        }
        
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuousActionsOut = actionsOut.ContinuousActions;
            continuousActionsOut[0] = _moveInput.y;
            continuousActionsOut[1] = _moveInput.x;
            //Debug.Log("Move Input: " + _moveInput);
        }
        
        private void OnDrawGizmosSelected()
        {
            var relativePosition = transform.position - targetCollider.transform.position;
            relativePositionToTarget = new Vector2(relativePosition.x, relativePosition.z);
        }
    }
}