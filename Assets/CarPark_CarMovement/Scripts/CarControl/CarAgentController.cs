using System.Linq;
using ToonCarPack.CarControl;
using TrajectoryPlanning_TestDemo.CarControl;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace CarPark_CarMovement.CarControl
{
    [RequireComponent(typeof(Rigidbody))]
    public class CarAgentController : Agent
    {
        [Header("Target Settings")] 
        [SerializeField] private BoxCollider targetCollider;
        
        [Header("Car Settings")]
        [SerializeField] private float motorTorque = 2000f;
        [SerializeField] private float brakeTorque = 2000f;
        [SerializeField] private float handbrakeTorque = 4000f;
        [SerializeField] private float maxSpeed = 20f;
        [SerializeField] private float steerAngle = 30f;
        [SerializeField] private float steerAngleAtMaxSpeed = 10f;
        [SerializeField] private float centerOfMassOffset = -1f;
        [SerializeField] private float speed;
        
        [SerializeField] private TrialController trialController;

        private WheelController[] _wheels;
        private Rigidbody _rigidbody;
        private bool _isLight;

        private float _verticalInput;
        private float _horizontalInput;
        private bool _handbrakeInput;
        
        private PlayerControls _playerControls;
        private Vector2 _moveInput;
        
        private Transform _targetTransform;
        private BoxCollider _selfCollider;
        private int _previousInsideCorners;
        private float _prevDistanceToTarget;
        private Vector3 _prevPosition;

        protected override void Awake()
        {
            base.Awake();
            _rigidbody = GetComponent<Rigidbody>();
            _playerControls = new PlayerControls();
            _selfCollider = GetComponent<BoxCollider>();
            _targetTransform = targetCollider.transform;
            _prevPosition = transform.position;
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
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.linearVelocity = Vector3.zero;

            // // Connect to EnvironmentController to get the correct test position
            // if (EnvironmentController.Instance != null)
            // {
            //     EnvironmentController.Instance.ResetEnvironmentForEpisode(this.transform);
            // }
            // else
            // {
            //     // Fallback position if controller is missing
            //     transform.localPosition = Vector3.zero;
            // }

            // Keep existing logic below...
            _previousInsideCorners = GetCornersInside();
            _prevDistanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            var targetPos = _targetTransform.position;
            var localTargetPos = transform.InverseTransformPoint(targetPos);

            var tx = localTargetPos.x;
            var tz = localTargetPos.z;

            var distance = localTargetPos.magnitude;

            sensor.AddObservation(tx / 10f);
            sensor.AddObservation(tz / 10f);
            sensor.AddObservation(distance / 15f);
            
            var localTargetForward = transform.InverseTransformDirection(_targetTransform.forward);
            sensor.AddObservation(localTargetForward.x);
            sensor.AddObservation(localTargetForward.z);
            
            var toTarget = (targetPos - transform.position).normalized;
            var forward = transform.forward;

            var headingDot = Vector3.Dot(forward, toTarget);
            var headingCrossY = Vector3.Cross(forward, toTarget).y;

            sensor.AddObservation(headingDot);
            sensor.AddObservation(headingCrossY);
            
            var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            var vx = localVel.x;
            var vz = localVel.z;

            sensor.AddObservation(vx / 20f);
            sensor.AddObservation(vz / 20f);
            
            var yawRate = _rigidbody.angularVelocity.y;
            sensor.AddObservation(yawRate / 5f);
            
            var insideCorners = GetCornersInside();
            var insideRatio = insideCorners / 8f;

            sensor.AddObservation(insideRatio);
        }

        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            var moveAction = actionBuffers.ContinuousActions[0];
            var steerAction = actionBuffers.ContinuousActions[1];
            
            _verticalInput = Mathf.Clamp(moveAction, -1f, 1f);
            _horizontalInput = Mathf.Clamp(steerAction, -1f, 1f);
            
            var insideCorners = GetCornersInside();
            if (IsParked())
            {
                SetReward(4f);
                trialController.EndEpisode(EndEpisodeState.Parked);
                //EndEpisode();
                return;
            }
            else
            {
                //if (insideCorners > _previousInsideCorners)
                //{
                    AddReward((insideCorners - _previousInsideCorners) * 0.2f);
                    _previousInsideCorners = insideCorners;
                //}
            }
            
            if(transform.localPosition.x > 22f || transform.localPosition.x < -4f || 
               transform.localPosition.z > 14f || transform.localPosition.z < -14f)
            {
                SetReward(-1f);
                trialController.EndEpisode(EndEpisodeState.HitObstacle);
                //EndEpisode();
                return;
            }
            
            /*
            var distanceToTarget = Vector3.Distance(transform.position, _targetTransform.position);

            if (_prevDistanceToTarget > distanceToTarget)
            {
                AddReward((_prevDistanceToTarget - distanceToTarget) * 0.05f);
                _prevDistanceToTarget = distanceToTarget;
            }
            
            var headingDot = Vector3.Dot(transform.forward, _targetTransform.forward);
            var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            
            if (distanceToTarget < 2f)
            {
                // Yön hizalığına göre bonus
                var alignBonus = Mathf.Abs(headingDot); // -1..1 -> 0..1
                var alignReward = alignBonus * (1f / MaxStep) * 0.2f;
                AddReward(alignReward);

                // Yavaşlamak için
                var speed = new Vector2(localVel.x, localVel.z).magnitude;
                var speedRewardRaw = (0.5f - Mathf.Min(speed, 0.5f));
                var speedReward = speedRewardRaw * (1f / MaxStep) * 0.2f;
                AddReward(speedReward);
            }
            
            AddReward(-0.1f/MaxStep);*/
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuousActionsOut = actionsOut.ContinuousActions;
            continuousActionsOut[0] = _moveInput.y;
            continuousActionsOut[1] = _moveInput.x;
        }

        private bool IsParked()
        {
            var insideCorners = GetCornersInside();
            var insideRatio = insideCorners / 8f;
            
            var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            var speed = new Vector2(localVel.x, localVel.z).magnitude;
            
            var forward = transform.forward;
            var targetForward = _targetTransform.forward;
            var align = Mathf.Abs(Vector3.Dot(forward, targetForward)); 

            var distanceToTargetCenter = Vector3.Distance(
                _selfCollider.bounds.center,
                targetCollider.bounds.center
            );

            return insideRatio >= 0.9f        
                   && speed < 0.5f            
                   && align > 0.95f           
                   && distanceToTargetCenter < 1.0f;
        }

        
        private void Start()
        {
            var centerOfMass = _rigidbody.centerOfMass;
            centerOfMass.y += centerOfMassOffset;
            _rigidbody.centerOfMass = centerOfMass;

            _wheels = GetComponentsInChildren<WheelController>();
        }

        private Vector3 _prevVelocity;
        private void FixedUpdate()
        {
            ControlCar();
        }
        private void Update()
        {
            speed = Vector3.Distance(transform.position, _prevPosition) / Time.deltaTime;
            _prevPosition = transform.position;
        }

        private void ControlCar()
        {
            var maxSpeedMH = maxSpeed / 3.6f;
            var forwardSpeed = Vector3.Dot(transform.forward, _rigidbody.linearVelocity);
            var speedFactor = Mathf.InverseLerp(0, maxSpeedMH, Mathf.Abs(forwardSpeed));

            var currentMotorTorque = Mathf.Lerp(motorTorque, 0, speedFactor);
            var currentSteerAngle = Mathf.Lerp(steerAngle, steerAngleAtMaxSpeed, speedFactor);

            var isAccelerating = (int)Mathf.Sign(_verticalInput) == (int)Mathf.Sign(forwardSpeed);

            var steering = _horizontalInput * currentSteerAngle;
            var motor = isAccelerating ? _verticalInput * currentMotorTorque : 0f;
            var brake = isAccelerating ? 0f : Mathf.Abs(_verticalInput) * brakeTorque;
            var handBrake = _handbrakeInput ? handbrakeTorque : 0f;
            
            foreach (var wheel in _wheels)
            {
                wheel.SetSteerAngle(steering);
                wheel.SetMotorTorque(motor);
                wheel.SetBrakeTorque(brake);
                wheel.SetHandBrakeTorque(handBrake);
            }
        }

        private int GetCornersInside()
        {
            var cornersInside = 0;
            foreach (var corner in GetWorldCorners(_selfCollider))
            {
                var closest = targetCollider.ClosestPoint(corner);
                if ((closest - corner).sqrMagnitude < 1e-8f)
                    cornersInside++;
            }

            return cornersInside;
        }
        
        private static Vector3[] GetWorldCorners(BoxCollider box)
        {
            var t = box.transform;
            var c = box.center;
            var s = box.size * 0.5f;

            Vector3[] localOffsets =
            {
                new Vector3(-s.x, -s.y, -s.z),
                new Vector3(-s.x, -s.y,  s.z),
                new Vector3(-s.x,  s.y, -s.z),
                new Vector3(-s.x,  s.y,  s.z),
                new Vector3( s.x, -s.y, -s.z),
                new Vector3( s.x, -s.y,  s.z),
                new Vector3( s.x,  s.y, -s.z),
                new Vector3( s.x,  s.y,  s.z),
            };

            return localOffsets.Select(off => t.TransformPoint(c + off)).ToArray();
        }
        
        private void OnDrawGizmosSelected()
        {
            if(!_rigidbody) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(_rigidbody.position + _rigidbody.centerOfMass, 0.1f);
        }
    }
}