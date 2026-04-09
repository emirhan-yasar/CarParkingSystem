using UnityEngine;

namespace KinematicModel.CarControl
{
    public class KinematicCarController : MonoBehaviour
    {
        [Header("Real Car Parameters")]
        [Tooltip("Distance between forward and backward wheel distance (m)")]
        public float wheelbase = 0.25f;
        [Tooltip("Max speed in (m/s)")]
        public float maxSpeed = 1.0f;
        [Tooltip("Max angle in (degree)")]
        public float maxSteerAngle = 30.0f;
        [Tooltip("Acceleration from zero to max in (m/s^2)")]
        public float startAccelerationRate = 2.0f;
        [Tooltip("Acceleration from max to zero in (m/s^2)")]
        public float endAccelerationRate = 2.0f;
        [Tooltip("Steering servo speed in (degrees/second)")]
        public float steerSpeed = 60.0f;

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
        }

        public void SetInput(float vertical, float horizontal, bool handbrake = false)
        {
            motorInput = Mathf.Clamp(vertical, -1f, 1f);
            steerInput = Mathf.Clamp(horizontal, -1f, 1f);
        }

        private void Update()
        {
            // 1. Calculate target inputs
            var targetSpeed = motorInput * maxSpeed;
            var targetSteerAngle = steerInput * maxSteerAngle;

            var accelerationRate = Mathf.Abs(motorInput) < 0.1 ? endAccelerationRate : startAccelerationRate;
            // 2. Apply acceleration and steering interpolation
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, accelerationRate * Time.deltaTime);
            _currentSteerAngle = Mathf.MoveTowards(_currentSteerAngle, targetSteerAngle, steerSpeed * Time.deltaTime);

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
            transform.position += new Vector3(velocityX, 0, velocityZ) * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0, _heading * Mathf.Rad2Deg, 0);

            // 5. Update wheel visuals
            UpdateWheels();
        }

        private void UpdateWheels()
        {
            // Calculate how much the wheels should roll based on the distance traveled
            // Distance = Speed * Time
            // Circumference = 2 * PI * Radius
            // Rotation Step (Degrees) = (Distance / Circumference) * 360
            var distanceTraveled = _currentSpeed * Time.deltaTime;
            var circumference = 2f * Mathf.PI * wheelRadius;
            var rotationStep = (distanceTraveled / circumference) * 360f;
            
            _wheelRotation += rotationStep;

            // Apply rotation to front wheels (Steering + Rolling)
            foreach (var wheel in frontWheels)
            {
                if (wheel)
                {
                    // Local X-axis handles the rolling, Local Y-axis handles the steering
                    wheel.localRotation = Quaternion.Euler(-_wheelRotation, _currentSteerAngle, 0f);
                }
            }
            
            // Apply rotation to front axes (Steering)
            foreach (var axe in frontAxes)
            {
                if (axe)
                {
                    // Local Y-axis handles the steering
                    axe.localRotation = Quaternion.Euler(0f, _currentSteerAngle, 0f);
                }
            }

            // Apply rotation to rear wheels (Only Rolling)
            foreach (var wheel in rearWheels)
            {
                if (wheel)
                {
                    // Rear wheels do not steer, so Y-axis remains 0
                    wheel.localRotation = Quaternion.Euler(-_wheelRotation, 0f, 0f);
                }
            }
        }
    }
}