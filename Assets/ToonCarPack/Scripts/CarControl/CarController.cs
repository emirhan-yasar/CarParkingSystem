using UnityEngine;
using UnityEngine.InputSystem;

namespace ToonCarPack.CarControl
{
    [RequireComponent(typeof(Rigidbody))]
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

        [Header("Visuals")]
        [SerializeField] private CarLightController[] frontLights;
        [SerializeField] private CarLightController[] rearLights;
        
        private WheelController[] _wheels;
        private Rigidbody _rigidbody;
        private bool _isLight;

        private float _verticalInput;
        private float _horizontalInput;
        private bool _handbrakeInput;
        private bool _lightInput;
        
        private Vector3 _prevPosition;
        
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
        }
        
        private void Start()
        {
            var centerOfMass = _rigidbody.centerOfMass;
            centerOfMass.y += centerOfMassOffset;
            _rigidbody.centerOfMass = centerOfMass;

            _wheels = GetComponentsInChildren<WheelController>();
            frontLights[0].TurnOff();
            frontLights[1].TurnOff();
            _prevPosition = transform.position;
        }

        private void Update()
        {
            GetInputs();
            ControlLights();
            speed = Vector3.Distance(transform.position, _prevPosition) / Time.deltaTime;
            _prevPosition = transform.position;
        }

        private void GetInputs()
        {
            _verticalInput = Keyboard.current.wKey.isPressed ? 1f : Keyboard.current.sKey.isPressed ? -1f : 0f;
            _horizontalInput = Keyboard.current.dKey.isPressed ? 1f : Keyboard.current.aKey.isPressed ? -1f : 0f;
            _handbrakeInput = Keyboard.current.spaceKey.isPressed;
            _lightInput = Keyboard.current.lKey.wasPressedThisFrame;
            //_verticalInput = Input.GetAxis("Vertical");
            //_horizontalInput = Input.GetAxis("Horizontal");
            //_handbrakeInput = Input.GetKey(KeyCode.Space);
            //_lightInput = Input.GetKeyDown(KeyCode.L);
        }

        private Vector3 _prevVelocity;
        private void FixedUpdate()
        {
            //if (Mathf.Abs(_verticalInput) < 0.01f && Mathf.Abs(_horizontalInput) < 0.01f && !_handbrakeInput)
              //  return;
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

        private void ControlLights()
        {
            var isBraking = _verticalInput < 0 || _handbrakeInput;
            if(isBraking)
            {
                foreach (var rearLight in rearLights)
                    rearLight.TurnOn();
            }
            else
            {
                foreach (var rearLight in rearLights)
                    rearLight.TurnOff();
            }
            
            if(_lightInput)
                TurnFrontLightOnOff();
        }

        private void TurnFrontLightOnOff()
        {
            if(_isLight)
                TurnFrontLightOff();
            else
                TurnFrontLightOn();
        }

        private void TurnFrontLightOn()
        {
            _isLight = true;
            foreach (var frontLight in frontLights)
                frontLight.TurnOn();
        }
        private void TurnFrontLightOff()
        {
            _isLight = false;
            foreach (var frontLight in frontLights)
                frontLight.TurnOff();
        }

        private void OnDrawGizmosSelected()
        {
            if(!_rigidbody) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(_rigidbody.position + _rigidbody.centerOfMass, 0.01f);
        }
    }
}