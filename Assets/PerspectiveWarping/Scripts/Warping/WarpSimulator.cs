using UnityEngine;

namespace PerspectiveWarping.Warping
{
    [RequireComponent(typeof(Camera))]
    public class WarpSimulator : MonoBehaviour
    {
        [Header("Gereksinimler")]
        public Material warpMaterial; // Yukaridaki Shader'i iceren materyal
        
        [Header("Python'dan Gelen Homografi Matrisi (homography.json)")]
        [Tooltip("JSON icindeki 3x3 H matrisinin degerlerini sirayla buraya girin")]
        public float[] hMatrixValues = new float[9]
        {
            2.0806887318742375f, 1.3758788551312524f, -910.8655429952438f, 
            0.0f, 6.616651122017727f, -688.1317166898436f,
            -9.844745407714644e-06f, 0.0034139466096988727f, 1.0f
        }; 

        [Header("Sonuc")]
        public RenderTexture outputTexture; // Croplanmamis, genisletilmis tam goruntu

        private Camera sourceCamera;

        private void Start()
        {
            sourceCamera = GetComponent<Camera>();
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dest)
        {
            if (warpMaterial == null || hMatrixValues.Length != 9)
            {
                Graphics.Blit(src, dest);
                return;
            }

            int w = src.width;
            int h = src.height;

            // // 1. Python'daki H matrisini olustur
            // float[,] H = new float[3, 3];
            // H[0, 0] = hMatrixValues[0]; H[0, 1] = hMatrixValues[1]; H[0, 2] = hMatrixValues[2];
            // H[1, 0] = hMatrixValues[3]; H[1, 1] = hMatrixValues[4]; H[1, 2] = hMatrixValues[5];
            // H[2, 0] = hMatrixValues[6]; H[2, 1] = hMatrixValues[7]; H[2, 2] = hMatrixValues[8];
            //
            
            float[,] H = CalculateHomographyFromCamera();

            // 2. Orijinal cercevenin koseleri (corners_in) 
            Vector2[] corners_in = new Vector2[] {
                new Vector2(0, 0),
                new Vector2(w, 0),
                new Vector2(w, h),
                new Vector2(0, h)
            };

            // 3. Yeni sinirlari (Bounding Box) bul 
            float x_min = float.MaxValue, y_min = float.MaxValue;
            float x_max = float.MinValue, y_max = float.MinValue;

            foreach (var c in corners_in)
            {
                float w_out = H[2, 0] * c.x + H[2, 1] * c.y + H[2, 2];
                float px = (H[0, 0] * c.x + H[0, 1] * c.y + H[0, 2]) / w_out;
                float py = (H[1, 0] * c.x + H[1, 1] * c.y + H[1, 2]) / w_out;

                if (px < x_min) x_min = px;
                if (py < y_min) y_min = py;
                if (px > x_max) x_max = px;
                if (py > y_max) y_max = py;
            }

            x_min -= 0.5f; y_min -= 0.5f; 
            x_max += 0.5f; y_max += 0.5f;

            float tx = -x_min; 
            float ty = -y_min;

            // 4. Translation ile H matrisini birlestir (full_h) 
            float[,] full_H = new float[3, 3];
            full_H[0, 0] = H[0, 0] + tx * H[2, 0];
            full_H[0, 1] = H[0, 1] + tx * H[2, 1];
            full_H[0, 2] = H[0, 2] + tx * H[2, 2];
            full_H[1, 0] = H[1, 0] + ty * H[2, 0];
            full_H[1, 1] = H[1, 1] + ty * H[2, 1];
            full_H[1, 2] = H[1, 2] + ty * H[2, 2];
            full_H[2, 0] = H[2, 0];
            full_H[2, 1] = H[2, 1];
            full_H[2, 2] = H[2, 2];

            // 5. Yeni cikti boyutlari 
            int new_w = Mathf.RoundToInt(x_max - x_min);
            int new_h = Mathf.RoundToInt(y_max - y_min);

            // Memory Crash onlemi 
            if (new_w > 10000 || new_h > 10000) {
                Debug.LogWarning("WARNING! Warp size is too large (Do not apply horizon)");
                Graphics.Blit(src, dest);
                return;
            }

            // 6. Shader icin matrisin TERSINI (Inverse) al
            float det = full_H[0,0] * (full_H[1,1] * full_H[2,2] - full_H[2,1] * full_H[1,2]) -
                        full_H[0,1] * (full_H[1,0] * full_H[2,2] - full_H[1,2] * full_H[2,0]) +
                        full_H[0,2] * (full_H[1,0] * full_H[2,1] - full_H[1,1] * full_H[2,0]);

            float invDet = 1.0f / det;
            float[,] invH = new float[3, 3];
            invH[0, 0] = (full_H[1, 1] * full_H[2, 2] - full_H[2, 1] * full_H[1, 2]) * invDet;
            invH[0, 1] = (full_H[0, 2] * full_H[2, 1] - full_H[0, 1] * full_H[2, 2]) * invDet;
            invH[0, 2] = (full_H[0, 1] * full_H[1, 2] - full_H[0, 2] * full_H[1, 1]) * invDet;
            invH[1, 0] = (full_H[1, 2] * full_H[2, 0] - full_H[1, 0] * full_H[2, 2]) * invDet;
            invH[1, 1] = (full_H[0, 0] * full_H[2, 2] - full_H[0, 2] * full_H[2, 0]) * invDet;
            invH[1, 2] = (full_H[1, 0] * full_H[0, 2] - full_H[0, 0] * full_H[1, 2]) * invDet;
            invH[2, 0] = (full_H[1, 0] * full_H[2, 1] - full_H[2, 0] * full_H[1, 1]) * invDet;
            invH[2, 1] = (full_H[2, 0] * full_H[0, 1] - full_H[0, 0] * full_H[2, 1]) * invDet;
            invH[2, 2] = (full_H[0, 0] * full_H[1, 1] - full_H[1, 0] * full_H[0, 1]) * invDet;

            Matrix4x4 shaderMatrix = new Matrix4x4();
            shaderMatrix.m00 = invH[0, 0]; shaderMatrix.m01 = invH[0, 1]; shaderMatrix.m02 = invH[0, 2];
            shaderMatrix.m10 = invH[1, 0]; shaderMatrix.m11 = invH[1, 1]; shaderMatrix.m12 = invH[1, 2];
            shaderMatrix.m20 = invH[2, 0]; shaderMatrix.m21 = invH[2, 1]; shaderMatrix.m22 = invH[2, 2];

            // 7. Verileri Shader'a Gonder
            warpMaterial.SetMatrix("_InverseH", shaderMatrix);
            warpMaterial.SetVector("_SrcSize", new Vector2(w, h));
            warpMaterial.SetVector("_DstSize", new Vector2(new_w, new_h));

            // Dinamik boyutlandirma: Hesaplanan genislik ve yukseklikte RenderTexture olustur
            if (outputTexture == null || outputTexture.width != new_w || outputTexture.height != new_h)
            {
                if (outputTexture != null) outputTexture.Release();
                outputTexture = new RenderTexture(new_w, new_h, 0);
            }

            // Renderla
            Graphics.Blit(src, outputTexture, warpMaterial);
            
            // Goruntuyu ayni zamanda ekrana (Game Window) yansit
            Graphics.Blit(outputTexture, dest);
        }
        
        private float[,] CalculateHomographyFromCamera()
        {
            int w = sourceCamera.pixelWidth;
            int h = sourceCamera.pixelHeight;

            // 1. K Matrisini (Intrinsic Parameters) Olustur
            float cx = w / 2f;
            float cy = h / 2f;
            // FOV degerini radyana cevirip odak uzakligini (focal length) buluyoruz
            float fovRad = sourceCamera.fieldOfView * Mathf.Deg2Rad;
            float fy = (h / 2f) / Mathf.Tan(fovRad / 2f);
            float fx = fy; // Piksellerin kare oldugunu varsayiyoruz

            Matrix4x4 K = new Matrix4x4();
            K.SetRow(0, new Vector4(fx, 0, cx, 0));
            K.SetRow(1, new Vector4(0, fy, cy, 0));
            K.SetRow(2, new Vector4(0, 0, 1, 0));
            K.SetRow(3, new Vector4(0, 0, 0, 1));

            Matrix4x4 K_inv = K.inverse;

            // 2. R Matrisini (Rotation) Olustur
            float currentPitch = sourceCamera.transform.eulerAngles.x;
    
            // Kamerayi ufka degil, kusbakisi (90 derece) yere bakacak sekilde ceviriyoruz.
            float targetPitch = 90f;
            float relativePitch = targetPitch - currentPitch;

            // Not: Eger goruntu bu sefer dogru yonde bukulup ancak asiri/az bukuluyorsa,
            // Unity'nin sol-elli koordinat sistemi ile OpenCV'nin sag-elli sistemi arasindaki 
            // farkliliktan dolayi bu aciyi eksi yapman gerekebilir: -(targetPitch - currentPitch)
            Quaternion relativeRot = Quaternion.Euler(relativePitch, 0, 0); 
            Matrix4x4 R = Matrix4x4.Rotate(relativeRot);

            // 3. Formulu uygula: H = K * R * K_inv
            Matrix4x4 H_4x4 = K * R * K_inv;

            // 4. Unity'nin 4x4 matrisini, OpenCV'nin istedigi 3x3 formatina cevir
            float[,] H = new float[3, 3];
            H[0, 0] = H_4x4.m00; H[0, 1] = H_4x4.m01; H[0, 2] = H_4x4.m02;
            H[1, 0] = H_4x4.m10; H[1, 1] = H_4x4.m11; H[1, 2] = H_4x4.m12;
            H[2, 0] = H_4x4.m20; H[2, 1] = H_4x4.m21; H[2, 2] = H_4x4.m22;

            return H;
        }
    }
}