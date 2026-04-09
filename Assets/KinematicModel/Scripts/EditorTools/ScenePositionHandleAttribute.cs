using UnityEngine;

namespace RootedSurvival.EditorTools
{
    /// Bu sınıf BUILD'de de bulunmalı (UnityEditor referansı yok!)
    [System.AttributeUsage(System.AttributeTargets.Field)]
    public class ScenePositionHandleAttribute : PropertyAttribute
    {
        public readonly Space space;
        public float size = 1f;
        public string label = null;

        public ScenePositionHandleAttribute(Space space = Space.Self)
        {
            this.space = space;
        }
    }
}