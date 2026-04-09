using UnityEngine;

namespace TrajectoryPlanning_TestDemo.VisualDebugger
{
    public enum AxisType
    {
        X,
        Y,
        Z
    }
    public class ObjectAxisFollower : MonoBehaviour
    {
        [SerializeField] private Transform targetObject;
        [SerializeField] private AxisType axisToFollow = AxisType.X;
        
        private void Update()
        {
            if (!targetObject) return;

            Vector3 newPosition = transform.position;

            switch (axisToFollow)
            {
                case AxisType.X:
                    newPosition.x = targetObject.position.x;
                    break;
                case AxisType.Y:
                    newPosition.y = targetObject.position.y;
                    break;
                case AxisType.Z:
                    newPosition.z = targetObject.position.z;
                    break;
            }

            transform.position = newPosition;
        }
    }
}