using System.Linq;
using TrajectoryPlanning_TestDemo.SensingUnit;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace TrajectoryPlanning_TestDemo.CarControl
{
    [RequireComponent(typeof(Rigidbody), typeof(CarController))]
    public class AutonomousCarController : Agent
    {
        [Header("Target Settings")] 
        [SerializeField] private BoxCollider targetCollider;
        [SerializeField] private SensingController sensingController;
        
        private PlayerControls _playerControls;
        private Vector2 _moveInput;
        
        private Rigidbody _rigidbody;
        private CarController _carController;
        
        private Transform _targetTransform;
        private BoxCollider _selfCollider;
        private int _previousInsideCorners;
        private float _prevDistanceToTarget;
        
        //private float _verticalInput;
        //private float _horizontalInput;
        
        protected override void Awake()
        {
            base.Awake();
            _rigidbody = GetComponent<Rigidbody>();
            _carController = GetComponent<CarController>();
            _playerControls = new PlayerControls();
            _targetTransform = targetCollider.transform;
            _selfCollider = GetComponent<BoxCollider>();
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
            
            // TODO: Set car position according to controller
            transform.localPosition = new Vector3(Random.Range(-0.7f, 0.7f), 0.01f, Random.Range(-0.5f, 0.4f));
            transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            
            _previousInsideCorners = GetCornersInside();
            _prevDistanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            var relativePosition = sensingController.RelativeTargetPosition;
            sensor.AddObservation(relativePosition.x);
            sensor.AddObservation(relativePosition.y);

            var distance = sensingController.Distance;
            sensor.AddObservation(distance);

            var relativeTargetForward = sensingController.RelativeTargetForward;
            sensor.AddObservation(relativeTargetForward.x);
            sensor.AddObservation(relativeTargetForward.y);

            var headingDot = sensingController.HeadingDot;
            var headingCrossY = sensingController.HeadingCrossY;
            sensor.AddObservation(headingDot);
            sensor.AddObservation(headingCrossY);

            var localVelocity = sensingController.LocalVelocity;
            sensor.AddObservation(localVelocity.x);
            sensor.AddObservation(localVelocity.y);
            
            var yawRate = sensingController.YawRate;
            sensor.AddObservation(yawRate);
            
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
                sensor.AddObservation(distanceSensor);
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
            
            var insideCorners = GetCornersInside();
            if (IsParked())
            {
                SetReward(4f);
                EndEpisode();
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
            
            if(transform.localPosition.x > 0.9f || transform.localPosition.x < -0.9f || 
               transform.localPosition.z > 0.9f || transform.localPosition.z < -0.9f)
            {
                SetReward(-1f);
                EndEpisode();
                return;
            }
            
            
            var distanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);

            if (_prevDistanceToTarget > distanceToTarget)
            {
                AddReward((_prevDistanceToTarget - distanceToTarget) * 0.05f);
                _prevDistanceToTarget = distanceToTarget;
            }
            
            var headingDot = Vector3.Dot(transform.forward, _targetTransform.forward);
            var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            
            if (distanceToTarget < 0.2f)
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
            
            AddReward(-0.1f/MaxStep);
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

            var l = _selfCollider.bounds.center - targetCollider.bounds.center;
            l.y = 0;
            var distanceToTargetCenter = l.magnitude;
            
            //Debug.Log($"InsideRatio: {insideRatio}, Speed: {speed}, Align: {align}, DistanceToTargetCenter: {distanceToTargetCenter}");
            
            return insideRatio >= 0.75f        
                   && speed < 0.05f            
                   && align > 0.95f           
                   && distanceToTargetCenter < 0.1f;
        }
        
        private int GetCornersInside()
        {
            var cornersInside = 0;
            foreach (var corner in GetWorldCorners(_selfCollider))
            {
                var closest = targetCollider.ClosestPoint(corner);
                if ((closest - corner).sqrMagnitude < 1e-4f)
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

    }
}