using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CameraLearning_TEST.Scripts.CameraLearning
{
    [RequireComponent(typeof(Rigidbody))]
    public class CameraAgentController : Agent
    {
        [Header("Movement")]
        public float moveSpeed = 5f;
        public float turnSpeed = 200f;

        [Header("References")]
        public TrainingArea area;
        public Transform targetTransform;
        public Transform headTransform;
        public LayerMask targetLayerMask;

        private Rigidbody _rb;
        private float _previousDistanceToTarget;
        
        public override void Initialize()
        {
            _rb = GetComponent<Rigidbody>();

            if (area == null)
            {
                area = GetComponentInParent<TrainingArea>();
            }

            if (headTransform == null)
            {
                headTransform = transform; // fallback
            }
        }

        public override void OnEpisodeBegin()
        {
            if (area != null)
            {
                area.ResetArea();
            }

            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;

            _previousDistanceToTarget = Vector3.Distance(transform.localPosition, targetTransform.localPosition);
        }

        public override void CollectObservations(VectorSensor sensor)
        {
        }

        public override void OnActionReceived(ActionBuffers actions)
        {
            var moveInput = Mathf.Clamp(actions.ContinuousActions[0], -1f, 1f);
            var turnInput = Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f);

            var move = transform.forward * moveInput * moveSpeed;
            _rb.AddForce(move, ForceMode.VelocityChange);

            var turn = turnInput * turnSpeed * Time.fixedDeltaTime;
            var turnRotation = Quaternion.Euler(0f, turn, 0f);
            _rb.MoveRotation(_rb.rotation * turnRotation);


            var distanceToTarget = Vector3.Distance(transform.localPosition, targetTransform.localPosition);
            var distanceDiff = _previousDistanceToTarget - distanceToTarget;
            _previousDistanceToTarget = distanceToTarget;

            AddReward(distanceDiff * 0.1f);

            if (IsTargetVisible())
            {
                AddReward(1.2f / MaxStep);
            }

            AddReward(-1f / MaxStep);

            if (area != null && area.IsOutsideArea(transform.localPosition))
            {
                AddReward(-1.0f);
                EndEpisode();
            }
        }

        private bool IsTargetVisible()
        {
            var headPos = headTransform.position;
            var targetPos = targetTransform.position;

            var toTarget = (targetPos - headPos).normalized;

            var angle = Vector3.Angle(headTransform.forward, toTarget);
            if (angle > 30f) // FOV/2
                return false;

            var distance = Vector3.Distance(headPos, targetPos);
            if (Physics.Raycast(headPos, toTarget, out RaycastHit hit, distance + 0.5f, targetLayerMask))
            {
                if (hit.transform == targetTransform)
                {
                    return true;
                }
            }

            return false;
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuous = actionsOut.ContinuousActions;
            continuous[0] = Keyboard.current.wKey.isPressed ? 1f : Keyboard.current.sKey.isPressed ? -1f : 0f;   // W/S
            continuous[1] = Keyboard.current.aKey.isPressed ? 1f : Keyboard.current.dKey.isPressed ? -1f : 0f; // A/D
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.transform == targetTransform)
            {
                AddReward(+2.0f);
                EndEpisode();
            }
            // else if (other.CompareTag("Boundary"))
            // {
            //     AddReward(-1.0f);
            //     EndEpisode();
            // }
        }
    }
}