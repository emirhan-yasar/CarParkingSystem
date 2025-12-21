using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefaultNamespace
{
    public class FPSCounter : MonoBehaviour
    {
        [SerializeField] private TMP_Text counterText;

        private float _seconds;
        private int _frames;

        private void Start()
        {
            
        }

        private void Update()
        {
            _seconds += Time.unscaledDeltaTime;
            _frames++;
            if (_seconds < 1)
                return;
            
            counterText.text = $"FPS: {(int)(_frames / _seconds)}";
            _seconds = 0;
            _frames = 0;
        }
    }
}