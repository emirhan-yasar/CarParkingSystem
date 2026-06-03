using System.Collections;
using System.Linq;
using KinematicModel.CarControl;
using UnityEngine;
using UnityEngine.Serialization;

namespace KinematicModel.DataCollection
{
    public class ImitationMover : MonoBehaviour
    {
        [Header("Imitation Learning")] 
        [SerializeField] private InitialCondition[] initialConditions;
        [SerializeField] private int imitationIndex;
        [SerializeField] private GameObject[] obstacles;
        [SerializeField] private BoxCollider targetCollider;
        [SerializeField] private int decisionInterval = 5;
        
        private Coroutine _imitationCoroutine;
        private Vector2 _imitationMoveInput;
        private KinematicCarController _carController;
        private Transform _targetTransform;
        private Vector3 _initialTargetPosition;
        private Quaternion _initialTargetRotation;
        private Vector3[] _initialObstaclePositions;
        private int _decisionCounter;
        private void Start()
        {
            _targetTransform = targetCollider.transform;
            _carController = GetComponent<KinematicCarController>();
            _initialTargetPosition = _targetTransform.localPosition;
            _initialTargetRotation = _targetTransform.localRotation;
            _initialObstaclePositions = obstacles.Select(o => o.transform.localPosition).ToArray();
            ConfigureImitationLearningScenario();
        }

        private void ConfigureImitationLearningScenario()
        {
            imitationIndex = imitationIndex % initialConditions.Length;
            var imitationScenario = initialConditions[imitationIndex];

            Begin(imitationScenario.position.x, imitationScenario.position.x, imitationScenario.position.z,
                imitationScenario.position.z, imitationScenario.rotationY, imitationScenario.rotationY);
            
            foreach (var obstacle in obstacles)
            {
                obstacle.SetActive(imitationScenario.obstaclesActive);
            }
            
            
            if(_imitationCoroutine != null)
                StopCoroutine(_imitationCoroutine);
            _imitationCoroutine = StartCoroutine(ImitationCoroutine());
        }

        private IEnumerator ImitationCoroutine()
        {
            var imitationScenario = initialConditions[imitationIndex];
            foreach (var movement in imitationScenario.movements)
            {
                _imitationMoveInput = new Vector2(movement.steer, movement.motor);
                yield return new WaitForSeconds(movement.time);
            }
            _imitationMoveInput = Vector2.zero;
            
            _imitationCoroutine = null;
        }
        private void Begin(float minX, float maxX, float minY, float maxY, float minRot, float maxRot)
        {
            ResetPositions();
            var spawnPosX = Random.Range(minX, maxX);
            var spawnPosZ = Random.Range(minY, maxY);
            transform.localPosition = new Vector3(spawnPosX, 0.0344f, spawnPosZ);

            var randomYAngle = Random.Range(minRot, maxRot);
            transform.localRotation = Quaternion.Euler(0f, randomYAngle, 0f);
            _carController.StartCar();
            _decisionCounter = decisionInterval;
            _imitationMoveInput = Vector2.zero;
            _carController.ResetCar();
        }
        
        private void ResetPositions()
        {
            _targetTransform.localPosition = _initialTargetPosition;
            _targetTransform.localRotation = _initialTargetRotation;

            for (int i = 0; i < obstacles.Length; i++)
            {
                obstacles[i].transform.localPosition = _initialObstaclePositions[i];
                obstacles[i].SetActive(false);
            }
        }

        private void FixedUpdate()
        {
            _decisionCounter++;
            if(_decisionCounter < decisionInterval)
                return;
            _decisionCounter = 0;
            var moveAction = _imitationMoveInput.y;
            var steerAction = _imitationMoveInput.x;
            
            var verticalInput = Mathf.Clamp(moveAction, -1f, 1f);
            var horizontalInput = Mathf.Clamp(steerAction, -1f, 1f);

            _carController.SetInput(verticalInput, horizontalInput, false);
        }
    }
}