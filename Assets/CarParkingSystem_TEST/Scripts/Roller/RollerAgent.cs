using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

namespace CarParkingSystem_TEST.Roller
{
    public class RollerAgent : Agent
    {
        [SerializeField] private float forceMultiplier = 10f;
        [SerializeField] private Transform targetTransform;
        private Rigidbody _rigidbody;
        
        private PlayerControls _playerControls;
        private Vector2 _moveInput;

        protected override void Awake()
        {
            base.Awake();
            _playerControls = new PlayerControls();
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
            if (transform.localPosition.y < 0)
            {
                _rigidbody.angularVelocity = Vector3.zero;
                _rigidbody.linearVelocity = Vector3.zero;
                transform.localPosition = new Vector3(0, 0.5f, 0);
            }
            
            targetTransform.localPosition = new Vector3(Random.Range(-4f, 4f), 0.5f, Random.Range(-4f, 4f));
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            sensor.AddObservation(targetTransform.localPosition);
            sensor.AddObservation(transform.localPosition);
            
            sensor.AddObservation(_rigidbody.linearVelocity.x);
            sensor.AddObservation(_rigidbody.linearVelocity.z);
        }

        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            var controlSignal = Vector3.zero;
            controlSignal.x = actionBuffers.ContinuousActions[0];
            controlSignal.z = actionBuffers.ContinuousActions[1];
            _rigidbody.AddForce(controlSignal * forceMultiplier);
            
            var distanceToTarget = Vector3.Distance(transform.localPosition, targetTransform.localPosition);

            if (distanceToTarget < 1.42f)
            {
                SetReward(1.0f);
                EndEpisode();
            }
            else if (transform.localPosition.y < 0f)
            {
                EndEpisode();
            }
            SetReward(1f / MaxStep * (1f - Mathf.Clamp01(distanceToTarget / 8f)));
        }
        
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuousActionsOut = actionsOut.ContinuousActions;
            continuousActionsOut[0] = _moveInput.x;
            continuousActionsOut[1] = _moveInput.y;
        }
        
    }
}