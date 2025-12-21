using System.Linq;
using TrajectoryPlanning_TestDemo.SensingUnit;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.Serialization;

namespace TrajectoryPlanning_TestDemo.CarControl
{
    [RequireComponent(typeof(Rigidbody), typeof(CarController))]
    public class AutonomousCarController : Agent
    {
        [Header("Target Settings")] 
        [SerializeField] private BoxCollider targetCollider;
        [SerializeField] private SensingController sensingController;
        [SerializeField] private BoxCollider selfCollider;
        [SerializeField] private GameObject[] obstacles;
        [SerializeField] private float defaultParkingLesson = 0f;
        
        private PlayerControls _playerControls;
        private Vector2 _moveInput;
        
        private Rigidbody _rigidbody;
        private CarController _carController;
        
        private Transform _targetTransform;
        private int _previousInsideCorners;
        private float _prevDistanceToTarget;
        private float _prevAlignment;
        
        //private float _verticalInput;
        //private float _horizontalInput;
        public float episodeReward;
        public float reward;
        
        private float _lessonIndex;
        private float _initialDistanceToTarget;
        protected override void Awake()
        {
            base.Awake();
            _rigidbody = GetComponent<Rigidbody>();
            _carController = GetComponent<CarController>();
            _playerControls = new PlayerControls();
            _targetTransform = targetCollider.transform;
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
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.linearVelocity = Vector3.zero;
            
            _lessonIndex = Academy.Instance.EnvironmentParameters.GetWithDefault("parking_lesson", defaultParkingLesson);
            var lessonIndex = (int)_lessonIndex;
            
            ConfigureScenario(lessonIndex);
            
            // Değişkenleri sıfırla
            _prevAlignment = Mathf.Abs(Vector3.Dot(transform.forward, _targetTransform.forward));
            _previousInsideCorners = GetCornersInside();
            _prevDistanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
            _initialDistanceToTarget = _prevDistanceToTarget;

            episodeReward = reward;
            reward = 0f;
        }

        private void ConfigureScenario(int lessonIndex)
        {
            if (lessonIndex > 0 && Random.value < 0.25f)
            {
                var randomPreviousLevel = Random.Range(0, lessonIndex); // 0 ile mevcut level arasındaki eski derslerden biri
                ConfigureScenario(randomPreviousLevel); // Recursive olarak eski dersi çağır
                return; // Fonksiyondan çık, işlemi bitir.
            }

            foreach (var obstacle in obstacles)
            {
                obstacle.SetActive(false);
            }

            switch (lessonIndex)
            {
                case 0:
                    Begin(0,0,-0.4f,0.4f,0,0); break;
                case 1:
                    Begin(0,0,-0.4f,0.4f,180,180); break;
                case 2:
                    Begin(0,0,-0.5f,0.4f,-30,30); break;
                case 3:
                    Begin(0,0,-0.5f,0.4f,150,210); break;
                case 4:
                    Begin(0,0,-0.6f,0.4f,-60,60); break;
                case 5:
                    Begin(0,0,-0.6f,0.4f,120,240); break;
                case 6:
                    Begin(-0.2f,0.2f,-0.6f,0.4f,0,0); break;
                case 7:
                    Begin(-0.2f,0.2f,-0.6f,0.4f,180,180); break;
                case 8:
                    Begin(-0.2f,0.2f,-0.6f,0.4f,-30,30); break;
                case 9:
                    Begin(-0.2f,0.2f,-0.6f,0.4f,150,210); break;
                case 10:
                    Begin(-0.2f,0.2f,-0.6f,0.4f,-60,60); break;
                case 11:
                    Begin(-0.2f,0.2f,-0.6f,0.4f,120,240); break;
                case 12:
                    Begin(-0.4f,0.4f,-0.6f,0.4f,0,0); break;
                case 13:
                    Begin(-0.4f,0.4f,-0.6f,0.4f,180,180); break;
                case 14:
                    Begin(-0.4f,0.4f,-0.6f,0.4f,-30,30); break;
                case 15:
                    Begin(-0.4f,0.4f,-0.6f,0.4f,150,210); break;
                case 16:
                    Begin(-0.4f,0.4f,-0.6f,0.4f,-60,60); break;
                case 17:
                    Begin(-0.4f,0.4f,-0.6f,0.4f,120,240); break;
                case 18:
                    Begin(-0.7f,0.7f,-0.5f,0.4f,0,360); break;
                default:
                    Begin(-0.7f,0.7f,-0.5f,0.4f,0,360); 
                    foreach (var obstacle in obstacles)
                    {
                        obstacle.SetActive(true);
                    }
                    break;
            }
        }

        private void Begin(float minX, float maxX, float minY, float maxY, float minRot, float maxRot)
        {
            var spawnPosX = Random.Range(minX, maxX);
            var spawnPosZ = Random.Range(minY, maxY);
            transform.localPosition = new Vector3(spawnPosX, 0.01f, spawnPosZ);
            
            var randomYAngle = Random.Range(minRot, maxRot);
            transform.localRotation = Quaternion.Euler(0f, randomYAngle, 0f);
        }

        // private void Begin0()
        // {
        //     var spawnPos = _targetTransform.position - _targetTransform.forward * Random.Range(0.2f, 0.7f); 
        //     spawnPos.y = 0.01f;
        //     transform.position = spawnPos;
        //     
        //     transform.rotation = _targetTransform.rotation;
        // }
        // private void Begin1()
        // {
        //     var spawnPos = _targetTransform.position - _targetTransform.forward * Random.Range(0.2f, 0.7f); 
        //     spawnPos.y = 0.01f;
        //     transform.position = spawnPos;
        //     
        //     transform.rotation = _targetTransform.rotation * Quaternion.Euler(0, 180f, 0);
        // }
        // private void Begin2()
        // {
        //     var spawnPos = _targetTransform.position - _targetTransform.forward * Random.Range(0.4f, 0.7f); 
        //     spawnPos.y = 0.01f;
        //     transform.position = spawnPos;
        //     
        //     var randomAngle = Random.Range(0, 360);
        //     transform.rotation = _targetTransform.rotation * Quaternion.Euler(0, randomAngle, 0);
        // }
        // private void Begin3()
        // {
        //     transform.localPosition = new Vector3(Random.Range(-0.7f, 0.7f), 0.01f, Random.Range(-0.5f, 0.4f));
        //     transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        // }
        // private void Begin4()
        // {
        //     transform.localPosition = new Vector3(Random.Range(-0.7f, 0.7f), 0.01f, Random.Range(-0.5f, 0.4f));
        //     transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        //     
        //     foreach (var obstacle in obstacles)
        //     {
        //         obstacle.SetActive(true);
        //     }
        // }
        public override void CollectObservations(VectorSensor sensor)
        {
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
            
            // 10 Sensors
            
            var distanceSensors = new float[]
            {
                sensingController.DistanceSensor1,
                sensingController.DistanceSensor2,
                sensingController.DistanceSensor3,
                sensingController.DistanceSensor4,
                sensingController.DistanceSensor5,
                sensingController.DistanceSensor6,
                sensingController.DistanceSensor7,
                sensingController.DistanceSensor8
            };
            foreach (var distanceSensor in distanceSensors)
            {
                sensor.AddObservation(distanceSensor); // 0 to 1
                // 8 Sensors
            }
            
            // Total Observations: 18
        }
        
        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            var center = selfCollider.center;
            var targetCenter = targetCollider.center;
            
            var moveAction = actionBuffers.ContinuousActions[0];
            var steerAction = actionBuffers.ContinuousActions[1];
            
            var verticalInput = Mathf.Clamp(moveAction, -1f, 1f);
            var horizontalInput = Mathf.Clamp(steerAction, -1f, 1f);
            
            _carController.SetInput(verticalInput, horizontalInput, false);

            var lessonIndex = (int)_lessonIndex;

            switch (lessonIndex)
            {
                case 0 or 1:
                    Reward0(); // Uzaklaşınca ceza ver // Başka tarafa dönerse de ceza ver
                    break;
                case 6 or 7 or 12 or 13:
                    Reward1(); 
                    break;
                default:
                    Reward2();
                    break;
            }
            
            // switch (_lessonIndex)
            // {
            //     case <0.5f:
            //         Reward0();
            //         break;
            //     case <1.5f:
            //         Reward1();
            //         break;
            //     case <2.5f:
            //         Reward2();
            //         break;
            //     case <3.5f:
            //         Reward3();
            //         break;
            //     default:
            //         Reward4();
            //         break;
            // }
            
            //RewardPhase2();
        }

        //Forward
        private void Reward0()
        {
            if (IsParked())
            {
                AddInternalReward(2f);
                EndEpisode();
                return;
            }
            AddInternalReward(DistanceReward() * 0.3f); // MAX 0.3f
            AddInternalReward(CornerReward() * 0.2f); // MAX 0.2f
            AddInternalReward(AlignmentReward() * 0.2f); // MAX 0.2f
            
            var distanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
            if(distanceToTarget < 0.2f)
                AddInternalReward(LowSpeedReward() * 0.2f); // MAX 0.2f
            
            AddInternalReward(-1f/MaxStep);
        }
        private void Reward1()
        {
            if (IsParked())
            {
                AddInternalReward(2f);
                EndEpisode();
                return;
            }
            AddInternalReward(DistanceReward(true) * 0.3f); // MAX 0.3f
            AddInternalReward(CornerReward() * 0.2f); // MAX 0.2f
            AddInternalReward(AlignmentReward() * 0.2f); // MAX 0.2f
            
            var distanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
            if(distanceToTarget < 0.2f)
                AddInternalReward(LowSpeedReward() * 0.2f); // MAX 0.2f
            
            AddInternalReward(-1f/MaxStep);
        }
        private void Reward2()
        {
            if (IsParked())
            {
                AddInternalReward(2f);
                EndEpisode();
                return;
            }
            AddInternalReward(DistanceReward(true) * 0.3f); // MAX 0.3f
            AddInternalReward(CornerReward() * 0.2f); // MAX 0.2f
            AddInternalReward(AlignmentReward(true) * 0.2f); // MAX 0.2f
            
            var distanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
            if(distanceToTarget < 0.2f)
                AddInternalReward(LowSpeedReward() * 0.2f); // MAX 0.2f
            
            AddInternalReward(-1f/MaxStep);
        }

        private void OnTriggerEnter(Collider other)
        {
            if(other.CompareTag("Obstacle"))
            {
                SetInternalReward(-1.5f);
                EndEpisode();
                return;
            }

            if (other.CompareTag("Wall"))
            {
                SetInternalReward(-2f);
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
            var distanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
            //Debug.Log(distanceToTarget);

            if (onlyWhenGettingCloser)
            {
                if (_prevDistanceToTarget > distanceToTarget)
                {
                    var r1 = (_prevDistanceToTarget - distanceToTarget) / _initialDistanceToTarget;
                    _prevDistanceToTarget = distanceToTarget;
                    return  r1;
                }

                return 0f;
            }
            
            var r2 = (_prevDistanceToTarget - distanceToTarget) / _initialDistanceToTarget;
            _prevDistanceToTarget = distanceToTarget;
            return  r2;
            
            // MAX 1f
        }

        private float AlignmentReward(bool onlyWhenImproving = false)
        {
            if (onlyWhenImproving)
            {
                var headingDot = Vector3.Dot(transform.forward, _targetTransform.forward);
                var alignment = Mathf.Abs(headingDot);
                if (alignment > _prevAlignment)
                {
                    var alignReward = (alignment - _prevAlignment);
                    _prevAlignment = alignment;
                    return alignReward;
                }

                return 0f;
            }
            var headingDot2 = Vector3.Dot(transform.forward, _targetTransform.forward);
            var alignment2 = Mathf.Abs(headingDot2);
            var alignReward2 = (alignment2 - _prevAlignment);
            _prevAlignment = alignment2;
            return alignReward2;
            // MAX 1f
        }

        private float LowSpeedReward()
        {
            var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            var speed = new Vector2(localVel.x, localVel.z).magnitude;
            var speedRewardRaw = (1 - Mathf.Min(speed, 1));
            var speedReward = speedRewardRaw * (1f / MaxStep);
            return speedReward;
            // MAX 1f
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
            continuousActionsOut[0] = _moveInput.y;
            continuousActionsOut[1] = _moveInput.x;
        }
        
        private bool IsParked(float insideRatioThreshold = 0.95f, float speedThreshold = 0.05f,
            float alignThreshold = 0.95f, float distanceThreshold = 0.1f)
        {
            var insideCorners = GetCornersInside();
            var insideRatio = insideCorners / 8f;
            
            var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            var speed = new Vector2(localVel.x, localVel.z).magnitude;
            
            var forward = transform.forward;
            var targetForward = _targetTransform.forward;
            var align = Mathf.Abs(Vector3.Dot(forward, targetForward));

            var l = selfCollider.bounds.center - targetCollider.bounds.center;
            l.y = 0;
            var distanceToTargetCenter = l.magnitude;
            
            //Debug.Log($"InsideRatio: {insideRatio}, Speed: {speed}, Align: {align}, DistanceToTargetCenter: {distanceToTargetCenter}");
            
            return insideRatio >= insideRatioThreshold        
                   && speed < speedThreshold            
                   && align > alignThreshold           
                   && distanceToTargetCenter < distanceThreshold;
        }
        
        private int GetCornersInside()
        {
            var cornersInside = 0;
            foreach (var corner in GetWorldCorners(selfCollider))
            {
                var closest = targetCollider.ClosestPoint(corner);
                if ((closest - corner).sqrMagnitude < 1e-4f)
                    cornersInside++;
            }

            return cornersInside;
        }
        
        private static Vector3[] GetWorldCorners(BoxCollider box)
        {
            var t = box.transform;
            var c = box.center;
            var s = box.size * 0.5f;

            Vector3[] localOffsets =
            {
                new Vector3(-s.x, -s.y, -s.z),
                new Vector3(-s.x, -s.y,  s.z),
                new Vector3(-s.x,  s.y, -s.z),
                new Vector3(-s.x,  s.y,  s.z),
                new Vector3( s.x, -s.y, -s.z),
                new Vector3( s.x, -s.y,  s.z),
                new Vector3( s.x,  s.y, -s.z),
                new Vector3( s.x,  s.y,  s.z),
            };

            return localOffsets.Select(off => t.TransformPoint(c + off)).ToArray();
        }

    }
}