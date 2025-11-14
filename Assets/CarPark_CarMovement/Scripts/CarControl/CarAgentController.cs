using System.Linq;
using ToonCarPack.CarControl;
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
        
        protected override void Awake()
        {
            base.Awake();
            _rigidbody = GetComponent<Rigidbody>();
            _playerControls = new PlayerControls();
            _selfCollider = GetComponent<BoxCollider>();
            _targetTransform = targetCollider.transform;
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
            transform.localPosition = new Vector3(Random.Range(-6f,-1f), 0f, Random.Range(-6f,6f));
            transform.localRotation = Quaternion.Euler(0f, Random.Range(0f,90f), 0f);
            
            _targetTransform.localPosition = new Vector3(Random.Range(1f, 6f), 0.8728f, Random.Range(-6f, 6f));
            _targetTransform.localRotation = Quaternion.Euler(0f, Random.Range(0f,90f), 0f);
            _previousInsideCorners = GetCornersInside();
            _prevDistanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            var targetPosition = _targetTransform.localPosition;
            var localTargetPos = transform.InverseTransformPoint(targetPosition);

            var tx = localTargetPos.x;
            var tz = localTargetPos.z;

            var distance = localTargetPos.magnitude;

            sensor.AddObservation(tx / 10f);
            sensor.AddObservation(tz / 10f);
            sensor.AddObservation(distance / 15f);
            
            var localTargetForward = transform.InverseTransformDirection(_targetTransform.forward);
            sensor.AddObservation(localTargetForward.x);
            sensor.AddObservation(localTargetForward.z);
            
            var toTarget = (targetPosition - transform.position).normalized;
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
            
            
            // sensor.AddObservation(_targetTransform.localPosition); // 3
            // sensor.AddObservation(transform.localPosition); // 3
            // sensor.AddObservation(_targetTransform.forward); // 3
            // sensor.AddObservation(transform.forward); // 3
            // sensor.AddObservation(_rigidbody.linearVelocity); // 3
            // sensor.AddObservation(_rigidbody.angularVelocity); // 3
            
            // var position = transform.localPosition;
            // var targetPosition = _targetTransform.localPosition;
            //
            // var localTargetPos = transform.InverseTransformPoint(targetPosition);
            // sensor.AddObservation(localTargetPos / 10f); // 3
            //
            // var forward = transform.forward;
            // var toTarget = (targetPosition - position).normalized;
            // var headingDot = Vector3.Dot(forward, toTarget); // -1..1
            // sensor.AddObservation(headingDot); // 1
            //
            // var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            // sensor.AddObservation(localVel); // 3
            //
            // sensor.AddObservation((position - targetPosition) / 10f); // 3
            //
            // // Corners
            // foreach (var selfCorner in GetWorldCorners(_selfCollider))
            // {
            //     sensor.AddObservation(selfCorner / 10f); // 3 * 8 = 24
            // }
            //
            // // Target Corners
            // foreach (var targetCorner in GetWorldCorners(targetCollider))
            // {
            //     sensor.AddObservation(targetCorner / 10f); // 3 * 8 = 24
            // }
            //
            // // Gas, Steer
            // sensor.AddObservation(_verticalInput); // 1
            // sensor.AddObservation(_horizontalInput); // 1
            
            // 10 + 24 + 24 + 2 = 60
        }

        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            //var moveAction = actionBuffers.DiscreteActions[0];
            //var steerAction = actionBuffers.DiscreteActions[1];

            // _verticalInput = moveAction switch
            // {
            //     0 => -1f,
            //     1 => 0f,
            //     2 => 1f,
            //     _ => _verticalInput
            // };
            // _horizontalInput = steerAction switch
            // {
            //     0 => -1f,
            //     1 => 0f,
            //     2 => 1f,
            //     _ => _horizontalInput
            // };
            var moveAction = actionBuffers.ContinuousActions[0];
            var steerAction = actionBuffers.ContinuousActions[1];
            
            _verticalInput = Mathf.Clamp(moveAction, -1f, 1f);
            _horizontalInput = Mathf.Clamp(steerAction, -1f, 1f);
            
            var insideCorners = GetCornersInside();
            if (insideCorners == 8)
            {
                SetReward(1f);
                EndEpisode();
                return;
            }
            else
            {
                AddReward((insideCorners - _previousInsideCorners) * 0.1f);
            }
            
            if(transform.localPosition.x > 10f || transform.localPosition.x < -10f || 
               transform.localPosition.z > 10f || transform.localPosition.z < -10f)
            {
                SetReward(-1f);
                EndEpisode();
                return;
            }
            
            var distanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
            
            AddReward((_prevDistanceToTarget - distanceToTarget) * 0.05f);
            
            AddReward(-0.2f/MaxStep);
            
            _previousInsideCorners = insideCorners;
            _prevDistanceToTarget = distanceToTarget;
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            // var discreteActionsOut = actionsOut.DiscreteActions;
            // discreteActionsOut[0] = _moveInput.y switch
            // {
            //     < -0.1f => 0,
            //     > 0.1f => 2,
            //     _ => 1
            // };
            // discreteActionsOut[1] = _moveInput.x switch
            // {
            //     < -0.1f => 0,
            //     > 0.1f => 2,
            //     _ => 1
            // };
            var continuousActionsOut = actionsOut.ContinuousActions;
            continuousActionsOut[0] = _moveInput.y;
            continuousActionsOut[1] = _moveInput.x;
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