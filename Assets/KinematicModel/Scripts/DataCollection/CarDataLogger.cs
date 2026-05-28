using System.Collections;
using System.Text;
using System.IO;
using System.Globalization;
using UnityEngine;
using KinematicModel.CarControl;

namespace KinematicModel.DataCollection
{
    public class CarDataLogger : MonoBehaviour
    {
        private KinematicCarController _carController;
        private StringBuilder _csvData;
        private bool _isLogging = false;
        private float _startTime;
        private Vector3 _startPosition;
        private Vector3 _startForward;
        private IEnumerator Start()
        {
            _carController = GetComponent<KinematicCarController>();
            _csvData = new StringBuilder();
            _csvData.AppendLine("Time,Position"); 
        
            _startPosition = transform.position;
            _startForward = transform.forward;
            _startTime = Time.time;

            _isLogging = true;
            Debug.Log("Test Başladı, veri toplanıyor...");

        
            _carController.motorInput = 1f;
            yield return new WaitForSeconds(3);
            _carController.motorInput = 0f;
            yield return new WaitForSeconds(3);
            _carController.motorInput = -1f;
            yield return new WaitForSeconds(3);
            _carController.motorInput = 0f;
            yield return new WaitForSeconds(3);
            
            _carController.motorInput = 1f;
            yield return new WaitForSeconds(3);
            _carController.motorInput = -1f;
            yield return new WaitForSeconds(3.5f);
            _carController.motorInput = 0f;
            yield return new WaitForSeconds(3);
            
            
            _isLogging = false;
            _carController.motorInput = 0f;
            ExportToCSV();
        }
        
        private void LateUpdate()
        {
            if (_isLogging)
            {
                float currentTime = Time.time - _startTime;
            
                Vector3 displacement = transform.position - _startPosition;
                float localZPosition = Vector3.Dot(displacement, _startForward);
                _csvData.AppendLine($"{currentTime.ToString("F4", CultureInfo.InvariantCulture)},{localZPosition.ToString("F4", CultureInfo.InvariantCulture)}");
            }
        }

        private void ExportToCSV()
        {
            // Dosyayı Unity projenin "Assets" klasörü seviyesine kaydeder
            string filePath = Application.dataPath + "/SimulationPositionData.csv";
        
            File.WriteAllText(filePath, _csvData.ToString());
        
            Debug.Log($"<color=green>Test Bitti! Veri başarıyla Excel (CSV) formatında dışa aktarıldı.</color>\nDosya Yolu: {filePath}");
        
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}