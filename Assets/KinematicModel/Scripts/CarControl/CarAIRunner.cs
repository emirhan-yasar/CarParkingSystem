using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace KinematicModel.CarControl
{
    public class CarAIRunner : Agent
    {
        [Header("Target Settings")] 
        [SerializeField] private SensingController sensingController;
        
        private PlayerControls _playerControls;
        private Vector2 _moveInput;
        
        private KinematicCarController _carController;
        
        private float _previousSteerAction = 0f;
        private float _previousMotorAction = 0f;
        
        
        private float _lessonIndex;
        protected override void Awake()
        {
            base.Awake();
            _carController = GetComponent<KinematicCarController>();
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
            _carController.StartCar();
            _previousSteerAction = _carController.steerInput;
            _previousMotorAction = _carController.motorInput;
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

            var yawRate = sensingController.YawRate;
            sensor.AddObservation(yawRate); // -0.5 to 0.5
            

            // 6 Sensors

            var distanceSensors = new float[]
            {
                sensingController.DistanceSensor1,
                sensingController.DistanceSensor2,
                sensingController.DistanceSensor3,
                sensingController.DistanceSensor4,
                sensingController.DistanceSensor5,
                sensingController.DistanceSensor6,
            };
            foreach (var distanceSensor in distanceSensors)
            {
                sensor.AddObservation(distanceSensor); // 0 to 1
                // 6 Sensors
            }
            
            var normalizedSteerAngle = _carController.CurrentSteerAngle / _carController.maxSteerAngle;
            sensor.AddObservation(normalizedSteerAngle);
            
            sensor.AddObservation(_previousSteerAction); // -1 to 1
            sensor.AddObservation(_previousMotorAction);
            // Total Observations: 16
        }
        
        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            var moveAction = actionBuffers.ContinuousActions[0];
            var steerAction = actionBuffers.ContinuousActions[1];
            
            var verticalInput = Mathf.Clamp(moveAction, -1f, 1f);
            var horizontalInput = Mathf.Clamp(steerAction, -1f, 1f);

            _carController.motorInput = verticalInput;
            _carController.steerInput = horizontalInput;
            
            _previousSteerAction = horizontalInput;
            _previousMotorAction = verticalInput;
        }
        
        private void OnTriggerEnter(Collider other)
        {
        }
        
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuousActionsOut = actionsOut.ContinuousActions;
            continuousActionsOut[0] = _moveInput.y;
            continuousActionsOut[1] = _moveInput.x;
        }
    }
}