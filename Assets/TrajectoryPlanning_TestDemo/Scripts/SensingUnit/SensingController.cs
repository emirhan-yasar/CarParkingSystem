using UnityEngine;

namespace TrajectoryPlanning_TestDemo.SensingUnit
{
    public class SensingController : MonoBehaviour
    {
        [SerializeField] private Transform parkingSpotTransform;
        [SerializeField] private Rigidbody carRigidbody;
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
        public float HeadingDot => Vector3.Dot(transform.forward, (parkingSpotTransform.position - transform.position).normalized);
        public float HeadingCrossY => Vector3.Cross(transform.forward, (parkingSpotTransform.position - transform.position).normalized).y;

        public Vector2 LocalVelocity
        {
            get
            {
                var localVelocity = transform.InverseTransformDirection(carRigidbody.linearVelocity);
                return new Vector2(localVelocity.x, localVelocity.z);
            }
        }
        
        public float YawRate => carRigidbody.angularVelocity.y;
        
        public float DistanceSensor1 => GetDistanceSensorReading(0f);
        public float DistanceSensor2 => GetDistanceSensorReading(45f);
        public float DistanceSensor3 => GetDistanceSensorReading(-45f);
        public float DistanceSensor4 => GetDistanceSensorReading(90f);
        public float DistanceSensor5 => GetDistanceSensorReading(-90f);
        public float DistanceSensor6 => GetDistanceSensorReading(135f);
        public float DistanceSensor7 => GetDistanceSensorReading(-135f);
        public float DistanceSensor8 => GetDistanceSensorReading(180f);
        
        [SerializeField] private float distance;
        [SerializeField] private float signedAngle;
        [SerializeField] private float angle;
        [SerializeField] private Vector2 relativeTargetPosition;
        
        private void Update()
        {
            distance = Distance;
            signedAngle = SignedAngle;
            angle = Angle;
            relativeTargetPosition = RelativeTargetPosition;
        }
        
        private float GetDistanceSensorReading(float centerAngle)
        {
            float halfFov = sensorAngle * 0.5f;
            Vector3 centerDir = Quaternion.AngleAxis(centerAngle, transform.up) * transform.forward;

            float minDist = 1f;
            bool hitAny = false;

            for (float offset = -halfFov; offset <= halfFov; offset += sensorResolution)
            {
                Vector3 dir = Quaternion.AngleAxis(offset, transform.up) * centerDir;

                if (Physics.Raycast(transform.position, dir, out RaycastHit hitInfo, 1f, obstacleLayerMask))
                {
                    hitAny = true;
                    if(debugMode)
                        Debug.DrawRay(transform.position, dir * hitInfo.distance, Color.red);
                    if (hitInfo.distance < minDist) minDist = hitInfo.distance;
                }
                else
                    if(debugMode)
                        Debug.DrawRay(transform.position, dir * 1, Color.green);
            }

            return hitAny ? minDist : 1f;
        }

        // private float GetDistanceSensorReading(float centerAngle)
        // {
        //     float halfFov = sensorAngle * 0.5f;
        //
        //     // Center direction is rotated by centerAngle first
        //     Vector3 centerDir = Quaternion.AngleAxis(centerAngle, transform.up) * transform.forward;
        //
        //     for (float offset = -halfFov; offset <= halfFov; offset += sensorResolution)
        //     {
        //         // Sweep around the center direction
        //         Vector3 dir = Quaternion.AngleAxis(offset, transform.up) * centerDir;
        //
        //         if (Physics.Raycast(transform.position, dir, out RaycastHit hitInfo, 1, obstacleLayerMask))
        //         {
        //             Debug.DrawRay(transform.position, dir * hitInfo.distance, Color.red);
        //             return hitInfo.distance; // first hit
        //         }
        //
        //         Debug.DrawRay(transform.position, dir * 1, Color.green);
        //     }
        //
        //     return 1f;
        // }
    }
}