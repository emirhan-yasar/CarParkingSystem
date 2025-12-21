using TMPro;
using UnityEngine;

namespace TrajectoryPlanning_TestDemo.VisualDebugger
{
    public class DistanceDebugger : MonoBehaviour
    {
        [SerializeField] private bool runInEditor = false;
        [SerializeField] private Transform pointA;
        [SerializeField] private Transform pointB;
        [SerializeField] private TMP_Text distanceText;
        
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private float textDistance = 0.1f;
        
        private void Awake()
        {
        }
        
        private void Update()
        {
            CalculateDistance();
        }

        private void CalculateDistance()
        {
            if (!pointA|| !pointB|| !distanceText)
                return;
            
            var pointAposition = pointA.position;
            var pointBposition = pointB.position;
            
            lineRenderer.SetPosition(0, pointAposition);
            lineRenderer.SetPosition(1, pointBposition);
            
            var distance = Vector3.Distance(pointAposition, pointBposition);
            distanceText.text = $"{distance:F3} m";
            // Align rotation to face normal direction
            var vectorAB = (pointBposition - pointAposition).normalized;
            var perpVector = Vector3.Cross(vectorAB, Vector3.up).normalized;
            distanceText.transform.rotation = Quaternion.LookRotation(Vector3.down, perpVector);
            distanceText.transform.position = (pointAposition + pointBposition) / 2 - distanceText.transform.up * textDistance;
            pointA.forward = perpVector;
            pointB.forward = perpVector;
        }

        private void OnDrawGizmos()
        {
            if (!runInEditor)
                return;
            CalculateDistance();
        }
    }
}