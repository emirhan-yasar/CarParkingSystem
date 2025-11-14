using UnityEngine;

namespace ToonCarPack.CarControl
{
    public class CarLightController : MonoBehaviour
    {
        [SerializeField] private Light lightObj;
        [SerializeField] private MeshRenderer lightMesh;
        [SerializeField] private int lightMaterialIndex;

        private Material _lightMaterial;
        private Color _emissionColor;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _lightMaterial = lightMesh.materials[lightMaterialIndex];
            _emissionColor = _lightMaterial.GetColor(EmissionColor);
        }

        public void TurnOn()
        {
            lightObj.gameObject.SetActive(true);
            _lightMaterial.SetColor(EmissionColor, _emissionColor);
        }

        public void TurnOff()
        {
            lightObj.gameObject.SetActive(false);
            _lightMaterial.SetColor(EmissionColor, Color.black);
        }
    }
}