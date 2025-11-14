using UnityEngine;

namespace ToonCarPack.CarControl
{
    public class WheelController : MonoBehaviour
    {
        [SerializeField] private WheelCollider wheelCollider;
        [SerializeField] private Transform wheelSteerTransform;
        [SerializeField] private Transform wheelRotTransform;
        [SerializeField] private bool isSteerable = true;
        [SerializeField] private bool isMotorized = true;
        [SerializeField] private bool isHandBrakable = true;
        
        public WheelCollider WheelCollider => wheelCollider;
        public bool IsSteerable => isSteerable;
        public bool IsMotorized => isMotorized;
        
        private Vector3 _wheelOffset;
        private Transform _wheelParentTransform;

        private float _steeringAngle;
        private void Start()
        {
            _wheelParentTransform = transform.parent;
            wheelCollider.GetWorldPose(out var wheelPosition, out var wheelRotation);
            _wheelOffset = _wheelParentTransform.InverseTransformDirection(wheelSteerTransform.position - wheelPosition);
        }

        private void FixedUpdate()
        {
            SetSteerAngle();
            SetWheelPosition();
            SetWheelRotations();
        }

        private void SetSteerAngle()
        {
            wheelCollider.steerAngle = Mathf.MoveTowards(wheelCollider.steerAngle, _steeringAngle, Time.deltaTime * 300);
        }

        private void SetWheelPosition()
        {
            wheelCollider.GetWorldPose(out var wheelPosition, out var wheelRotation);
            wheelSteerTransform.position = wheelPosition + _wheelParentTransform.TransformDirection(_wheelOffset);
        }

        private void SetWheelRotations()
        {
            var steerAngle = wheelCollider.steerAngle;
            wheelSteerTransform.localRotation = Quaternion.Euler(0, steerAngle, 0);
            
            var wheelRpm = wheelCollider.rpm;
            wheelRotTransform.Rotate(Vector3.up,-Time.deltaTime * wheelRpm * 6, Space.Self);
        }

        public void SetSteerAngle(float angle)
        {
            if(!isSteerable) return;
            _steeringAngle = angle;
        }
        
        public void SetMotorTorque(float torque)
        {
            if(!isMotorized) return;
            wheelCollider.motorTorque = torque;
        }
        
        public void SetBrakeTorque(float torque)
        {
            wheelCollider.brakeTorque = torque;
        }

        public void SetHandBrakeTorque(float torque)
        {
            if (!isHandBrakable) return;
            wheelCollider.brakeTorque = torque;
        }
    }
}