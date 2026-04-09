using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KinematicModel.CarControl
{
    public class CarInput : MonoBehaviour
    {
        private KinematicCarController _kinematicCarController;
        [SerializeField] private float timeToMove = 1;

        private void Awake()
        {
            _kinematicCarController = GetComponent<KinematicCarController>();
        }

        private IEnumerator Start()
        {
            var startPos = transform.position;
            _kinematicCarController.motorInput = 1;
            yield return new WaitForSeconds(timeToMove);
            _kinematicCarController.motorInput = 0;
            yield return new WaitForSeconds(2);
            var endPos = transform.position;

            var distance = Vector3.Distance(startPos, endPos);
            Debug.Log($"Distance: {distance}");
        }

        private void Update()
        {
            
            //ControlCar();
        }

        private void DeterministicMovement()
        {
            
        }

        private void ControlCar()
        {
            if(!_kinematicCarController) return;

            var input = Vector2.zero;
            var keyboard = Keyboard.current;

            if (keyboard.dKey.isPressed)
                input.x = 1;
            else if (keyboard.aKey.isPressed)
                input.x = -1;
            else
                input.x = 0;
            
            if (keyboard.wKey.isPressed)
                input.y = 1;
            else if (keyboard.sKey.isPressed)
                input.y = -1;
            else
                input.y = 0;

            _kinematicCarController.motorInput = input.y;
            _kinematicCarController.steerInput = input.x;
        }
    }
}