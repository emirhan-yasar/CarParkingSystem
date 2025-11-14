using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
using UnityEngine.Serialization;

namespace CarParkingSystem_TEST.AgentCar
{
    public class CarAgent : Agent
    {
        [SerializeField] private float forceMultiplier = 10f;
        [SerializeField] private float steeringMultiplier = 5f;
        [SerializeField] private float maxSpeed = 10f;
        [SerializeField] private float maxAngularSpeed = 5f;
        [SerializeField] private float distance;
        [SerializeField] private int step;
        
        [SerializeField] private Transform targetTransform;
        private Rigidbody _rigidbody;
        
        private PlayerControls _playerControls;
        private Vector2 _moveInput;
        private Transform _transform;
        private float _prevDistanceToTarget;
        private float _prevRotationDiff;

        protected override void Awake()
        {
            base.Awake();
            _playerControls = new PlayerControls();
            _transform = transform;
        }
        private void Start()
        {
            _rigidbody = GetComponent<Rigidbody>();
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
            _prevDistanceToTarget = Vector3.Distance(transform.localPosition, targetTransform.localPosition);
            _prevRotationDiff = Quaternion.Angle(targetTransform.localRotation, _transform.localRotation);
            
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.linearVelocity = Vector3.zero;
            transform.localPosition = new Vector3(Random.Range(-4f,4f), 0.5f, Random.Range(-4f,4f));
            transform.localRotation = Quaternion.Euler(0f, Random.Range(0f,360f), 0f);
            
            targetTransform.localPosition = new Vector3(Random.Range(-4f, 4f), 0.5f, Random.Range(-4f, 4f));
            targetTransform.localRotation = Quaternion.Euler(0f, Random.Range(0f,360f), 0f);
            step = 0;
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            var toTarget = (targetTransform.position - _transform.position);
            var toTargetDir = toTarget.normalized;

            var heading = Vector3.Dot(_transform.forward, toTargetDir); // [-1,1]
            var side    = Vector3.Dot(_transform.right,   toTargetDir); // [-1,1]
            
            var angle = Quaternion.Angle(targetTransform.localRotation, _transform.localRotation) / 180f; // [0,1]
            
            sensor.AddObservation(_transform.localPosition);
            sensor.AddObservation(targetTransform.localPosition);
            sensor.AddObservation(_rigidbody.linearVelocity.x);
            sensor.AddObservation(_rigidbody.linearVelocity.z);
            sensor.AddObservation(_rigidbody.angularVelocity.y);
            sensor.AddObservation(heading);
            sensor.AddObservation(side);
            sensor.AddObservation(angle);
        }

        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            var accelerateSignal = actionBuffers.ContinuousActions[0];
            var steeringSignal = actionBuffers.ContinuousActions[1];

            var currentVelocity = _rigidbody.linearVelocity;
            var newVelocity = currentVelocity + (_transform.forward * (accelerateSignal * forceMultiplier * Time.fixedDeltaTime));
            newVelocity = Vector3.ClampMagnitude(newVelocity, maxSpeed);
            _rigidbody.linearVelocity = newVelocity;

            var currentSpeed = newVelocity.magnitude;
            
            var localSteeringMultiplier = maxAngularSpeed * (currentSpeed / maxSpeed);
            var currentAngularVelocity = _rigidbody.angularVelocity;
            var newAngularVelocityY = currentAngularVelocity.y + (steeringSignal * localSteeringMultiplier * steeringMultiplier * Time.fixedDeltaTime);
            newAngularVelocityY = Mathf.Clamp(newAngularVelocityY, -maxAngularSpeed, maxAngularSpeed);
            currentAngularVelocity.y = newAngularVelocityY;
            _rigidbody.angularVelocity = currentAngularVelocity;
            
            var localPosition = _transform.localPosition;
            
            var distanceToTarget = Vector3.Distance(localPosition, targetTransform.localPosition);
            var rotationDiff = Quaternion.Angle(targetTransform.localRotation, _transform.localRotation);

            distance = distanceToTarget;
            
            var distanceCheck = distanceToTarget < 0.3f;
            var rotationCheck = rotationDiff < 20f;

            if (distanceCheck && rotationCheck)
            {
                var mainDistanceReward = (1f - 0.5f * distanceToTarget / 0.3f);
                var mainRotationReward = (1f - rotationDiff / 20f);
                var mainReward = mainDistanceReward + mainRotationReward;
                
                AddReward(mainReward);
                EndEpisode();
            }
            else if (localPosition.x < -9f || localPosition.x > 9f ||
                     localPosition.z < -9f || localPosition.z > 9f ||
                     localPosition.y < 0f)
            {
                // Penalty for going out of bounds
                SetReward(-2f);
                EndEpisode();
            }

            step++;

            var deltaPosReward = (_prevDistanceToTarget - distanceToTarget) / 8f;
            var stepReward = 0f;
            stepReward += deltaPosReward * 0.2f;

            if (distanceCheck)
            {
                var deltaRotReward = (_prevRotationDiff - rotationDiff) / 180f;
                stepReward += deltaRotReward * 0.2f;
            }

            stepReward -= 1f / MaxStep;
            AddReward(stepReward);
            
            _prevDistanceToTarget = distanceToTarget;
            _prevRotationDiff = rotationDiff;
        }
        
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuousActionsOut = actionsOut.ContinuousActions;
            continuousActionsOut[0] = _moveInput.y;
            continuousActionsOut[1] = _moveInput.x;
        }
    }
}