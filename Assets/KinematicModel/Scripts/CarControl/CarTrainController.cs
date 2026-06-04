using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RootedSurvival.EditorTools;
using TrajectoryPlanning_TestDemo.SensingUnit;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace KinematicModel.CarControl
{
    [System.Serializable]
    public struct Movement
    {
        public float motor;
        public float steer;
        public float time;
    }
    [System.Serializable]
    public struct InitialCondition
    {
        [ScenePositionHandle(Space.World,size = 2)] public Vector3 position;
        public float rotationY;
        public bool obstaclesActive;
        public Movement[] movements;
    }
    [RequireComponent(typeof(KinematicCarController))]
    public class CarTrainController : Agent
    {
        [SerializeField] private bool displayCircles = false;

        [Header("Imitation Learning")] 
        [SerializeField] private InitialCondition[] initialConditions;
        [SerializeField] private bool isImitationLearning = false;
        [SerializeField] private bool preDefinedMovements = false;
        
        [Header("Target Settings")] [SerializeField]
        private BoxCollider targetCollider;

        [SerializeField] private SensingController sensingController;
        [SerializeField] private BoxCollider selfCollider;
        [SerializeField] private GameObject[] obstacles;
        [SerializeField] private float defaultParkingLesson = 0f;

        private PlayerControls _playerControls;
        private Vector2 _moveInput;
        private Vector2 _imitationMoveInput;

        private Rigidbody _rigidbody;
        private KinematicCarController _carController;

        private Transform _targetTransform;
        private int _previousInsideCorners;
        private float _prevDistanceToTarget;
        private float _prevAlignment;
        private float _prevDotToTarget;

        //private float _verticalInput;
        //private float _horizontalInput;
        [Header("Rewards")]
        public float episodeReward;
        public List<float> episodeRewards;
        public float reward;
        public float endEpisodeReward;
        public float distanceReward;
        public float cornerReward;
        public float alignmentReward;
        public float lowSpeedReward;
        public float stepReward;
        public float circlePenalty;
        public float proximityPenalty;
        public float inactivityPenalty;
        public float averageSpeedPenalty;
        public float steeringPenalty;
        public float motorActionPenalty;
        public float rewardSum;

        public int step;
        
        private float _lessonIndex;
        private float _initialDistanceToTarget;
        private Vector3 _initialTargetPosition;
        private Quaternion _initialTargetRotation;
        private Vector3[] _initialObstaclePositions;

        private int _imitationIndex = 0;
        private int _averageSpeedStepCounter = 0;
        private Vector3 _previousPosition;
        private float _previousSteerAction = 0f;
        private float _previousMotorAction = 0f;
        
        private Coroutine _imitationCoroutine;
        

        private float DistanceToTarget
        {
            get
            {
                var distanceVector = sensingController.transform.position - _targetTransform.position;
                distanceVector.y = 0;
                return distanceVector.magnitude;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _rigidbody = GetComponent<Rigidbody>();
            _carController = GetComponent<KinematicCarController>();
            _playerControls = new PlayerControls();
            _targetTransform = targetCollider.transform;
            
            _initialTargetPosition = _targetTransform.localPosition;
            _initialTargetRotation = _targetTransform.localRotation;
            _initialObstaclePositions = obstacles.Select(o => o.transform.localPosition).ToArray();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _playerControls.Player.Enable();
            _playerControls.Player.Move.performed += ctx => _moveInput = ctx.ReadValue<Vector2>();
            _playerControls.Player.Move.canceled += ctx => _moveInput = Vector2.zero;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _playerControls.Player.Disable();
        }

        public override void OnEpisodeBegin()
        {
            CurriculumBegin();
        }
        

        private void CurriculumBegin()
        {
            _caseTooClose = false;
            
            _carController.ResetCar();

            _lessonIndex =
                Academy.Instance.EnvironmentParameters.GetWithDefault("parking_lesson", defaultParkingLesson);
            var lessonIndex = (int)_lessonIndex;

            if(isImitationLearning)
                ConfigureImitationLearningScenario();
            else
                ConfigureScenario(lessonIndex);

            // Değişkenleri sıfırla
            _prevAlignment = Mathf.Abs(Vector3.Dot(transform.forward, _targetTransform.forward));
            _previousInsideCorners = GetCornersInside();
            _prevDistanceToTarget = DistanceToTarget;
            _initialDistanceToTarget = _prevDistanceToTarget;

            episodeReward = reward;
            episodeRewards.Clear();
            episodeRewards.Add(endEpisodeReward);
            episodeRewards.Add(distanceReward);
            episodeRewards.Add(cornerReward);
            episodeRewards.Add(alignmentReward);
            episodeRewards.Add(lowSpeedReward);
            episodeRewards.Add(stepReward);
            episodeRewards.Add(circlePenalty);
            episodeRewards.Add(proximityPenalty);
            episodeRewards.Add(inactivityPenalty);
            episodeRewards.Add(averageSpeedPenalty);
            episodeRewards.Add(steeringPenalty);
            episodeRewards.Add(motorActionPenalty);
            episodeRewards.Add(rewardSum);
            reward = 0f;
            endEpisodeReward = 0;
            distanceReward = 0f;
            cornerReward = 0f;
            alignmentReward = 0f;
            lowSpeedReward = 0f;
            stepReward = 0f;
            circlePenalty = 0f;
            proximityPenalty = 0f;
            inactivityPenalty = 0f;
            averageSpeedPenalty = 0f;
            steeringPenalty = 0f;
            motorActionPenalty = 0f;
            rewardSum = 0f;
            
            step = 0;
            _averageSpeedStepCounter = 0;
            _previousPosition = sensingController.transform.position;
            _previousSteerAction = _carController.steerInput;
            _previousMotorAction = _carController.motorInput;
        }

        
        
        private void ConfigureImitationLearningScenario()
        {
            _imitationIndex = _imitationIndex % initialConditions.Length;
            var imitationScenario = initialConditions[_imitationIndex];

            Begin(imitationScenario.position.x, imitationScenario.position.x, imitationScenario.position.z,
                imitationScenario.position.z, imitationScenario.rotationY, imitationScenario.rotationY);
            
            foreach (var obstacle in obstacles)
            {
                obstacle.SetActive(imitationScenario.obstaclesActive);
            }

            if (preDefinedMovements)
            {
                if(_imitationCoroutine != null)
                    StopCoroutine(_imitationCoroutine);
                _imitationCoroutine = StartCoroutine(ImitationCoroutine());
            }
            
            _imitationIndex++;
        }

        private IEnumerator ImitationCoroutine()
        {
            var imitationScenario = initialConditions[_imitationIndex];
            foreach (var movement in imitationScenario.movements)
            {
                _imitationMoveInput = new Vector2(movement.steer, movement.motor);
                yield return new WaitForSeconds(movement.time);
            }
            _imitationMoveInput = Vector2.zero;
            
            _imitationCoroutine = null;
        } 

        private void ConfigureScenario(int lessonIndex)
        {
            if (lessonIndex >= 0 && Random.value < 0.25f)
            {
                var randomPreviousLevel =
                    Random.Range(0, lessonIndex); // 0 ile mevcut level arasındaki eski derslerden biri
                ConfigureScenario(randomPreviousLevel); // Recursive olarak eski dersi çağır
                return; // Fonksiyondan çık, işlemi bitir.
                
                // var randomLevel = Random.Range(0, 27); // 0 ile 26 arasındaki herhangi bir dersi seç (27 dahil değil)
                // ConfigureScenario(randomLevel);
                // return;
            }

            foreach (var obstacle in obstacles)
            {
                obstacle.SetActive(false);
            }

            switch (lessonIndex)
            {
                case -1:
                    ConfigureImitationLearningScenario();
                    break;
                case 0:
                    Begin(0, 0, -0.4f, 0.4f, 0, 0);
                    break;
                case 1:
                    Begin(0, 0, -0.4f, 0.4f, 180, 180);
                    break;
                case 2:
                    Begin(0, 0, -0.5f, 0.4f, -30, 30);
                    break;
                case 3:
                    Begin(0, 0, -0.6f, 0f, 150, 210);
                    break;
                case 4:
                    var leftOrRight = Random.value < 0.5f ? -1 : 1;
                    var angle = -leftOrRight * Random.Range(30, 60);
                    var x30 = leftOrRight * 0.2f;
                    var x60 = leftOrRight * 0.7f;
                    var t = Mathf.InverseLerp(30, 60, Mathf.Abs(angle));
                    var baseX = Mathf.Lerp(x30,x60,t);
                    var y30 = -0.2f;
                    var y60 = 0;
                    var baseY = Mathf.Lerp(y30, y60, t);
                    Begin(baseX - 0.1f, baseX + 0.1f, baseY - 0.2f, baseY + 0.2f, angle-2, angle+2);
                    break;
                case 5:
                    var leftOrRight2 = Random.value < 0.5f ? -1 : 1;
                    var angle2 = leftOrRight2 * Random.Range(120, 150);
                    var x302 = leftOrRight2 * 0.2f;
                    var x602 = leftOrRight2 * 0.7f;
                    var t2 = Mathf.InverseLerp(120, 150, Mathf.Abs(angle2));
                    var baseX2 = Mathf.Lerp(x302,x602,t2);
                    var y302 = -0.2f;
                    var y602 = 0;
                    var baseY2 = Mathf.Lerp(y302, y602, t2);
                    Begin(baseX2 - 0.1f, baseX2 + 0.1f, baseY2 - 0.2f, baseY2 + 0.2f, angle2-2, angle2+2);
                    break;
                case 6:
                    Begin(-0.2f, 0.2f, -0.6f, 0f, 0, 0);
                    break;
                case 7:
                    Begin(-0.2f, 0.2f, -0.6f, 0f, 180, 180);
                    break;
                case 8:
                    Begin(-0.2f, 0.2f, -0.6f, 0f, -30, 30);
                    break;
                case 9:
                    Begin(-0.2f, 0.2f, -0.6f, 0f, 150, 210);
                    break;
                case 10:
                    Begin(-0.2f, 0.2f, -0.6f, 0f, -60, 60);
                    break;
                case 11:
                    Begin(-0.2f, 0.2f, -0.6f, 0f, 120, 240);
                    break;
                case 12:
                    Begin(-0.4f, 0.4f, -0.6f, 0f, 0, 0);
                    break;
                case 13:
                    Begin(-0.4f, 0.4f, -0.6f, 0f, 180, 180);
                    break;
                case 14:
                    Begin(-0.4f, 0.4f, -0.6f, 0f, -30, 30);
                    break;
                case 15:
                    Begin(-0.4f, 0.4f, -0.6f, 0f, 150, 210);
                    break;
                case 16:
                    Begin(-0.4f, 0.4f, -0.6f, 0.2f, -60, 60);
                    break;
                case 17:
                    Begin(-0.4f, 0.4f, -0.6f, 0.2f, 120, 240);
                    break;
                case 18:
                    Begin(-0.15f, 0.15f, 0.5f, 0.65f, 0, 360);
                    break;
                case 19:
                    Begin(-0.7f, 0.7f, -0.5f, 0.4f, 0, 360);
                    break;
                case 20:
                    Begin(-0.7f, 0.7f, -0.7f, 0.2f, 0, 360);
                    obstacles[0].SetActive(true);
                    break;
                case 21:
                    Begin(-0.7f, 0.7f, -0.7f, 0.2f, 0, 360);
                    obstacles[0].SetActive(true);
                    obstacles[1].SetActive(true);
                    break;
                case 22:
                    Begin(-0.7f, 0.7f, -0.7f, 0.2f, 0, 360);
                    obstacles[0].SetActive(true);
                    obstacles[1].SetActive(true);
                    obstacles[2].SetActive(true);
                    break;
                case 23:
                    Begin(-0.7f, 0.7f, -0.7f, 0.2f, 0, 360);
                    obstacles[0].SetActive(true);
                    obstacles[1].SetActive(true);
                    obstacles[2].SetActive(true);
                    obstacles[3].SetActive(true);
                    break;
                case 24:
                    Begin(-0.7f, 0.7f, -0.6f, 0.6f, 0, 360);
                    BeginTransformPosRot(_targetTransform, -0.7f, 0.7f, -0.6f, 0.6f, 0, 360, 0.002f);
                    break;
                case 25:
                    Begin(-0.7f, 0.7f, -0.6f, 0.6f, 0, 360);
                    BeginTransformPosRot(_targetTransform, -0.7f, 0.7f, -0.6f, 0.6f, 0, 360, 0.002f);
                    obstacles[0].SetActive(true);
                    BeginObstacleRandom(obstacles[0].transform, -0.7f, 0.7f, -0.6f, 0.6f);
                    break;
                case 26:
                    Begin(-0.7f, 0.7f, -0.6f, 0.6f, 0, 360);
                    BeginTransformPosRot(_targetTransform, -0.7f, 0.7f, -0.6f, 0.6f, 0, 360, 0.002f);
                    for (var i = 0; i < 2; i++)
                    {
                        obstacles[i].SetActive(true);
                        BeginObstacleRandom(obstacles[i].transform, -0.7f, 0.7f, -0.6f, 0.6f);
                    }
                    break;
                case 27:
                    Begin(-0.7f, 0.7f, -0.6f, 0.6f, 0, 360);
                    BeginTransformPosRot(_targetTransform, -0.7f, 0.7f, -0.6f, 0.6f, 0, 360, 0.002f);
                    for (var i = 0; i < 3; i++)
                    {
                        obstacles[i].SetActive(true);
                        BeginObstacleRandom(obstacles[i].transform, -0.7f, 0.7f, -0.6f, 0.6f);
                    }
                    break;
                default:
                    // Totally Random
                    Begin(-0.7f, 0.7f, -0.6f, 0.6f, 0, 360);
                    BeginTransformPosRot(_targetTransform, -0.7f, 0.7f, -0.6f, 0.6f, 0, 360, 0.002f);
                    foreach (var obstacle in obstacles)
                    {
                        obstacle.SetActive(true);
                        BeginObstacleRandom(obstacle.transform, -0.7f, 0.7f, -0.6f, 0.6f);
                    }
                    break;
            }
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
        
        private void BeginTransformPosRot(Transform objTransform, float minX, float maxX, float minY, float maxY, float minRot, float maxRot, float yPos)
        {
            var spawnPosX = Random.Range(minX, maxX);
            var spawnPosZ = Random.Range(minY, maxY);
            objTransform.localPosition = new Vector3(spawnPosX, yPos, spawnPosZ);

            var randomYAngle = Random.Range(minRot, maxRot);
            objTransform.localRotation = Quaternion.Euler(0f, randomYAngle, 0f);
        }

        private void BeginObstacleRandom(Transform obsTransform, float minX, float maxX, float minY, float maxY)
        {
            var maxIterations = 100;
            var iteration = 0;
            while (++iteration < maxIterations)
            {
                var spawnPosX = Random.Range(minX, maxX);
                var spawnPosZ = Random.Range(minY, maxY);
                // check if spawn pos overlaps with target collider
                var checkPos = new Vector3(spawnPosX, obsTransform.position.y, spawnPosZ);
                var closestPoint = selfCollider.ClosestPoint(checkPos);
                var distanceToClosestPoint = Vector3.Distance(closestPoint, checkPos);
                
                var closestPointToTarget = targetCollider.ClosestPoint(checkPos);
                var distanceToTargetClosestPoint = Vector3.Distance(closestPointToTarget, checkPos);
                
                if (distanceToClosestPoint > 0.5f && distanceToTargetClosestPoint > 0.5f)
                {
                    obsTransform.localPosition = new Vector3(spawnPosX, obsTransform.localPosition.y, spawnPosZ);
                    break;
                }
            }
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
        }

        // private long totalSteps;
        // private float initialTime;
        //
        // private void Start()
        // {
        //     initialTime = Time.unscaledTime;
        // }

        public override void CollectObservations(VectorSensor sensor)
        {
            step++;
            // totalSteps++;
            // var elapsedTime = Time.unscaledTime - initialTime;
            // if (elapsedTime > 1f)
            // {
            //     Debug.Log($"Steps per second: {totalSteps / elapsedTime}");
            //     totalSteps = 0;
            //     initialTime = Time.unscaledTime;
            // }
            
            var relativePosition = sensingController.RelativeTargetPosition;
            sensor.AddObservation(relativePosition.x); // -0.9 to 0.9
            sensor.AddObservation(relativePosition.y); // -1.3 to 0

            var distance = sensingController.Distance;
            sensor.AddObservation(distance); // 0 to 1.6

            var relativeTargetForward = sensingController.RelativeTargetForward;
            sensor.AddObservation(relativeTargetForward.x); // -1 to 1
            sensor.AddObservation(relativeTargetForward.y); // -1 to 1

            var headingDot = sensingController.HeadingDot;
            var headingCrossY = sensingController.HeadingCrossY;
            sensor.AddObservation(headingDot); // -1 to 1
            sensor.AddObservation(headingCrossY); // -1 to 1

            var localVelocity = sensingController.LocalVelocity;
            sensor.AddObservation(localVelocity.x); // -0.4 to 0.4
            sensor.AddObservation(localVelocity.y); // -0.07 to 0.07

            var yawRate = sensingController.YawRate;
            sensor.AddObservation(yawRate); // -0.5 to 0.5
            
            //Debug.Log($"Pos: {relativePosition}, Dist: {distance}, RelForward: {relativeTargetForward}, HeadingDot: {headingDot}, HeadingCrossY: {headingCrossY}, LocalVel: {localVelocity}, YawRate: {yawRate}");;

            // 6 Sensors

            var distanceSensors = new float[]
            {
                sensingController.DistanceSensor1,
                sensingController.DistanceSensor2,
                sensingController.DistanceSensor3,
                sensingController.DistanceSensor4,
                sensingController.DistanceSensor5,
                sensingController.DistanceSensor6,
            };
            foreach (var distanceSensor in distanceSensors)
            {
                sensor.AddObservation(distanceSensor); // 0 to 1
                // 6 Sensors
            }
            
            //Debug.Log($"Distance Sensors: {string.Join(", ", distanceSensors)}");
            
            var normalizedSteerAngle = _carController.CurrentSteerAngle / _carController.maxSteerAngle;
            sensor.AddObservation(normalizedSteerAngle);
            
            sensor.AddObservation(_previousSteerAction); // -1 to 1
            sensor.AddObservation(_previousMotorAction);
            
            // Debug.Log($"Steer Angle: {normalizedSteerAngle}, Previous Steer Action: {_previousSteerAction}, Previous Motor Action: {_previousMotorAction}");
            //
            // Debug.Log($"ALL: {relativePosition.x}, {relativePosition.y}, {distance}, {relativeTargetForward.x}, {relativeTargetForward.y}, {headingDot}, {headingCrossY}, {localVelocity.x}, {localVelocity.y}, {yawRate}, " +
            //           $"{string.Join(", ", distanceSensors)}, {normalizedSteerAngle}, {_previousSteerAction}, {_previousMotorAction}");
            //
            // Total Observations: 16
        }

        private bool _caseTooClose = false;
        
        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            var moveAction = actionBuffers.ContinuousActions[0];
            var steerAction = actionBuffers.ContinuousActions[1];
            
            //Debug.Log($"Received Actions - Move: {moveAction}, Steer: {steerAction}");

            var verticalInput = Mathf.Clamp(moveAction, -1f, 1f);
            var horizontalInput = Mathf.Clamp(steerAction, -1f, 1f);

            _carController.SetInput(verticalInput, horizontalInput, false);

            var lessonIndex = (int)_lessonIndex;

            if(_caseTooClose)
                CaseTooCloseReward();
            else
                switch (lessonIndex)
                {
                    case 0 or 1:
                        Reward0(); // Uzaklaşınca ceza ver // Başka tarafa dönerse de ceza ver
                        break;
                    case 6 or 7 or 12 or 13:
                        Reward0(true); // Uzaklaşınca ceza verme // Başka tarafa dönerse ceza ver
                        break;
                    default:
                        Reward0(true, false); // Uzaklaşınca ceza verme // Başka tarafa dönünce de ceza verme
                        break;
                }
            
        }
        
        //Forward
        private void Reward0(bool onlyWhenGettingCloser = false, bool onlyWhenImprovingAlignment = false)
        {
            if (IsParked())
            {
                endEpisodeReward += 2f;
                AddInternalReward(2f);
                EndEpisode();
                rewardSum += endEpisodeReward;
                return;
            }

            var dR = DistanceReward(onlyWhenGettingCloser) * 0.15f;
            var cR = CornerReward() * 0.25f;
            var aR = AlignmentReward(onlyWhenImprovingAlignment) * 0.3f;
            //var circleR = CirclePenalty() * 0.2f;
            var pP = 0f;
            pP += ProximityPenalty(sensingController.DistanceSensor1) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor2) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor3) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor4) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor5) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor6) * 0.2f;
            
            var distToTarget = DistanceToTarget;
            
            var iP = InactivityPenalty(distToTarget, sensingController.LocalVelocity.magnitude) * 0.2f;
            var aSP = AverageSpeedPenalty(distToTarget) * 0.2f;
            var sP = SteerActionPenalty();
            var mAP = MotorActionPenalty();
            
            distanceReward += dR;
            cornerReward += cR;
            alignmentReward += aR;
            //circlePenalty += circleR;
            proximityPenalty += pP;
            inactivityPenalty += iP;
            averageSpeedPenalty += aSP;
            steeringPenalty += sP;
            motorActionPenalty += mAP;
            
            
            AddInternalReward(dR); // MAX 0.3f
            AddInternalReward(cR); // MAX 0.2f
            AddInternalReward(aR); // MAX 0.2f
            //AddInternalReward(circleR); // MAX -0.2f
            AddInternalReward(pP); // MAX -0.2f (if all sensors are triggered at the same time)
            AddInternalReward(iP); // MAX -0.2f
            AddInternalReward(aSP); // MAX -0.2f
            AddInternalReward(sP); // MAX ??
            AddInternalReward(mAP); // MAX ??

            var distanceToTarget = DistanceToTarget;
            if (distanceToTarget < 0.2f)
            {
                var lsR = LowSpeedReward() * 0.2f;
                lowSpeedReward += lsR;
                AddInternalReward(lsR); // MAX 0.2f
            }

            var sR = -1f / MaxStep;
            stepReward += sR;
            AddInternalReward(sR);

            rewardSum = distanceReward + cornerReward + alignmentReward + lowSpeedReward + stepReward + circlePenalty +
                        proximityPenalty + inactivityPenalty + averageSpeedPenalty + steeringPenalty + motorActionPenalty;
            
            var dotTarget = Mathf.Abs(Vector3.Dot(transform.forward, _targetTransform.forward));
            var dotDist = Mathf.Abs(sensingController.HeadingDot);
            var closeToTarget = distanceToTarget < 0.2f;
            var badAlignment = dotTarget < 0.9f;
            var facingBadDirection = dotDist < 0.9f;

            if (closeToTarget && (badAlignment || facingBadDirection))
                _caseTooClose = true;
        }
        
        private void CaseTooCloseReward(bool onlyWhenGettingCloser = false, bool onlyWhenImprovingAlignment = false)
        {
            if (IsParked())
            {
                endEpisodeReward += 2f;
                AddInternalReward(2f);
                EndEpisode();
                rewardSum += endEpisodeReward;
                return;
            }

            var dR = -DistanceReward(onlyWhenGettingCloser) * 0.15f;
            var aR = AlignmentReward(onlyWhenImprovingAlignment) * 0.3f;
            //var circleR = CirclePenalty() * 0.2f;
            var pP = 0f;
            pP += ProximityPenalty(sensingController.DistanceSensor1) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor2) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor3) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor4) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor5) * 0.2f;
            pP += ProximityPenalty(sensingController.DistanceSensor6) * 0.2f;
            
            var distToTarget = DistanceToTarget;
            
            var iP = InactivityPenalty(distToTarget, sensingController.LocalVelocity.magnitude) * 0.2f;
            var aSP = AverageSpeedPenalty(distToTarget) * 0.2f;
            var sP = SteerActionPenalty();
            var mAP = MotorActionPenalty();
            
            distanceReward += dR;
            alignmentReward += aR;
            //circlePenalty += circleR;
            proximityPenalty += pP;
            inactivityPenalty += iP;
            averageSpeedPenalty += aSP;
            steeringPenalty += sP;
            motorActionPenalty += mAP;
            
            
            AddInternalReward(dR); // MAX 0.3f
            AddInternalReward(aR); // MAX 0.2f
            //AddInternalReward(circleR); // MAX -0.2f
            AddInternalReward(pP); // MAX -0.2f (if all sensors are triggered at the same time)
            AddInternalReward(iP); // MAX -0.2f
            AddInternalReward(aSP); // MAX -0.2f
            AddInternalReward(sP); // MAX ??
            AddInternalReward(mAP); // MAX ??
            
            

            var distanceToTarget = DistanceToTarget;

            var sR = -1f / MaxStep;
            stepReward += sR;
            AddInternalReward(sR);

            rewardSum = distanceReward + cornerReward + alignmentReward + lowSpeedReward + stepReward + circlePenalty +
                        proximityPenalty + inactivityPenalty + averageSpeedPenalty + steeringPenalty + motorActionPenalty;
            
            var dotTarget = Mathf.Abs(Vector3.Dot(transform.forward, _targetTransform.forward));
            var dotDist = Mathf.Abs(sensingController.HeadingDot);
            var farFromTarget = distanceToTarget > 0.4f;
            var goodAlignment = dotTarget > 0.9f;
            var facingGoodDirection = dotDist > 0.9f;

            var dotTargetReward = HeadingReward(dotDist);
            AddInternalReward(dotTargetReward * 0.2f);

            if (farFromTarget || (goodAlignment && facingGoodDirection))
                _caseTooClose = false;
        }
        
        // private void Reward1()
        // {
        //     if (IsParked())
        //     {
        //         endEpisodeReward += 2f;
        //         AddInternalReward(2f);
        //         EndEpisode();
        //         rewardSum += endEpisodeReward;
        //         return;
        //     }
        //
        //     var dR = DistanceReward(true) * 0.3f;
        //     var cR = CornerReward() * 0.2f;
        //     var aR = AlignmentReward() * 0.2f;
        //     var circleR = CirclePenalty() * 0.2f;
        //     var pP = 0f;
        //     pP += ProximityPenalty(sensingController.DistanceSensor1) * 0.3f;
        //     pP += ProximityPenalty(sensingController.DistanceSensor2) * 0.3f;
        //     pP += ProximityPenalty(sensingController.DistanceSensor3) * 0.3f;
        //     pP += ProximityPenalty(sensingController.DistanceSensor4) * 0.3f;
        //     pP += ProximityPenalty(sensingController.DistanceSensor5) * 0.3f;
        //     pP += ProximityPenalty(sensingController.DistanceSensor6) * 0.3f;
        //     
        //     var iR = InactivityPenalty(DistanceToTarget, sensingController.LocalVelocity.magnitude) * 0.3f;
        //     
        //     distanceReward += dR;
        //     cornerReward += cR;
        //     alignmentReward += aR;
        //     circlePenalty += circleR;
        //     proximityPenalty += pP;
        //     inactivityPenalty += iR;
        //     
        //     
        //     AddInternalReward(dR); // MAX 0.3f
        //     AddInternalReward(cR); // MAX 0.2f
        //     AddInternalReward(aR); // MAX 0.2f
        //     AddInternalReward(circleR); // MAX -0.2f
        //     AddInternalReward(pP); // MAX -0.2f (if all sensors are triggered at the same time)
        //     AddInternalReward(iR); // MAX -0.2f
        //
        //     var distanceToTarget = DistanceToTarget;
        //     if (distanceToTarget < 0.2f)
        //     {
        //         var lsR = LowSpeedReward() * 0.2f;
        //         lowSpeedReward += lsR;
        //         AddInternalReward(lsR); // MAX 0.2f
        //     }
        //
        //     var sR = -1f / MaxStep;
        //     stepReward += sR;
        //     AddInternalReward(sR);
        //     
        //     rewardSum = distanceReward + cornerReward + alignmentReward + lowSpeedReward + stepReward + circlePenalty;
        // }
        //
        // private void Reward2()
        // {
        //     if (IsParked())
        //     {
        //         endEpisodeReward += 2f;
        //         AddInternalReward(2f);
        //         EndEpisode();
        //         rewardSum += endEpisodeReward;
        //         return;
        //     }
        //
        //     var dR = DistanceReward(true) * 0.3f;
        //     var cR = CornerReward() * 0.2f;
        //     var aR = AlignmentReward(true) * 0.2f;
        //     var circleR = CirclePenalty() * 0.2f;
        //     var pR = 0f;
        //     pR += ProximityPenalty(sensingController.DistanceSensor1) * 0.3f;
        //     pR += ProximityPenalty(sensingController.DistanceSensor2) * 0.3f;
        //     pR += ProximityPenalty(sensingController.DistanceSensor3) * 0.3f;
        //     pR += ProximityPenalty(sensingController.DistanceSensor4) * 0.3f;
        //     pR += ProximityPenalty(sensingController.DistanceSensor5) * 0.3f;
        //     pR += ProximityPenalty(sensingController.DistanceSensor6) * 0.3f;
        //     
        //     var iR = InactivityPenalty(DistanceToTarget, sensingController.LocalVelocity.magnitude) * 0.3f;
        //     
        //     distanceReward += dR;
        //     cornerReward += cR;
        //     alignmentReward += aR;
        //     circlePenalty += circleR;
        //     proximityPenalty += pR;
        //     inactivityPenalty += iR;
        //     
        //     
        //     AddInternalReward(dR); // MAX 0.3f
        //     AddInternalReward(cR); // MAX 0.2f
        //     AddInternalReward(aR); // MAX 0.2f
        //     AddInternalReward(circleR); // MAX -0.2f
        //     AddInternalReward(pR); // MAX -0.2f (if all sensors are triggered at the same time)
        //     AddInternalReward(iR); // MAX -0.2f
        //
        //     var distanceToTarget = DistanceToTarget;
        //     if (distanceToTarget < 0.2f)
        //     {
        //         var lsR = LowSpeedReward() * 0.2f;
        //         lowSpeedReward += lsR;
        //         AddInternalReward(lsR); // MAX 0.2f
        //     }
        //
        //     var sR = -1f / MaxStep;
        //     stepReward += sR;
        //     AddInternalReward(sR);
        //     
        //     rewardSum = distanceReward + cornerReward + alignmentReward + lowSpeedReward + stepReward + circlePenalty;
        // }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Obstacle"))
            {
                SetInternalReward(-1.5f + circlePenalty + inactivityPenalty + proximityPenalty);
                endEpisodeReward = -1.5f + circlePenalty + inactivityPenalty + proximityPenalty;
                EndEpisode();
                return;
            }

            if (other.CompareTag("Wall"))
            {
                SetInternalReward(-2f + circlePenalty + inactivityPenalty + proximityPenalty);
                endEpisodeReward = -2f + circlePenalty + inactivityPenalty + proximityPenalty;
                EndEpisode();
                return;
            }
        }


        private float CornerReward()
        {
            var insideCorners = GetCornersInside();
            var rew = (insideCorners - _previousInsideCorners) * 0.125f;
            _previousInsideCorners = insideCorners;
            return rew;
            // MAX 1
        }

        private float DistanceReward(bool onlyWhenGettingCloser = false)
        {
            var distanceToTarget = DistanceToTarget;
            float rewardToReturn = 0f;

            if (onlyWhenGettingCloser)
            {
                if (_prevDistanceToTarget > distanceToTarget)
                {
                    rewardToReturn = (_prevDistanceToTarget - distanceToTarget) / _initialDistanceToTarget;
                    _prevDistanceToTarget = distanceToTarget;
                }
            }
            else
            {
                rewardToReturn = (_prevDistanceToTarget - distanceToTarget) / _initialDistanceToTarget;
                _prevDistanceToTarget = distanceToTarget; 
            }

            return rewardToReturn;
        }

        private float AlignmentReward(bool onlyWhenImproving = false)
        {
            var headingDot = Vector3.Dot(transform.forward, _targetTransform.forward);
            var alignment = Mathf.Abs(headingDot); 

            float rewardToReturn = 0f;

            if (onlyWhenImproving)
            {
                if (alignment > _prevAlignment)
                {
                    rewardToReturn = (alignment - _prevAlignment);
                    _prevAlignment = alignment;
                }
            }
            else
            {
                rewardToReturn = (alignment - _prevAlignment);
                _prevAlignment = alignment;
            }

            return rewardToReturn;
        }

        private float HeadingReward(float dotDist)
        {
            var alignment = dotDist; 

            var rewardToReturn = 0f;
            
            rewardToReturn = (alignment - _prevDotToTarget);
            _prevDotToTarget = alignment;

            return rewardToReturn;
        }

        private float LowSpeedReward()
        {
            var speed = sensingController.LocalVelocity.magnitude;
            var speedRewardRaw = (_carController.maxSpeed - Mathf.Min(speed, _carController.maxSpeed));
            var speedReward = speedRewardRaw * (1f / MaxStep);
            return speedReward;
            // MAX 1f
        }

        private float CirclePenalty()
        {
            var parkingCircleRadius = GetManeuverCircleRadius(_targetTransform.position, _targetTransform.forward,
                _carController.maxSteerAngle, out var targetCircleCenterRight, out var targetCircleCenterLeft);
            
            var carCircleRadius = GetManeuverCircleRadius(transform.position, transform.forward, _carController.maxSteerAngle,
                out var carCircleCenterRight, out var carCircleCenterLeft);
            
            var distanceRight1 = Vector3.Distance(targetCircleCenterRight, carCircleCenterRight);
            var distanceRight2 = Vector3.Distance(targetCircleCenterLeft, carCircleCenterRight);
            
            var diameter = parkingCircleRadius * 2;
            
            var normalizedDistanceRight1 = distanceRight1 / diameter;
            var normalizedDistanceRight2 = distanceRight2 / diameter;
            
            if (normalizedDistanceRight1 < 0.9f && normalizedDistanceRight2 < 0.9f)
            {
                var maxNormalizedDistanceRight = Mathf.Max(normalizedDistanceRight1, normalizedDistanceRight2);
                return -(1 - maxNormalizedDistanceRight) * (1f / MaxStep);
            }
            
            var distanceLeft1 = Vector3.Distance(targetCircleCenterRight, carCircleCenterLeft);
            var distanceLeft2 = Vector3.Distance(targetCircleCenterLeft, carCircleCenterLeft);
            
            var normalizedDistanceLeft1 = distanceLeft1 / diameter;
            var normalizedDistanceLeft2 = distanceLeft2 / diameter;
            
            if (normalizedDistanceLeft1 < 0.9f && normalizedDistanceLeft2 < 0.9f)
            {
                var maxNormalizedDistanceLeft = Mathf.Max(normalizedDistanceLeft1, normalizedDistanceLeft2);
                return -(1 - maxNormalizedDistanceLeft) * (1f / MaxStep);
            }
            
            return 0f;
        }

        private float ProximityPenalty(float hitDistance, float safeDistance = 0.1f)
        {
            if (hitDistance >= safeDistance || hitDistance <= 0f) return 0f;

            var dangerRatio = 1f - (hitDistance / safeDistance);

            return -dangerRatio * 0.001f;
        }

        private float InactivityPenalty(float distanceToTarget, float currentSpeed, float targetRadius = 0.2f)
        {
            if (distanceToTarget <= targetRadius) return 0f;
            var minSpeed = _carController.maxSpeed * 0.25f;
            var absoluteSpeed = Mathf.Abs(currentSpeed);
            
            if (absoluteSpeed >= minSpeed) return 0f;
            
            var slownessRatio = 1f - (absoluteSpeed / minSpeed);

            return -slownessRatio * 0.002f;
        }
        
        private float AverageSpeedPenalty(float distanceToTarget, float targetRadius = 0.2f)
        {
            _averageSpeedStepCounter++;
            if (_averageSpeedStepCounter < 100) return 0f;
            var pos = sensingController.transform.position;
            if (distanceToTarget <= targetRadius)
            {
                _previousPosition = pos;
                _averageSpeedStepCounter = 0;
                return 0f;
            }
            
            var distanceTraveled = Vector3.Distance(pos, _previousPosition);
            var averageSpeed = distanceTraveled / (_averageSpeedStepCounter * Time.fixedDeltaTime);
            var minAverageSpeed = _carController.maxSpeed * 0.15f;
            
            if (averageSpeed >= minAverageSpeed)
            {
                _previousPosition = pos;
                _averageSpeedStepCounter = 0;
                return 0f;
            }
            
            var penaltyRatio = 1f - (averageSpeed / minAverageSpeed);
            
            _averageSpeedStepCounter = 0;
            return -penaltyRatio * (100f / MaxStep);
        }

        private float SteerActionPenalty()
        {
            var steerAction = _carController.steerInput;
            var steerDifference = Mathf.Abs(steerAction - _previousSteerAction);
            _previousSteerAction = steerAction;
            var penaltyRatio = steerDifference * 0.5f;
            return -penaltyRatio * 0.01f;
        }
        private float MotorActionPenalty()
        {
            var motorAction = _carController.motorInput;
            var motorDifference = Mathf.Abs(motorAction - _previousMotorAction);
            _previousMotorAction = motorAction;
            var penaltyRatio = motorDifference * 0.5f;
            return -penaltyRatio * 0.01f;
        }

        private void SetInternalReward(float value)
        {
            SetReward(value);
            reward = value;
        }

        private void AddInternalReward(float value)
        {
            AddReward(value);
            reward += value;
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var continuousActionsOut = actionsOut.ContinuousActions;
            if (isImitationLearning && preDefinedMovements)
            {
                continuousActionsOut[0] = _imitationMoveInput.y;
                continuousActionsOut[1] = _imitationMoveInput.x;
                return;
            }
            continuousActionsOut[0] = _moveInput.y;
            continuousActionsOut[1] = _moveInput.x;
        }

        private bool IsParked(float insideRatioThreshold = 0.95f, float speedThreshold = 0.01f,
            float alignThreshold = 0.99f, float distanceThreshold = 0.1f)
        {
            var insideCorners = GetCornersInside();
            var insideRatio = insideCorners / 8f;

            var speed = sensingController.LocalVelocity.magnitude;

            var forward = transform.forward;
            var targetForward = _targetTransform.forward;
            var align = Mathf.Abs(Vector3.Dot(forward, targetForward));
            
            var distanceToTargetCenter = DistanceToTarget;

            //Debug.Log($"InsideRatio: {insideRatio}, Speed: {speed}, Align: {align}, DistanceToTargetCenter: {distanceToTargetCenter}");

            return insideRatio >= insideRatioThreshold
                   && speed < speedThreshold
                   && align > alignThreshold
                   && distanceToTargetCenter < distanceThreshold;
        }

        private Vector3[] _boxCorners = new Vector3[8];
        private int GetCornersInside()
        {
            var cornersInside = 0;
            GetWorldCorners(selfCollider, _boxCorners);
            foreach (var corner in _boxCorners)
            {
                var closest = targetCollider.ClosestPoint(corner);
                if ((closest - corner).sqrMagnitude < 1e-4f)
                    cornersInside++;
            }

            return cornersInside;
        }

        
        
        private static void GetWorldCorners(BoxCollider box, Vector3[] corners)
        {
            var t = box.transform;
            var c = box.center;
            var s = box.size * 0.5f;

            corners[0] = t.TransformPoint(c + new Vector3(-s.x, -s.y, -s.z));
            corners[1] = t.TransformPoint(c + new Vector3(-s.x, -s.y,  s.z));
            corners[2] = t.TransformPoint(c + new Vector3(-s.x,  s.y, -s.z));
            corners[3] = t.TransformPoint(c + new Vector3(-s.x,  s.y,  s.z));
            corners[4] = t.TransformPoint(c + new Vector3( s.x, -s.y, -s.z));
            corners[5] = t.TransformPoint(c + new Vector3( s.x, -s.y,  s.z));
            corners[6] = t.TransformPoint(c + new Vector3( s.x,  s.y, -s.z));
            corners[7] = t.TransformPoint(c + new Vector3( s.x,  s.y,  s.z));
        }

        private float GetManeuverCircleRadius(Vector3 pos, Vector3 forward, float steerAngle, out Vector3 circleCenterRight, out Vector3 circleCenterLeft)
        {
            var r = 2 * _carController.wheelbase * Mathf.Tan((90f - steerAngle) * Mathf.Deg2Rad);
            
            var rightDir = Quaternion.Euler(0, 90, 0) * forward;
            circleCenterRight = pos + rightDir * r;
            
            var leftDir = Quaternion.Euler(0, -90, 0) * forward;
            circleCenterLeft = pos + leftDir * r;
            
            return r;
        }

        // private void OnDrawGizmos()
        // {
        //     if(!displayCircles) return;
        //     if(!_carController || !_targetTransform) return;
        //     var parkingCircleRadius = GetManeuverCircleRadius(_targetTransform.position, _targetTransform.forward,
        //         _carController.maxSteerAngle, out var targetCircleCenterRight, out var targetCircleCenterLeft);
        //     Gizmos.color = Color.green;
        //     Gizmos.DrawSphere(targetCircleCenterRight, 0.01f);
        //     Gizmos.DrawSphere(targetCircleCenterLeft, 0.01f);
        //     //Gizmos.DrawWireSphere(targetCircleCenterRight, parkingCircleRadius);
        //     //Gizmos.DrawWireSphere(targetCircleCenterLeft, parkingCircleRadius);
        //     UnityEditor.Handles.DrawWireDisc(targetCircleCenterRight ,Vector3.up,parkingCircleRadius);
        //     UnityEditor.Handles.DrawWireDisc(targetCircleCenterLeft ,Vector3.up,parkingCircleRadius);
        //     
        //     var carCircleRadius = GetManeuverCircleRadius(transform.position, transform.forward, _carController.maxSteerAngle,
        //         out var carCircleCenterRight, out var carCircleCenterLeft);
        //     Gizmos.color = Color.blue;
        //     Gizmos.DrawSphere(carCircleCenterRight, 0.01f);
        //     Gizmos.DrawSphere(carCircleCenterLeft, 0.01f);
        //     //Gizmos.DrawWireSphere(carCircleCenterRight, carCircleRadius);
        //     //Gizmos.DrawWireSphere(carCircleCenterLeft, carCircleRadius);
        //     UnityEditor.Handles.DrawWireDisc(carCircleCenterRight ,Vector3.up,carCircleRadius);
        //     UnityEditor.Handles.DrawWireDisc(carCircleCenterLeft ,Vector3.up,carCircleRadius);
        //     
        // }
    }
}