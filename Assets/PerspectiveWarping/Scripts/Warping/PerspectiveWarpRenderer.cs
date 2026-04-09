using UnityEngine;
using UnityEngine.UI;

namespace PerspectiveWarping.Warping
{
    [RequireComponent(typeof(Camera))]
    public class PerspectiveWarpRenderer : MonoBehaviour
    {
        [Header("Gereksinimler")]
        public Material warpMaterial;
        
        [Header("Sonuc")]
        public RenderTexture outputTexture;
        public RawImage displayImage;

        private IHomographyProvider _homographyProvider;

        private void Start()
        {
            // Ayni GameObject uzerindeki IHomographyProvider arayuzunu uygulayan componenti bul.
            _homographyProvider = GetComponent<IHomographyProvider>();
            
            if (_homographyProvider == null)
            {
                Debug.LogError("Bir IHomographyProvider bulunamadi! Lutfen CameraHomographyProvider ekleyin.");
            }
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dest)
        {
            if (warpMaterial == null || _homographyProvider == null)
            {
                Graphics.Blit(src, dest);
                return;
            }

            int w = src.width;
            int h = src.height;

            // 1. Matrisi al (Nereden geldigini umursamiyoruz)
            float[,] H = _homographyProvider.GetHomographyMatrix(w, h);

            // 2. Boyutlari ve oteleme verilerini hesapla
            HomographyUtility.CalculateBoundsAndTranslation(w, h, H, out int mathW, out int mathH, out float tx, out float ty);
            
            // Guvenlik kontrolu
            if (mathW > 10000 || mathH > 10000)
            {
                Debug.LogWarning("WARNING! Warp size is too large (Do not apply horizon)");
                Graphics.Blit(src, dest);
                return;
            }

            // --- YENI: Cozunurluk Olceklendirme ---
            // En-boy oranini (aspect ratio) bul ve yuksekligi 1920 genisligine gore oranla
            var targetOutputWidth = (int)displayImage.rectTransform.rect.width;
            float aspectRatio = (float)mathH / mathW;
            int renderW = targetOutputWidth;
            int renderH = Mathf.RoundToInt(renderW * aspectRatio);
            displayImage.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, renderH);
            // --------------------------------------
            
            // 3. Otelemeyi uygula ve matrisin tersini al
            float[,] fullH = HomographyUtility.ApplyTranslation(H, tx, ty);
            Matrix4x4 shaderMatrix = HomographyUtility.InvertToMatrix4x4(fullH);

            // 4. Shader degerlerini guncelle
            warpMaterial.SetMatrix("_InverseH", shaderMatrix);
            warpMaterial.SetVector("_SrcSize", new Vector2(w, h));
            warpMaterial.SetVector("_DstSize", new Vector2(mathW, mathH));
            
            // 5. RenderTexture boyutlandirmasi
            UpdateOutputTexture(renderW, renderH);

            // 6. Cizimi gerceklestir
            Graphics.Blit(src, outputTexture, warpMaterial);
            displayImage.texture = outputTexture;
            //Graphics.Blit(outputTexture, dest);
        }

        private void UpdateOutputTexture(int width, int height)
        {
            if (outputTexture == null || outputTexture.width != width || outputTexture.height != height)
            {
                if (outputTexture != null) 
                    outputTexture.Release();
                    
                outputTexture = new RenderTexture(width, height, 0);
            }
        }
    }
}