using UnityEngine;

public class SimpleTestCar : MonoBehaviour
{
    public float speed = 10f;
    public float turnSpeed = 100f;
    private Rigidbody rb;
    private Transform targetTransform;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (EnvironmentController.Instance != null) targetTransform = EnvironmentController.Instance.targetSpot;
    }

    void FixedUpdate()
    {
        float move = Input.GetAxis("Vertical"); 
        float turn = Input.GetAxis("Horizontal");
        if (rb != null)
        {
            Vector3 newVelocity = transform.forward * move * speed;
            newVelocity.y = rb.linearVelocity.y; 
            rb.linearVelocity = newVelocity;
            Vector3 rotation = Vector3.up * turn * turnSpeed * Time.fixedDeltaTime;
            rb.MoveRotation(rb.rotation * Quaternion.Euler(rotation));
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            CheckSuccessAndReport();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.name != "Ground" && collision.gameObject.name != "Plane")
        {
            Debug.Log("Crashed into " + collision.gameObject.name);
            ReportResult("Crash");
        }
    }

    private void CheckSuccessAndReport()
    {
        if (targetTransform == null) return;

        float distError = Vector3.Distance(transform.position, targetTransform.position);
        float angleError = Vector3.Angle(transform.forward, targetTransform.forward);

        // Standard: 5cm distance, 5 degrees angle
        bool isSuccess = (distError < 0.05f && angleError < 5.0f);

        if (isSuccess)
        {
            ReportResult("Success");
        }
        else
        {
            // FIX: If you press space but failed to park, we count it as "Timeout" (Not parked in time)
            // This forces the test to continue instead of getting stuck.
            Debug.Log($"Forced End. Failed to align. Dist: {distError:F2}, Ang: {angleError:F2}");
            ReportResult("Timeout"); 
        }
    }

    private void ReportResult(string outcome)
    {
        if (targetTransform == null) return;

        float distError = Vector3.Distance(transform.position, targetTransform.position);
        float angleError = Vector3.Angle(transform.forward, targetTransform.forward);

        if (EnvironmentController.Instance != null)
        {
            EnvironmentController.Instance.EndTrialAndLog(outcome, distError, angleError);
        }
    }
}