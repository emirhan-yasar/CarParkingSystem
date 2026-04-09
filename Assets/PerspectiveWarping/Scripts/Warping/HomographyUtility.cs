using UnityEngine;

namespace PerspectiveWarping.Warping
{
    public static class HomographyUtility
    {
        /// <summary>
        /// Verilen boyutlara ve H matrisine gore yeni goruntu sinirlarini ve oteleme (translation) matrisini hesaplar.
        /// </summary>
        public static void CalculateBoundsAndTranslation(int width, int height, float[,] H, out int newWidth, out int newHeight, out float tx, out float ty)
        {
            Vector2[] corners = {
                new Vector2(0, 0),
                new Vector2(width, 0),
                new Vector2(width, height),
                new Vector2(0, height)
            };

            float xMin = float.MaxValue, yMin = float.MaxValue;
            float xMax = float.MinValue, yMax = float.MinValue;

            foreach (var c in corners)
            {
                float wOut = H[2, 0] * c.x + H[2, 1] * c.y + H[2, 2];
                float px = (H[0, 0] * c.x + H[0, 1] * c.y + H[0, 2]) / wOut;
                float py = (H[1, 0] * c.x + H[1, 1] * c.y + H[1, 2]) / wOut;

                if (px < xMin) xMin = px;
                if (py < yMin) yMin = py;
                if (px > xMax) xMax = px;
                if (py > yMax) yMax = py;
            }

            xMin -= 0.5f; yMin -= 0.5f;
            xMax += 0.5f; yMax += 0.5f;

            tx = -xMin;
            ty = -yMin;

            newWidth = Mathf.RoundToInt(xMax - xMin);
            newHeight = Mathf.RoundToInt(yMax - yMin);
        }

        /// <summary>
        /// Oteleme (Translation) degerlerini H matrisine uygular.
        /// </summary>
        public static float[,] ApplyTranslation(float[,] H, float tx, float ty)
        {
            float[,] fullH = new float[3, 3];
            fullH[0, 0] = H[0, 0] + tx * H[2, 0];
            fullH[0, 1] = H[0, 1] + tx * H[2, 1];
            fullH[0, 2] = H[0, 2] + tx * H[2, 2];
            fullH[1, 0] = H[1, 0] + ty * H[2, 0];
            fullH[1, 1] = H[1, 1] + ty * H[2, 1];
            fullH[1, 2] = H[1, 2] + ty * H[2, 2];
            fullH[2, 0] = H[2, 0];
            fullH[2, 1] = H[2, 1];
            fullH[2, 2] = H[2, 2];
            return fullH;
        }

        /// <summary>
        /// 3x3 matrisin tersini alir ve Shader'a gonderilmeye hazir Matrix4x4 formatina cevirir.
        /// </summary>
        public static Matrix4x4 InvertToMatrix4x4(float[,] matrix)
        {
            float det = matrix[0, 0] * (matrix[1, 1] * matrix[2, 2] - matrix[2, 1] * matrix[1, 2]) -
                        matrix[0, 1] * (matrix[1, 0] * matrix[2, 2] - matrix[1, 2] * matrix[2, 0]) +
                        matrix[0, 2] * (matrix[1, 0] * matrix[2, 1] - matrix[1, 1] * matrix[2, 0]);

            float invDet = 1.0f / det;
            
            Matrix4x4 result = new Matrix4x4();
            result.m00 = (matrix[1, 1] * matrix[2, 2] - matrix[2, 1] * matrix[1, 2]) * invDet;
            result.m01 = (matrix[0, 2] * matrix[2, 1] - matrix[0, 1] * matrix[2, 2]) * invDet;
            result.m02 = (matrix[0, 1] * matrix[1, 2] - matrix[0, 2] * matrix[1, 1]) * invDet;
            result.m10 = (matrix[1, 2] * matrix[2, 0] - matrix[1, 0] * matrix[2, 2]) * invDet;
            result.m11 = (matrix[0, 0] * matrix[2, 2] - matrix[0, 2] * matrix[2, 0]) * invDet;
            result.m12 = (matrix[1, 0] * matrix[0, 2] - matrix[0, 0] * matrix[1, 2]) * invDet;
            result.m20 = (matrix[1, 0] * matrix[2, 1] - matrix[2, 0] * matrix[1, 1]) * invDet;
            result.m21 = (matrix[2, 0] * matrix[0, 1] - matrix[0, 0] * matrix[2, 1]) * invDet;
            result.m22 = (matrix[0, 0] * matrix[1, 1] - matrix[1, 0] * matrix[0, 1]) * invDet;
            
            return result;
        }
    }
}