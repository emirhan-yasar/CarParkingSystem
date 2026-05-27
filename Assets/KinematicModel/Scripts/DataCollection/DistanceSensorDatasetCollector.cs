using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using KinematicModel.CarControl;
using UnityEngine;

namespace KinematicModel.DataCollection
{
    public class DistanceSensorDatasetCollector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SensingController sensingController;
        [SerializeField] private Transform[] obstacles = new Transform[4];

        [Header("Output")]
        [SerializeField] private string outputFolderName = "AITrainingData";
        [SerializeField] private string fileNamePrefix = "distance_sensor_dataset";
        [SerializeField] private bool startOnPlay = false;

        [Header("Performance")]
        [Tooltip("0 yaparsan tek frame içinde bitirmeye çalışır ama Unity donabilir.")]
        [SerializeField] private int yieldEverySamples = 5000;

        [Tooltip("Aynı pozisyondan kaç kez örnek alınsın. Sensör noise varsa faydalı.")]
        [SerializeField] private int samplesPerPose = 1;

        [Header("Plane Settings")]
        [Tooltip("True ise dataset'teki y değeri Unity Z ekseni olur. Araç zeminde gidiyorsa genelde true kalmalı.")]
        [SerializeField] private bool useXZPlane = true;

        [SerializeField] private bool keepOriginalHeight = true;
        [SerializeField] private float fixedHeight = 0f;

        [Header("Car Sampling Area")]
        [SerializeField] private Vector2 areaMin = new Vector2(-2f, -2f);
        [SerializeField] private Vector2 areaMax = new Vector2(2f, 2f);

        [SerializeField] private float gridStepMeters = 0.10f;
        [SerializeField] private float yawStepDegrees = 15f;

        [Header("Obstacle Layouts")]
        [SerializeField] private bool includeNoObstacleLayout = true;
        [SerializeField] private int randomObstacleLayoutCount = 100;

        [SerializeField, Range(0, 4)] private int minActiveObstacleCount = 1;
        [SerializeField, Range(0, 4)] private int maxActiveObstacleCount = 4;

        [SerializeField] private Vector2 obstacleAreaMin = new Vector2(-1.8f, -1.8f);
        [SerializeField] private Vector2 obstacleAreaMax = new Vector2(1.8f, 1.8f);

        [SerializeField] private float minObstacleDistanceFromEachOther = 0.35f;
        [SerializeField] private float minCarDistanceFromObstacle = 0.30f;

        [SerializeField] private int randomSeed = 12345;

        private Coroutine collectionCoroutine;
        private bool stopRequested;

        private Vector3 originalCarPosition;
        private Quaternion originalCarRotation;

        private long sampleId;
        private long poseId;

        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        private void Reset()
        {
            sensingController = GetComponent<SensingController>();
        }

        private void Start()
        {
            if (startOnPlay)
                StartCollection();
        }

        [ContextMenu("Start Data Collection")]
        public void StartCollection()
        {
            if (collectionCoroutine != null)
                return;

            if (sensingController == null)
            {
                Debug.LogError("[DatasetCollector] SensingController missing.");
                return;
            }

            if (obstacles == null || obstacles.Length != 4)
            {
                Debug.LogError("[DatasetCollector] Exactly 4 obstacle transforms are expected.");
                return;
            }

            stopRequested = false;
            collectionCoroutine = StartCoroutine(CollectDataCoroutine());
        }

        [ContextMenu("Stop Data Collection")]
        public void StopCollection()
        {
            stopRequested = true;
        }

        private IEnumerator CollectDataCoroutine()
        {
            // SensingController Start() içinde kendi _transform değişkenini hazırlıyor.
            // Bu yüzden bir frame beklemek güvenli.
            yield return null;

            originalCarPosition = transform.position;
            originalCarRotation = transform.rotation;

            sampleId = 0;
            poseId = 0;

            string folderPath = Path.Combine(Application.persistentDataPath, outputFolderName);
            Directory.CreateDirectory(folderPath);

            string fileName = $"{fileNamePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            string filePath = Path.Combine(folderPath, fileName);

            Debug.Log($"[DatasetCollector] Writing dataset to:\n{filePath}");

            using StreamWriter writer = new StreamWriter(filePath, false, Encoding.UTF8);

            WriteHeader(writer);

            int layoutId = 0;

            if (includeNoObstacleLayout)
            {
                SetAllObstaclesActive(false);
                Physics.SyncTransforms();

                yield return CollectCurrentLayout(writer, layoutId);
                layoutId++;
            }

            System.Random rng = new System.Random(randomSeed);

            for (int i = 0; i < randomObstacleLayoutCount; i++)
            {
                if (stopRequested)
                    break;

                GenerateRandomObstacleLayout(rng);
                Physics.SyncTransforms();

                yield return CollectCurrentLayout(writer, layoutId);
                layoutId++;
            }

            writer.Flush();

            RestoreOriginalPose();

            collectionCoroutine = null;

            Debug.Log($"[DatasetCollector] Finished. Samples: {sampleId}");
            Debug.Log($"[DatasetCollector] File saved at:\n{filePath}");
        }

        private IEnumerator CollectCurrentLayout(StreamWriter writer, int layoutId)
        {
            for (float x = areaMin.x; x <= areaMax.x + 0.0001f; x += gridStepMeters)
            {
                for (float y = areaMin.y; y <= areaMax.y + 0.0001f; y += gridStepMeters)
                {
                    if (stopRequested)
                        yield break;

                    if (IsCarTooCloseToAnyObstacle(x, y))
                        continue;

                    for (float yaw = -180f; yaw < 180f; yaw += yawStepDegrees)
                    {
                        if (stopRequested)
                            yield break;

                        SetCarPose(x, y, yaw);

                        // En önemli hızlandırma burada.
                        // FixedUpdate beklemiyoruz.
                        Physics.SyncTransforms();

                        for (int s = 0; s < samplesPerPose; s++)
                        {
                            WriteSample(writer, layoutId, s);
                            sampleId++;

                            if (yieldEverySamples > 0 && sampleId % yieldEverySamples == 0)
                            {
                                writer.Flush();
                                yield return null;
                            }
                        }

                        poseId++;
                    }
                }
            }
        }

        private void SetCarPose(float x, float y, float yawDegrees)
        {
            if (useXZPlane)
            {
                float height = keepOriginalHeight ? originalCarPosition.y : fixedHeight;

                transform.position = new Vector3(x, height, y);
                transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            }
            else
            {
                float z = keepOriginalHeight ? originalCarPosition.z : fixedHeight;

                transform.position = new Vector3(x, y, z);
                transform.rotation = Quaternion.Euler(0f, 0f, yawDegrees);
            }
        }

        private void GenerateRandomObstacleLayout(System.Random rng)
        {
            SetAllObstaclesActive(false);

            int activeCount = rng.Next(minActiveObstacleCount, maxActiveObstacleCount + 1);
            activeCount = Mathf.Clamp(activeCount, 0, obstacles.Length);

            int[] indices = new int[obstacles.Length];

            for (int i = 0; i < indices.Length; i++)
                indices[i] = i;

            Shuffle(indices, rng);

            for (int i = 0; i < activeCount; i++)
            {
                int obstacleIndex = indices[i];
                Transform obstacle = obstacles[obstacleIndex];

                if (obstacle == null)
                    continue;

                bool placed = false;

                for (int attempt = 0; attempt < 100; attempt++)
                {
                    float x = RandomRange(rng, obstacleAreaMin.x, obstacleAreaMax.x);
                    float y = RandomRange(rng, obstacleAreaMin.y, obstacleAreaMax.y);

                    if (!IsObstaclePositionValid(x, y, obstacleIndex))
                        continue;

                    float yaw = RandomRange(rng, -180f, 180f);

                    SetObstaclePose(obstacle, x, y, yaw);
                    obstacle.gameObject.SetActive(true);

                    placed = true;
                    break;
                }

                if (!placed)
                    obstacle.gameObject.SetActive(false);
            }
        }

        private bool IsObstaclePositionValid(float x, float y, int currentObstacleIndex)
        {
            Vector2 currentPos = new Vector2(x, y);

            for (int i = 0; i < obstacles.Length; i++)
            {
                if (i == currentObstacleIndex)
                    continue;

                Transform other = obstacles[i];

                if (other == null || !other.gameObject.activeSelf)
                    continue;

                Vector2 otherPos = GetPlanePosition(other.position);

                if (Vector2.Distance(currentPos, otherPos) < minObstacleDistanceFromEachOther)
                    return false;
            }

            return true;
        }

        private void SetObstaclePose(Transform obstacle, float x, float y, float yawDegrees)
        {
            Vector3 oldPos = obstacle.position;

            if (useXZPlane)
            {
                obstacle.position = new Vector3(x, oldPos.y, y);
                obstacle.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            }
            else
            {
                obstacle.position = new Vector3(x, y, oldPos.z);
                obstacle.rotation = Quaternion.Euler(0f, 0f, yawDegrees);
            }
        }

        private bool IsCarTooCloseToAnyObstacle(float carX, float carY)
        {
            if (minCarDistanceFromObstacle <= 0f)
                return false;

            Vector2 carPos = new Vector2(carX, carY);

            for (int i = 0; i < obstacles.Length; i++)
            {
                Transform obstacle = obstacles[i];

                if (obstacle == null || !obstacle.gameObject.activeSelf)
                    continue;

                Vector2 obstaclePos = GetPlanePosition(obstacle.position);

                if (Vector2.Distance(carPos, obstaclePos) < minCarDistanceFromObstacle)
                    return true;
            }

            return false;
        }

        private void SetAllObstaclesActive(bool active)
        {
            for (int i = 0; i < obstacles.Length; i++)
            {
                if (obstacles[i] != null)
                    obstacles[i].gameObject.SetActive(active);
            }
        }

        private void WriteHeader(StreamWriter writer)
        {
            StringBuilder sb = new StringBuilder();

            sb.Append("sample_id,");
            sb.Append("layout_id,");
            sb.Append("pose_id,");
            sb.Append("sample_repeat_id,");

            sb.Append("d1,");
            sb.Append("d2,");
            sb.Append("d3,");
            sb.Append("d4,");
            sb.Append("d5,");
            sb.Append("d6,");

            sb.Append("label_x,");
            sb.Append("label_y,");
            sb.Append("label_x_norm,");
            sb.Append("label_y_norm,");
            sb.Append("yaw_deg,");
            sb.Append("yaw_sin,");
            sb.Append("yaw_cos,");

            sb.Append("car_world_x,");
            sb.Append("car_world_y,");
            sb.Append("car_world_z,");

            sb.Append("active_obstacle_count,");

            for (int i = 0; i < 4; i++)
            {
                sb.Append($"obs{i + 1}_active,");
                sb.Append($"obs{i + 1}_x,");
                sb.Append($"obs{i + 1}_y,");
                sb.Append($"obs{i + 1}_yaw_deg");

                if (i < 3)
                    sb.Append(",");
            }

            writer.WriteLine(sb.ToString());
        }

        private void WriteSample(StreamWriter writer, int layoutId, int sampleRepeatId)
        {
            // Her property çağrısı direkt raycast yapıyor.
            // Bu yüzden her değeri sadece 1 kere okuyup değişkende tutuyoruz.
            float d1 = sensingController.D1;
            float d2 = sensingController.D2;
            float d3 = sensingController.D3;
            float d4 = sensingController.D4;
            float d5 = sensingController.D5;
            float d6 = sensingController.D6;

            Vector2 planePosition = GetPlanePosition(transform.position);

            float labelX = planePosition.x;
            float labelY = planePosition.y;

            float labelXNorm = Mathf.InverseLerp(areaMin.x, areaMax.x, labelX);
            float labelYNorm = Mathf.InverseLerp(areaMin.y, areaMax.y, labelY);

            float yawDeg = GetYawDegrees(transform);
            float yawRad = yawDeg * Mathf.Deg2Rad;

            float yawSin = Mathf.Sin(yawRad);
            float yawCos = Mathf.Cos(yawRad);

            int activeObstacleCount = GetActiveObstacleCount();

            StringBuilder sb = new StringBuilder();

            Append(sb, sampleId);
            Append(sb, layoutId);
            Append(sb, poseId);
            Append(sb, sampleRepeatId);

            Append(sb, d1);
            Append(sb, d2);
            Append(sb, d3);
            Append(sb, d4);
            Append(sb, d5);
            Append(sb, d6);

            Append(sb, labelX);
            Append(sb, labelY);
            Append(sb, labelXNorm);
            Append(sb, labelYNorm);
            Append(sb, yawDeg);
            Append(sb, yawSin);
            Append(sb, yawCos);

            Append(sb, transform.position.x);
            Append(sb, transform.position.y);
            Append(sb, transform.position.z);

            Append(sb, activeObstacleCount);

            for (int i = 0; i < 4; i++)
            {
                Transform obstacle = obstacles[i];

                bool active = obstacle != null && obstacle.gameObject.activeSelf;

                float ox = 0f;
                float oy = 0f;
                float obstacleYaw = 0f;

                if (active)
                {
                    Vector2 obstaclePlanePos = GetPlanePosition(obstacle.position);

                    ox = obstaclePlanePos.x;
                    oy = obstaclePlanePos.y;
                    obstacleYaw = GetYawDegrees(obstacle);
                }

                Append(sb, active ? 1 : 0);
                Append(sb, ox);
                Append(sb, oy);

                if (i == 3)
                    sb.Append(ToStr(obstacleYaw));
                else
                    Append(sb, obstacleYaw);
            }

            writer.WriteLine(sb.ToString());
        }

        private Vector2 GetPlanePosition(Vector3 worldPosition)
        {
            if (useXZPlane)
                return new Vector2(worldPosition.x, worldPosition.z);

            return new Vector2(worldPosition.x, worldPosition.y);
        }

        private float GetYawDegrees(Transform target)
        {
            float rawYaw = useXZPlane ? target.eulerAngles.y : target.eulerAngles.z;
            return Mathf.DeltaAngle(0f, rawYaw);
        }

        private int GetActiveObstacleCount()
        {
            int count = 0;

            for (int i = 0; i < obstacles.Length; i++)
            {
                if (obstacles[i] != null && obstacles[i].gameObject.activeSelf)
                    count++;
            }

            return count;
        }

        private void RestoreOriginalPose()
        {
            transform.position = originalCarPosition;
            transform.rotation = originalCarRotation;

            Physics.SyncTransforms();
        }

        private static void Append(StringBuilder sb, int value)
        {
            sb.Append(value);
            sb.Append(",");
        }

        private static void Append(StringBuilder sb, long value)
        {
            sb.Append(value);
            sb.Append(",");
        }

        private static void Append(StringBuilder sb, float value)
        {
            sb.Append(ToStr(value));
            sb.Append(",");
        }

        private static string ToStr(float value)
        {
            return value.ToString("G9", Culture);
        }

        private static float RandomRange(System.Random rng, float min, float max)
        {
            return (float)(min + rng.NextDouble() * (max - min));
        }

        private static void Shuffle(int[] array, System.Random rng)
        {
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);

                int temp = array[i];
                array[i] = array[j];
                array[j] = temp;
            }
        }

        private void OnValidate()
        {
            if (obstacles == null || obstacles.Length != 4)
                Array.Resize(ref obstacles, 4);

            gridStepMeters = Mathf.Max(0.01f, gridStepMeters);
            yawStepDegrees = Mathf.Max(1f, yawStepDegrees);
            samplesPerPose = Mathf.Max(1, samplesPerPose);
            yieldEverySamples = Mathf.Max(0, yieldEverySamples);

            minActiveObstacleCount = Mathf.Clamp(minActiveObstacleCount, 0, 4);
            maxActiveObstacleCount = Mathf.Clamp(maxActiveObstacleCount, 0, 4);

            if (maxActiveObstacleCount < minActiveObstacleCount)
                maxActiveObstacleCount = minActiveObstacleCount;
        }
    }
}