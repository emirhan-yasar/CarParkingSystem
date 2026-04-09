using TMPro;
using UnityEngine;

namespace KinematicModel.Utilities
{
    public class FPSCounter : MonoBehaviour
    {
        [SerializeField] private TMP_Text counterText;

        private float _seconds;
        private int _frames;

        private void Update()
        {
            _seconds += Time.unscaledDeltaTime;
            _frames++;
            if (_seconds < 1)
                return;
            
            counterText.text = $"FPS: {(_frames / _seconds):F1}";
            _seconds = 0;
            _frames = 0;
        }
    }
}