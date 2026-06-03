using UnityEngine;

namespace KinematicModel.CarControl
{
    public enum DriveState
    {
        Accelerating,
        Coasting,
        ActiveBraking,
        Idle
    }

    public class KinematicCarController : MonoBehaviour
    {
        public float maxSpeed = 0.2304f;
        
        [Header("Real Car Parameters")]
        [Tooltip("Distance between forward and backward wheel distance (m)")]
        public float wheelbase = 0.25f;
        [Tooltip("Max angle in (degree)")]
        public float maxSteerAngle = 30.0f;
        [Tooltip("Steering servo speed in (degrees/second)")]
        public float steerSpeed = 60.0f;

        [Header("Domain Randomization (ML-Agents)")]
        [Tooltip("Simulate real-world mechanical and electrical noise (m/s^2)")]
        public float accelerationNoiseAmplitude = 0.02f;

        [Header("Wheel Visuals")]
        [Tooltip("Radius of the wheels in meters to calculate rolling speed")]
        public float wheelRadius = 0.05f; 
        [Tooltip("Assign front wheel transforms here")]
        public Transform[] frontWheels;
        [Tooltip("Assign front axes transforms here")]
        public Transform[] frontAxes;
        [Tooltip("Assign rear wheel transforms here")]
        public Transform[] rearWheels;
        
        private float _currentSpeed = 0f;
        private float _currentSteerAngle = 0f;
        private float _heading = 0f;
        private float _wheelRotation = 0f;

        [Header("ML-Agents Input")]
        public float motorInput = 0f;
        public float steerInput = 0f;

        [Header("Debug Information (Read Only)")]
        [SerializeField] private DriveState _currentState = DriveState.Idle;
        [SerializeField] private float _currentAcceleration = 0f;
        
        public float CurrentSteerAngle => _currentSteerAngle;
        
        public void StartCar()
        {
            _heading = transform.eulerAngles.y * Mathf.Deg2Rad;
        }

        public void ResetCar()
        {
            _currentSpeed = 0f;
            _currentSteerAngle = 0f;
            _heading = transform.eulerAngles.y * Mathf.Deg2Rad;
            _wheelRotation = 0f;
            _currentAcceleration = 0f;
            _currentState = DriveState.Idle;
        }

        public void SetInput(float vertical, float horizontal, bool handbrake = false)
        {
            motorInput = Mathf.Clamp(vertical, -1f, 1f);
            steerInput = Mathf.Clamp(horizontal, -1f, 1f);
        }

        private void Update()
        {
            // 1. Calculate Target Steer
            var targetSteerAngle = steerInput * maxSteerAngle;
            _currentSteerAngle = Mathf.MoveTowards(
                _currentSteerAngle,
                targetSteerAngle,
                steerSpeed * Time.deltaTime);

            // 2. State Machine & Dynamics Calculation
            float absV = Mathf.Abs(_currentSpeed);
            float absA = 0f;
            float signV = Mathf.Sign(_currentSpeed);

            if (absV < 0.001f)
                signV = 0f;

            bool hasInput = Mathf.Abs(motorInput) > 0.01f;

            bool isSameDirection =
                (motorInput > 0f && _currentSpeed >= -0.001f) ||
                (motorInput < 0f && _currentSpeed <= 0.001f);

            if (!hasInput && absV < 0.001f)
                _currentState = DriveState.Idle;
            else if (!hasInput)
                _currentState = DriveState.Coasting;
            else if (isSameDirection)
                _currentState = DriveState.Accelerating;
            else
                _currentState = DriveState.ActiveBraking;

            // Motor input magnitude.
            // Veriler motorInput = 1 iken toplandığı için,
            // 0-1 arası inputlarda ivmeyi yaklaşık lineer ölçekliyoruz.
            float inputStrength = Mathf.Abs(motorInput);

            // İdeal ivmeyi regresyon modellerinden hesapla
            switch (_currentState)
            {
                case DriveState.Idle:
                    absA = 0f;
                    break;

                case DriveState.Accelerating:
                    absA = Mathf.Max(0f, -1.512337f * absV + 0.347756f);
                    absA *= inputStrength;
                    break;

                case DriveState.Coasting:
                    // Coasting motor input'tan bağımsızdır.
                    absA = 0.333810f * absV + 0.080479f;
                    break;

                case DriveState.ActiveBraking:
                    absA = 1.470961f * absV + 0.535008f;
                    absA *= inputStrength;
                    break;
            }

            // Domain Randomization
            if (_currentState != DriveState.Idle)
            {
                float currentNoise = Random.Range(
                    -accelerationNoiseAmplitude,
                    accelerationNoiseAmplitude);

                absA = Mathf.Max(0f, absA + currentNoise);
            }

            // İvmeyi hıza uygula
            if (_currentState == DriveState.Idle)
            {
                _currentSpeed = 0f;
                _currentAcceleration = 0f;
            }
            else if (_currentState == DriveState.Accelerating)
            {
                _currentAcceleration = absA * Mathf.Sign(motorInput);
                _currentSpeed += _currentAcceleration * Time.deltaTime;
            }
            else if (_currentState == DriveState.Coasting || _currentState == DriveState.ActiveBraking)
            {
                _currentAcceleration = -absA * signV;

                float delta = absA * Time.deltaTime;

                if (delta >= absV)
                    _currentSpeed = 0f;
                else
                    _currentSpeed -= signV * delta;
            }

            // 3. Calculate kinematic movement
            var angularVelocity = 0f;

            if (Mathf.Abs(_currentSteerAngle) > 0.01f)
            {
                var turnRadius = wheelbase / Mathf.Tan(_currentSteerAngle * Mathf.Deg2Rad);
                angularVelocity = _currentSpeed / turnRadius;
            }

            _heading += angularVelocity * Time.deltaTime;

            var velocityX = _currentSpeed * Mathf.Sin(_heading);
            var velocityZ = _currentSpeed * Mathf.Cos(_heading);

            // 4. Apply position and rotation to the car body
            transform.position += new Vector3(velocityX, 0f, velocityZ) * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0f, _heading * Mathf.Rad2Deg, 0f);

            // 5. Update wheel visuals
            //UpdateWheels();
        }

        private void UpdateWheels()
        {
            var distanceTraveled = _currentSpeed * Time.deltaTime;
            var circumference = 2f * Mathf.PI * wheelRadius;
            var rotationStep = (distanceTraveled / circumference) * 360f;
            
            _wheelRotation += rotationStep;

            foreach (var wheel in frontWheels)
            {
                if (wheel)
                {
                    wheel.localRotation = Quaternion.Euler(
                        -_wheelRotation,
                        _currentSteerAngle,
                        0f);
                }
            }
            
            foreach (var axe in frontAxes)
            {
                if (axe)
                {
                    axe.localRotation = Quaternion.Euler(
                        0f,
                        _currentSteerAngle,
                        0f);
                }
            }

            foreach (var wheel in rearWheels)
            {
                if (wheel)
                {
                    wheel.localRotation = Quaternion.Euler(
                        -_wheelRotation,
                        0f,
                        0f);
                }
            }
        }
    }
}