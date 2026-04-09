using UnityEngine;

namespace PerspectiveWarping.Warping
{
    [RequireComponent(typeof(Camera))]
    public class CameraHomographyProvider : MonoBehaviour, IHomographyProvider
    {
        private Camera _sourceCamera;

        private void Awake()
        {
            _sourceCamera = GetComponent<Camera>();
        }

        public float[,] GetHomographyMatrix(int width, int height)
        {
            float cx = width / 2f;
            float cy = height / 2f;
            
            float fovRad = _sourceCamera.fieldOfView * Mathf.Deg2Rad;
            float fy = (height / 2f) / Mathf.Tan(fovRad / 2f);
            float fx = fy; 

            Matrix4x4 K = new Matrix4x4();
            K.SetRow(0, new Vector4(fx, 0, cx, 0));
            K.SetRow(1, new Vector4(0, fy, cy, 0));
            K.SetRow(2, new Vector4(0, 0, 1, 0));
            K.SetRow(3, new Vector4(0, 0, 0, 1));

            Matrix4x4 K_inv = K.inverse;

            float currentPitch = _sourceCamera.transform.eulerAngles.x;
            float targetPitch = 90f;
            float relativePitch = targetPitch - currentPitch;

            Quaternion relativeRot = Quaternion.Euler(relativePitch, 0, 0);
            Matrix4x4 R = Matrix4x4.Rotate(relativeRot);

            Matrix4x4 H_4x4 = K * R * K_inv;

            return new float[3, 3] {
                { H_4x4.m00, H_4x4.m01, H_4x4.m02 },
                { H_4x4.m10, H_4x4.m11, H_4x4.m12 },
                { H_4x4.m20, H_4x4.m21, H_4x4.m22 }
            };
        }
    }
}