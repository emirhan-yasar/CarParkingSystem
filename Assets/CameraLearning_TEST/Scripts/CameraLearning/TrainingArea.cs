using UnityEngine;

namespace CameraLearning_TEST.Scripts.CameraLearning
{
    public class TrainingArea : MonoBehaviour
    {
        [Header("Area Settings")]
        public float areaRadius = 8f;
        
        [Header("References")]
        public Transform agentTransform;
        public Transform targetTransform;
        
        public void ResetArea()
        {
            agentTransform.localPosition = GetRandomPointOnGround();
            agentTransform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            var rb = agentTransform.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            Vector3 targetPos;
            do
            {
                targetPos = GetRandomPointOnGround();
            }
            while (Vector3.Distance(targetPos, agentTransform.localPosition) < 2f);

            targetTransform.localPosition = targetPos;
        }
        
        Vector3 GetRandomPointOnGround()
        {
            Vector2 randomCircle = Random.insideUnitCircle * areaRadius;
            float y = 1f;

            return new Vector3(
                randomCircle.x,
                y,
                randomCircle.y
            );
        }

        public bool IsOutsideArea(Vector3 position)
        {
            Vector2 flat = new Vector2(
                position.x,
                position.z
            );
            return flat.magnitude > areaRadius;
        }
    }
}