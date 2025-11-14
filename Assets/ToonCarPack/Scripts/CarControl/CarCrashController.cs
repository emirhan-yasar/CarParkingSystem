using UnityEngine;

namespace ToonCarPack.CarControl
{
    [RequireComponent(typeof(Rigidbody))]
    public class CarCrashController : MonoBehaviour
    {
        [SerializeField] private float crashForce = 1000000f;

        private Rigidbody _rigidbody;
        private Vector3 _prevVelocity;
        private Rigidbody[] _rigidbodies;


        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            var force = _rigidbody.mass * (_rigidbody.linearVelocity - _prevVelocity).magnitude / Time.fixedDeltaTime;
            _prevVelocity = _rigidbody.linearVelocity;
            if(force > crashForce)
                CrashCar();
        }
        
        public void CrashCar()
        {
            CreateCollidersAndRigidBodies();
            foreach (var rb in _rigidbodies)
            {
                rb.isKinematic = false;
                rb.transform.parent = null;
            }
            gameObject.SetActive(false);
        }
        
        private void CreateCollidersAndRigidBodies()
        {
            var colliders = GetComponentsInChildren<Collider>();
            var totalVolume = 0f;
            foreach (var col in colliders)
            {
                col.enabled = true;
                var bounds = col.bounds;
                var volume = bounds.size.x * bounds.size.y * bounds.size.z;
                totalVolume += volume;
            }
            
            _rigidbodies = new Rigidbody[colliders.Length];
            for (var i = 0; i < colliders.Length; i++)
            {
                var rb = colliders[i].gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                
                var bounds = colliders[i].bounds;
                var volume = bounds.size.x * bounds.size.y * bounds.size.z;
                var mass = _rigidbody.mass * volume / totalVolume;
                rb.mass = mass;
                rb.linearVelocity = _rigidbody.linearVelocity + rb.linearVelocity;
                rb.angularVelocity = _rigidbody.angularVelocity + rb.angularVelocity;
                _rigidbodies[i] = rb;
            }
        }
    }
}