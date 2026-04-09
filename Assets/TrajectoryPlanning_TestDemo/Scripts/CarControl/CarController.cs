using ToonCarPack.CarControl;
using UnityEngine;

namespace TrajectoryPlanning_TestDemo.CarControl
{
    public class CarController : MonoBehaviour
    {
        [Header("Car Settings")]
        [SerializeField] private float motorTorque = 2000f;
        [SerializeField] private float brakeTorque = 2000f;
        [SerializeField] private float handbrakeTorque = 4000f;
        [SerializeField] private float maxSpeed = 20f;
        [SerializeField] private float steerAngle = 30f;
        [SerializeField] private float steerAngleAtMaxSpeed = 10f;
        [SerializeField] private float centerOfMassOffset = -1f;
        [SerializeField] private float speed;
        [SerializeField] private float maxSpeedAchieved;
        
        private WheelController[] _wheels;
        private Rigidbody _rigidbody;
        
        private Vector3 _prevPosition;
        
        private float _verticalInput;
        private float _horizontalInput;
        private bool _handbrakeInput;

        private bool _movementEnabled = false;

        public void StartCar()
        {
            _movementEnabled = true;
        }

        public void StopCar()
        {
            //_movementEnabled = false;
            foreach (var wheel in _wheels)
            {
                wheel.SetSteerAngle(0);
                wheel.SetMotorTorque(0);
                wheel.SetBrakeTorque(0);
                wheel.SetHandBrakeTorque(0);
            }
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }
        
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _movementEnabled = true;    
        }
        private void Start()
        {
            var centerOfMass = _rigidbody.centerOfMass;
            centerOfMass.y += centerOfMassOffset;
            _rigidbody.centerOfMass = centerOfMass;

            _wheels = GetComponentsInChildren<WheelController>();
            _prevPosition = transform.position;
        }
        private void FixedUpdate()
        {
            if(!_movementEnabled)
                return;
            ControlCar();
        }

        private void Update()
        {
            speed = Vector3.Distance(transform.position, _prevPosition) / Time.deltaTime;
            if (speed > maxSpeedAchieved)
                maxSpeedAchieved = speed;
            _prevPosition = transform.position;
        }

        private void ControlCar()
        {
            var maxSpeedMH = maxSpeed / 3.6f;
            var forwardSpeed = Vector3.Dot(transform.forward, _rigidbody.linearVelocity);
            var speedFactor = Mathf.InverseLerp(0, maxSpeedMH, Mathf.Abs(forwardSpeed));

            var currentMotorTorque = Mathf.Lerp(motorTorque, 0, speedFactor);
            var currentSteerAngle = Mathf.Lerp(steerAngle, steerAngleAtMaxSpeed, speedFactor);

            var isAccelerating = forwardSpeed <= 0.00001f || ((int)Mathf.Sign(_verticalInput) == (int)Mathf.Sign(forwardSpeed));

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

        public void SetInput(float vertical, float horizontal, bool handbrake)
        {
            _verticalInput = Mathf.Clamp(vertical, -1f, 1f);
            _horizontalInput = Mathf.Clamp(horizontal, -1f, 1f);
            _handbrakeInput = handbrake;
        }
        
        private void OnDrawGizmosSelected()
        {
            if(!_rigidbody) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(_rigidbody.position + _rigidbody.centerOfMass, 0.1f);
        }
    }
}