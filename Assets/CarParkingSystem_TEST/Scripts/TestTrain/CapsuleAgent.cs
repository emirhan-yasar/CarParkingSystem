using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CarParkingSystem_TEST.TestTrain
{
    public class CapsuleAgent : Agent
    {
        [SerializeField] private Transform targetTransform;
        [SerializeField] private float moveSpeed = 5f;
        
        private Vector3 _moveInput;
        
        public override void OnEpisodeBegin()
        {
            transform.localPosition = new Vector3(Random.Range(-4f, 4f), 1f, Random.Range(-4f, 4f));
            targetTransform.localPosition = new Vector3(Random.Range(-4f, 4f), 0.5f, Random.Range(-4f, 4f));
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            sensor.AddObservation(transform.localPosition.x);
            sensor.AddObservation(transform.localPosition.z);
            sensor.AddObservation(targetTransform.localPosition.x);
            sensor.AddObservation(targetTransform.localPosition.z);
        }
        
        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            _moveInput.x = actionBuffers.ContinuousActions[0];
            _moveInput.z = actionBuffers.ContinuousActions[1];

            
            // var distanceToTarget = Vector2.Distance(new Vector2(transform.localPosition.x, transform.localPosition.z),
            //     new Vector2(targetTransform.localPosition.x, targetTransform.localPosition.z));
            //
            // if(distanceToTarget < 1.0f)
            // {
            //     SetReward(1f);
            //     EndEpisode();
            // }
            // else if(transform.localPosition.x > 5f || transform.localPosition.x < -5f || transform.localPosition.z > 5f || transform.localPosition.z < -5f)
            // {
            //     SetReward(-1f);
            //     EndEpisode();
            // }
        }
        
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuousActionsOut = actionsOut.ContinuousActions;
            continuousActionsOut[0] = Keyboard.current.aKey.isPressed ? -1f : Keyboard.current.dKey.isPressed ? 1f : 0f;
            continuousActionsOut[1] = Keyboard.current.wKey.isPressed ? 1f : Keyboard.current.sKey.isPressed ? -1f : 0f;
        }

        private void Update()
        {
            transform.position += Time.deltaTime * moveSpeed * _moveInput.normalized;
        }
        
    }
}