using System.Linq;
using TrajectoryPlanning_TestDemo.SensingUnit;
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
        [SerializeField] private BoxCollider selfCollider;
        
        private PlayerControls _playerControls;
        private Vector2 _moveInput;
        
        private Rigidbody _rigidbody;
        private CarController _carController;
        
        private Transform _targetTransform;
        private float _prevDistanceToTarget;
        
        private float _lessonIndex;
        protected override void Awake()
        {
            base.Awake();
            _rigidbody = GetComponent<Rigidbody>();
            _carController = GetComponent<CarController>();
            _playerControls = new PlayerControls();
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
            CurriculumBegin();
        }
        
        private void CurriculumBegin()
        {
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.linearVelocity = Vector3.zero;
            
            _prevDistanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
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
            var center = selfCollider.center;
            var targetCenter = targetCollider.center;
            
            var moveAction = actionBuffers.ContinuousActions[0];
            var steerAction = actionBuffers.ContinuousActions[1];
            
            var verticalInput = Mathf.Clamp(moveAction, -1f, 1f);
            var horizontalInput = Mathf.Clamp(steerAction, -1f, 1f);
            
            _carController.SetInput(verticalInput, horizontalInput, false);
        }
        
        private void OnTriggerEnter(Collider other)
        {
            if(other.CompareTag("Obstacle"))
            {
                EndEpisode();
                return;
            }

            if (other.CompareTag("Wall"))
            {
                EndEpisode();
                return;
            }
        }
        
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuousActionsOut = actionsOut.ContinuousActions;
            continuousActionsOut[0] = _moveInput.y;
            continuousActionsOut[1] = _moveInput.x;
        }
        
        private bool IsParked(float insideRatioThreshold = 0.95f, float speedThreshold = 0.05f,
            float alignThreshold = 0.95f, float distanceThreshold = 0.1f)
        {
            var insideCorners = GetCornersInside();
            var insideRatio = insideCorners / 8f;
            
            var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            var speed = new Vector2(localVel.x, localVel.z).magnitude;
            
            var forward = transform.forward;
            var targetForward = _targetTransform.forward;
            var align = Mathf.Abs(Vector3.Dot(forward, targetForward));

            var l = selfCollider.bounds.center - targetCollider.bounds.center;
            l.y = 0;
            var distanceToTargetCenter = l.magnitude;
            
            //Debug.Log($"InsideRatio: {insideRatio}, Speed: {speed}, Align: {align}, DistanceToTargetCenter: {distanceToTargetCenter}");
            
            return insideRatio >= insideRatioThreshold        
                   && speed < speedThreshold            
                   && align > alignThreshold           
                   && distanceToTargetCenter < distanceThreshold;
        }
        
        private int GetCornersInside()
        {
            var cornersInside = 0;
            foreach (var corner in GetWorldCorners(selfCollider))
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