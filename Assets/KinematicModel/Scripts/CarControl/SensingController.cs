using System;
using RootedSurvival.EditorTools;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace KinematicModel.CarControl
{
    [Serializable]
    public struct DistanceSensor
    {
        [ScenePositionHandle]public Vector3 position;
        public float angle;
    }
    public class SensingController : MonoBehaviour
    {
        [SerializeField] private DistanceSensor[] distanceSensors;
        [SerializeField] private Transform parkingSpotTransform;
        [SerializeField] private LayerMask obstacleLayerMask;
        [SerializeField] private float sensorResolution = 1f;
        [SerializeField] private float sensorAngle = 15f;
        [SerializeField] private bool debugMode = false;
        public float Distance => Vector3.Distance(transform.position,
            new Vector3(parkingSpotTransform.position.x, transform.position.y, parkingSpotTransform.position.z));
        public float SignedAngle => Vector3.SignedAngle(transform.forward,
            new Vector3(parkingSpotTransform.position.x, transform.position.y, parkingSpotTransform.position.z) - transform.position,
            Vector3.up);
        
        public float Angle => SignedAngle < 0 ? 360 + SignedAngle : SignedAngle;
        
        public Vector2 RelativeTargetPosition => new Vector2(Distance * Mathf.Sin(SignedAngle * Mathf.Deg2Rad),
                Distance * Mathf.Cos(SignedAngle * Mathf.Deg2Rad));

        public Vector2 RelativeTargetForward
        {
            get
            {
                var forward = transform.InverseTransformDirection(parkingSpotTransform.forward);
                return new Vector2(forward.x, forward.z);
            }
        }

        public float HeadingDot
        {
            get
            {
                var targetVec = (parkingSpotTransform.position - transform.position);
                targetVec.y = 0;
                return Vector3.Dot(transform.forward, targetVec.normalized);
            }
        }

        public float HeadingCrossY
        {
            get
            {
                var targetVec = (parkingSpotTransform.position - transform.position);
                targetVec.y = 0;
                return Vector3.Cross(transform.forward, targetVec.normalized).y;
            }
        }

        public Vector2 LocalVelocity => _localVelocity;
        
        public float YawRate => _yawRate;
        
        public float D1 => GetDistanceSensorReading(distanceSensors[0]);
        public float D2 => GetDistanceSensorReading(distanceSensors[1]);
        public float D3 => GetDistanceSensorReading(distanceSensors[2]);
        public float D4 => GetDistanceSensorReading(distanceSensors[3]);
        public float D5 => GetDistanceSensorReading(distanceSensors[4]);
        public float D6 => GetDistanceSensorReading(distanceSensors[5]);
        
        // public float DistanceSensor1 => GetDistanceSensorReading(0f);
        // public float DistanceSensor2 => GetDistanceSensorReading(45f);
        // public float DistanceSensor3 => GetDistanceSensorReading(-45f);
        // public float DistanceSensor4 => GetDistanceSensorReading(90f);
        // public float DistanceSensor5 => GetDistanceSensorReading(-90f);
        // public float DistanceSensor6 => GetDistanceSensorReading(135f);
        // public float DistanceSensor7 => GetDistanceSensorReading(-135f);
        // public float DistanceSensor8 => GetDistanceSensorReading(180f);
        
        [SerializeField] private float distance;
        [SerializeField] private float signedAngle;
        [SerializeField] private float angle;
        [SerializeField] private Vector2 relativeTargetPosition;

        private Vector3 _prevPos;
        private Vector3 _pos;
        
        private float _previousYRotation;
        private float _yawRate;
        private Vector2 _localVelocity;
        
        public float DistanceSensor1;
        public float DistanceSensor2;
        public float DistanceSensor3;
        public float DistanceSensor4;
        public float DistanceSensor5;
        public float DistanceSensor6;

        private Transform _transform;
        

        private void Start()
        {
            _transform = transform;
            _prevPos = _transform.position;
            _pos = _prevPos;
            _previousYRotation = _transform.eulerAngles.y;
        }

        private void Update()
        {
            distance = Distance;
            signedAngle = SignedAngle;
            angle = Angle;
            relativeTargetPosition = RelativeTargetPosition;

            _prevPos = _pos;
            _pos = _transform.position;
            
            var localVelocity = _transform.InverseTransformDirection((_pos - _prevPos) / Time.deltaTime);
            _localVelocity = new Vector2(localVelocity.x, localVelocity.z);

            var currentYRotation = _transform.eulerAngles.y;
            var deltaY = Mathf.DeltaAngle(_previousYRotation, currentYRotation);
            _yawRate = (deltaY * Mathf.Deg2Rad) / Time.deltaTime;
            _previousYRotation = currentYRotation;
        }

        private void FixedUpdate()
        {
            DistanceSensor1 = GetDistanceSensorReading(distanceSensors[0]);
            DistanceSensor2 = GetDistanceSensorReading(distanceSensors[1]);
            DistanceSensor3 = GetDistanceSensorReading(distanceSensors[2]);
            DistanceSensor4 = GetDistanceSensorReading(distanceSensors[3]);
            DistanceSensor5 = GetDistanceSensorReading(distanceSensors[4]);
            DistanceSensor6 = GetDistanceSensorReading(distanceSensors[5]);
        }

        private float GetDistanceSensorReading(float centerAngle)
        {
            float halfFov = sensorAngle * 0.5f;
            Vector3 centerDir = Quaternion.AngleAxis(centerAngle, _transform.up) * _transform.forward;

            float minDist = 1f;
            bool hitAny = false;

            for (float offset = -halfFov; offset <= halfFov; offset += sensorResolution)
            {
                Vector3 dir = Quaternion.AngleAxis(offset, _transform.up) * centerDir;

                if (Physics.Raycast(_transform.position, dir, out RaycastHit hitInfo, 1f, obstacleLayerMask))
                {
                    hitAny = true;
                    if(debugMode)
                        Debug.DrawRay(_transform.position, dir * hitInfo.distance, Color.red);
                    if (hitInfo.distance < minDist) minDist = hitInfo.distance;
                }
                else
                    if(debugMode)
                        Debug.DrawRay(_transform.position, dir * 1, Color.green);
            }

            return hitAny ? minDist : 1f;
        }
        
        private float GetDistanceSensorReading(DistanceSensor sensor)
        {
            var halfFov = sensorAngle * 0.5f;
            var up = _transform.up;
            var centerDir = Quaternion.AngleAxis(sensor.angle, up) * _transform.forward;

            var minDist = 1f;
            var hitAny = false;

            var sensorWorldPos = _transform.TransformPoint(sensor.position);
            for (var offset = -halfFov; offset <= halfFov; offset += sensorResolution)
            {
                Vector3 dir = Quaternion.AngleAxis(offset, up) * centerDir;

                if (Physics.Raycast(sensorWorldPos, dir, out var hitInfo, 1f, obstacleLayerMask))
                {
                    hitAny = true;
                    //if(debugMode)
                        //Debug.DrawRay(sensorWorldPos, dir * hitInfo.distance, Color.red);
                    if (hitInfo.distance < minDist) minDist = hitInfo.distance;
                }
                //else
                //if(debugMode)
                    //Debug.DrawRay(sensorWorldPos, dir * 1, Color.green);
            }
            var noise = Random.Range(-0.01f, 0.01f);

            return hitAny ? Mathf.Clamp(minDist + noise, 0f, 1f) : 1f;
        }

        private void DrawSensorGizmosRays(DistanceSensor sensor)
        {
            var halfFov = sensorAngle * 0.5f;
            var centerDir = Quaternion.AngleAxis(sensor.angle, transform.up) * transform.forward;
            var sensorWorldPos = transform.TransformPoint(sensor.position);
            for (var offset = -halfFov; offset <= halfFov; offset += sensorResolution)
            {
                var dir = Quaternion.AngleAxis(offset, transform.up) * centerDir;
                Gizmos.color = Color.green;
                Gizmos.DrawRay(sensorWorldPos, dir);
            }
        }
        // private void OnDrawGizmosSelected()
        // {
        //     if(!debugMode) return;
        //     foreach (var distanceSensor in distanceSensors)
        //     {
        //         //DrawSensorGizmosRays(distanceSensor);
        //     }
        // }
    }
}