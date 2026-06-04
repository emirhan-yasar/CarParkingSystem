using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.Serialization;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace KinematicOptimizedModel.Environment
{
    public class CarAgent : Agent
    {
        [SerializeField] private int testStepCount = 100;
        [SerializeField] private int stepCount;
        protected override void Awake()
        {
            base.Awake();
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            for (var i = 0; i < 19; i++)
            {
                sensor.AddObservation(0);
            }
        }

        private void Start()
        {
            Academy.Instance.AutomaticSteppingEnabled = false;
            Invoke(nameof(Test), 1f);
        }

        private void Test()
        {
            var stopwatch = Stopwatch.StartNew();
            stopwatch.Start();
            var decisionStopWatch = Stopwatch.StartNew();
            var environmentStepStopWatch = Stopwatch.StartNew();
            for (var i = 0; i < testStepCount; i++)
            {
                decisionStopWatch.Start();
                RequestDecision();
                decisionStopWatch.Stop();
                
                environmentStepStopWatch.Start();
                Academy.Instance.EnvironmentStep();
                environmentStepStopWatch.Stop();
            }
            Debug.Log(StepCount);
            Debug.Log($"Time: {stopwatch.ElapsedMilliseconds} ms");
            Debug.Log($"Decision Time: {decisionStopWatch.ElapsedMilliseconds} ms");
            Debug.Log($"Environment Step Time: {environmentStepStopWatch.ElapsedMilliseconds} ms");
        }

        private void Update()
        {
            stepCount = StepCount;
        }
    }
}