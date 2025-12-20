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
        
        private PlayerControls _playerControls;
        private Vector2 _moveInput;
        
        private Rigidbody _rigidbody;
        private CarController _carController;
        
        private Transform _targetTransform;
        private int _previousInsideCorners;
        private float _prevDistanceToTarget;
        
        //private float _verticalInput;
        //private float _horizontalInput;
        public float episodeReward;
        public float reward;
        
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
            
            // _rigidbody.angularVelocity = Vector3.zero;
            // _rigidbody.linearVelocity = Vector3.zero;
            //
            // // TODO: Set car position according to controller
            // transform.localPosition = new Vector3(Random.Range(-0.7f, 0.7f), 0.01f, Random.Range(-0.5f, 0.4f));
            // transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            //
            // _previousInsideCorners = GetCornersInside();
            // _prevDistanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
            //
            // episodeReward = reward;
            // reward = 0f;
        }
        
        private void CurriculumBegin()
        {
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.linearVelocity = Vector3.zero;
            
            // ML-Agents Academy'den mevcut ders seviyesini okuyoruz.
            // Eğer konfigürasyon yoksa varsayılan olarak 2 (Zor) döner.
            float lessonIndex = Academy.Instance.EnvironmentParameters.GetWithDefault("parking_lesson", 0f);

            if (lessonIndex < 0.5f) // LESSON 0: Kolay Başlangıç (Sadece Geri Git)
            {
                Vector3 spawnPos = _targetTransform.position - _targetTransform.forward * 0.2f; 
                spawnPos.y = 0.01f;
                transform.position = spawnPos;
                
                transform.rotation = _targetTransform.rotation * Quaternion.Euler(0, 180f, 0);
            }
            else if (lessonIndex < 1.5f) // LESSON 1: Orta Zorluk (Hafif Açılı)
            {
                float randomOffset = Random.Range(-0.2f, 0.2f);
                Vector3 spawnPos = _targetTransform.position - (_targetTransform.forward * 0.5f) + (_targetTransform.right * randomOffset);
                spawnPos.y = 0.01f;
                transform.position = spawnPos;

                // Hafif rastgele rotasyon (+- 30 derece)
                float randomAngle = Random.Range(-150f, 210f);
                transform.rotation = _targetTransform.rotation * Quaternion.Euler(0, randomAngle, 0);
            }
            else // LESSON 2: Tam Rastgele (Senin Orijinal Kodun)
            {
                // TODO: Set car position according to controller
                // Burada transform.localPosition kullanarak sahneye göre rastgele atıyorsun.
                transform.localPosition = new Vector3(Random.Range(-0.7f, 0.7f), 0.01f, Random.Range(-0.5f, 0.4f));
                transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
            
            // Değişkenleri sıfırla
            _previousInsideCorners = GetCornersInside();
            _prevDistanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);

            episodeReward = reward;
            reward = 0f;
        }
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
            var moveAction = actionBuffers.ContinuousActions[0];
            var steerAction = actionBuffers.ContinuousActions[1];
            
            var verticalInput = Mathf.Clamp(moveAction, -1f, 1f);
            var horizontalInput = Mathf.Clamp(steerAction, -1f, 1f);
            
            _carController.SetInput(verticalInput, horizontalInput, false);
            
            RewardPhase2();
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
        
        private void RewardPhase2()
        {
            if (IsParked())
            {
                if(Vector3.Dot(transform.forward,_targetTransform.forward) > 0f)
                    AddInternalReward(1f);
                else
                    AddInternalReward(3f);
                //AddInternalReward(4f);
                EndEpisode();
                return;
            }
            
            // if(transform.localPosition.x > 0.9f || transform.localPosition.x < -0.9f || 
            //    transform.localPosition.z > 0.9f || transform.localPosition.z < -0.9f)
            // {
            //     SetInternalReward(-1f);
            //     EndEpisode();
            //     return;
            // }
            
            AddInternalReward(CornerReward()); // MAX 0.4f
            AddInternalReward(DistanceReward()); // MAX 0.15f
            AddInternalReward(AlignmentAndSpeedReward()); // MAX 0.3f
            AddInternalReward(ForwardLineReward()); // MAX 0.1f
            
            var lessonIndex = Academy.Instance.EnvironmentParameters.GetWithDefault("parking_lesson", 0f);
            if (lessonIndex < 1.5f) // LESSON 0: Kolay Başlangıç (Sadece Geri Git)
            {
                AddInternalReward(MoveBackReward()); // MAX 0.05f
            }
            
            // Total MAX REWARD: 1f

            AddInternalReward(-1f/MaxStep);
        }

        private float CornerReward()
        {
            var insideCorners = GetCornersInside();
            var rew = (insideCorners - _previousInsideCorners) * 0.05f;
            _previousInsideCorners = insideCorners;
            return rew;
            // MAX 0.4f (8 corners)
        } 
        private float DistanceReward()
        {
            var distanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
            //Debug.Log(distanceToTarget);
            //if (_prevDistanceToTarget > distanceToTarget)
            //{
                var r = (_prevDistanceToTarget - distanceToTarget) * 0.1f;
                _prevDistanceToTarget = distanceToTarget;
                return  r;
            //}
            return 0f;
            // MAX 0.15f
        }
        private float AlignmentAndSpeedReward(float distanceThreshold = 0.2f)
        {
            var distanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);
            var totalReward = 0f;
            var headingDot = Vector3.Dot(transform.forward, _targetTransform.forward);
            var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            if (distanceToTarget < distanceThreshold)
            {
                // Yön hizalığına göre bonus
                var alignBonus = Mathf.Abs(headingDot); // -1..1 -> 0..1
                var alignReward = alignBonus * (1f / MaxStep) * 0.2f;
                totalReward += alignReward;
                
                // MAX 0.2f

                // Yavaşlamak için
                var speed = new Vector2(localVel.x, localVel.z).magnitude;
                var speedRewardRaw = (0.5f - Mathf.Min(speed, 0.5f));
                var speedReward = speedRewardRaw * (1f / MaxStep) * 0.2f;
                totalReward += speedReward;
                // MAX 0.1f
            }
            return totalReward;
            // MAX 0.3f
        }
        
        private float ForwardLineReward()
        {
            var posDiff = transform.localPosition.x - _targetTransform.localPosition.x;
            var posRawReward = 0.05f - (Mathf.Min(Mathf.Abs(posDiff), 0.05f));
            var posReward = posRawReward * (1f / MaxStep);
            
            var alignDot = Vector3.Dot(transform.forward, _targetTransform.forward);
            var alignRawReward = Mathf.Abs(alignDot) * 0.05f;
            var alignReward = alignRawReward * (1f / MaxStep);
            return posReward + alignReward;
        }

         private float MoveBackReward() 
         { 
            var headingDot = Vector3.Dot(transform.forward, (_targetTransform.position - transform.position).normalized);
            //var headingNormalized = (headingDot - 1f) / -2f; // 0 to 1
            var headingNormalized = headingDot * -1f;
            var rew = headingNormalized * 1f / MaxStep;
            return rew;
         }
        
        private void RewardPhase1()
        {
            var insideCorners = GetCornersInside();
            if (IsParked(insideRatioThreshold:0.75f))
            {
                SetReward(4f);
                reward = 4f;
                EndEpisode();
                return;
            }
            else
            {
                //if (insideCorners > _previousInsideCorners)
                //{
                    AddReward((insideCorners - _previousInsideCorners) * 0.2f);
                    reward += (insideCorners - _previousInsideCorners) * 0.2f;
                    _previousInsideCorners = insideCorners;
                //}
            }
            
            if(transform.localPosition.x > 0.9f || transform.localPosition.x < -0.9f || 
               transform.localPosition.z > 0.9f || transform.localPosition.z < -0.9f)
            {
                SetReward(-1f);
                reward = -1f;
                EndEpisode();
                return;
            }
            
            
            var distanceToTarget = Vector3.Distance(transform.localPosition, _targetTransform.localPosition);

            if (_prevDistanceToTarget > distanceToTarget)
            {
                AddReward((_prevDistanceToTarget - distanceToTarget) * 0.05f);
                reward += (_prevDistanceToTarget - distanceToTarget) * 0.05f;
                _prevDistanceToTarget = distanceToTarget;
            }
            
            var headingDot = Vector3.Dot(transform.forward, _targetTransform.forward);
            var localVel = transform.InverseTransformDirection(_rigidbody.linearVelocity);
            
            if (distanceToTarget < 0.2f)
            {
                // Yön hizalığına göre bonus
                var alignBonus = Mathf.Abs(headingDot); // -1..1 -> 0..1
                var alignReward = alignBonus * (1f / MaxStep) * 0.2f; 
                AddReward(alignReward);
                reward += alignReward;

                // Yavaşlamak için
                var speed = new Vector2(localVel.x, localVel.z).magnitude;
                var speedRewardRaw = (0.5f - Mathf.Min(speed, 0.5f));
                var speedReward = speedRewardRaw * (1f / MaxStep) * 0.2f;
                AddReward(speedReward);
                reward += speedReward;
            }
            
            AddReward(-0.1f/MaxStep);
            reward += -0.1f/MaxStep;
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