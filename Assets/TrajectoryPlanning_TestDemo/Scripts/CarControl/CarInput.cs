using TrajectoryPlanning_TestDemo.SensingUnit;
using UnityEngine;

namespace TrajectoryPlanning_TestDemo.CarControl
{
    public class CarInput : MonoBehaviour
    {
        [SerializeField] private CarController carController;
        [SerializeField] private SensingController sensingController;
        private PlayerControls _playerControls;
        private Vector2 _moveInput;

        private void Awake()
        {
            _playerControls = new PlayerControls();
        }
        private void OnEnable()
        {
            _playerControls.Enable();
            _playerControls.Player.Move.performed += ctx => _moveInput = ctx.ReadValue<Vector2>();
            _playerControls.Player.Move.canceled += ctx => _moveInput = Vector2.zero;
            
        }
        private void OnDisable()
        {
            _playerControls.Player.Disable();
        }
        private void Update()
        {
            float steering = _moveInput.x;
            float throttle = _moveInput.y;
            carController.SetInput(throttle, steering, false);
        }
    }
}