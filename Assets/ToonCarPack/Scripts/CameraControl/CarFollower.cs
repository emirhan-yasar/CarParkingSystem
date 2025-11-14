using UnityEngine;

namespace ToonCarPack.CameraControl
{
    public class CarFollower : MonoBehaviour
    {
        [SerializeField] private Transform carTransform;
        [SerializeField] private float followDamp = 50f;
        [SerializeField] private float lookAtDamp = 50f;
        
        [Header("Offset")]
        [SerializeField] private Vector3 lookAtOffset;
        
        private Camera _mainCamera;
        private Vector3 _followPoint;
        private Transform _cameraTransform;
        private Vector3 _previousLookAtPosition;

        private void Awake()
        {
            _mainCamera = Camera.main ? Camera.main : Camera.current;
            _cameraTransform = _mainCamera.transform;
            _followPoint = carTransform.InverseTransformPoint(_cameraTransform.position);
        }

        private void FixedUpdate()
        {
            var carPosition = carTransform.position;
            var targetPosition = carTransform.TransformPoint(_followPoint);
            _cameraTransform.position = Vector3.Lerp(_cameraTransform.position, targetPosition, followDamp * Time.deltaTime);
            
            var lookAtTargetPosition = carTransform.TransformPoint(lookAtOffset);
            var lookAtPosition = Vector3.Lerp(_previousLookAtPosition, lookAtTargetPosition, lookAtDamp * Time.deltaTime);
            _previousLookAtPosition = lookAtPosition;
            _cameraTransform.LookAt(lookAtPosition);
        }

        private void OnDrawGizmosSelected()
        {
            if (!carTransform) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(carTransform.TransformPoint(lookAtOffset), 0.1f);
        }
    }
}