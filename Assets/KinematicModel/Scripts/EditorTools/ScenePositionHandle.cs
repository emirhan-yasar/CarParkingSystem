// File: Assets/Editor/ScenePositionHandle.cs
// Unity 2020+
// Genel kullanım: 
// public class Example : MonoBehaviour
// {
//     [ScenePositionHandle] public Vector3 localPoint;          // Nesnenin local uzayında
//     [ScenePositionHandle(Space.World)] public Vector3 worldPoint; // Dünya uzayında
// }

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RootedSurvival.EditorTools
{
    // [AttributeUsage(AttributeTargets.Field)]
    // public class ScenePositionHandleAttribute : PropertyAttribute
    // {
    //     public readonly Space space;
    //     /// <param name="space">Self: değer TransformPoint ile dünyaya taşınır. World: değer doğrudan dünya koordinatıdır.</param>
    //     public ScenePositionHandleAttribute(Space space = Space.Self)
    //     {
    //         this.space = space;
    //     }
    //
    //     /// İsteğe bağlı: Handle boyutu ve etiketi.
    //     public float size = 1f;
    //     public string label = null;
    // }

    // --- Kayıt Yöneticisi (property'leri sahneye taşıyan global katman) ---
    [InitializeOnLoad]
    internal static class ScenePositionHandleRegistry
    {
        // Tekil bir Vector3 alanını tanımlamak için: target instanceID + propertyPath
        private struct Key : IEquatable<Key>
        {
            public int instanceId;
            public string path;
            public bool Equals(Key other) => instanceId == other.instanceId && path == other.path;
            public override int GetHashCode() => (instanceId, path).GetHashCode();
        }

        private class Tracked
        {
            public UnityEngine.Object target;
            public string path;
            public Space space;
            public float size;
            public string label;
        }

        private static readonly Dictionary<Key, Tracked> _tracked = new Dictionary<Key, Tracked>();

        static ScenePositionHandleRegistry()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;
        }

        public static bool IsTracked(SerializedProperty prop)
        {
            if (prop == null || prop.propertyType != SerializedPropertyType.Vector3) return false;
            var key = new Key { instanceId = prop.serializedObject.targetObject.GetInstanceID(), path = prop.propertyPath };
            return _tracked.ContainsKey(key);
        }

        public static void Track(SerializedProperty prop, ScenePositionHandleAttribute attr)
        {
            if (prop == null || prop.propertyType != SerializedPropertyType.Vector3) return;
            var key = new Key { instanceId = prop.serializedObject.targetObject.GetInstanceID(), path = prop.propertyPath };

            _tracked[key] = new Tracked
            {
                target = prop.serializedObject.targetObject,
                path = prop.propertyPath,
                space = attr.space,
                size = attr.size,
                label = attr.label
            };

            SceneView.RepaintAll();
        }

        public static void Untrack(SerializedProperty prop)
        {
            if (prop == null || prop.propertyType != SerializedPropertyType.Vector3) return;
            var key = new Key { instanceId = prop.serializedObject.targetObject.GetInstanceID(), path = prop.propertyPath };
            if (_tracked.Remove(key))
                SceneView.RepaintAll();
        }

        private static void OnSceneGUI(SceneView view)
        {
            // Seçim değiştikçe otomatik temizleme: (isteğe bağlı, çok agresif değil)
            // İstersen burada sadece Selection içindeki objeleri çizecek şekilde filtreleyebilirsin.
            var toRemove = new List<Key>();

            Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;

            foreach (var kvp in _tracked)
            {
                var key = kvp.Key;
                var t = kvp.Value;

                if (t.target == null)
                {
                    toRemove.Add(key);
                    continue;
                }

                var so = new SerializedObject(t.target);
                var sp = so.FindProperty(t.path);
                if (sp == null || sp.propertyType != SerializedPropertyType.Vector3)
                {
                    toRemove.Add(key);
                    continue;
                }

                var component = t.target as Component;
                Transform ownerTransform = component != null ? component.transform : null;

                Vector3 value = sp.vector3Value;
                Quaternion handleRot = Tools.pivotRotation == PivotRotation.Local && ownerTransform != null
                    ? ownerTransform.rotation
                    : Quaternion.identity;

                // Local mı World mü?
                Vector3 worldPos = value;
                if (t.space == Space.Self && ownerTransform != null)
                    worldPos = ownerTransform.TransformPoint(value);

                EditorGUI.BeginChangeCheck();

                // Küçük bir kap ve etiket (opsiyonel)
                Handles.SphereHandleCap(0, worldPos, Quaternion.identity, HandleUtility.GetHandleSize(worldPos) * 0.075f * t.size, EventType.Repaint);
                if (!string.IsNullOrEmpty(t.label))
                    Handles.Label(worldPos, t.label, EditorStyles.boldLabel);

                // Asıl PositionHandle
                var newWorld = Handles.PositionHandle(worldPos, handleRot);

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(t.target, "Move Vector3 (Scene Handle)");

                    Vector3 newValue = newWorld;
                    if (t.space == Space.Self && ownerTransform != null)
                        newValue = ownerTransform.InverseTransformPoint(newWorld);

                    sp.vector3Value = newValue;
                    so.ApplyModifiedProperties();
                }
            }

            // Geçersiz kayıtları temizle
            foreach (var k in toRemove)
                _tracked.Remove(k);
        }
    }

    // --- Property Drawer: Inspector alanına küçük bir "handle" düğmesi ekler ---
    [CustomPropertyDrawer(typeof(ScenePositionHandleAttribute))]
    public class ScenePositionHandleDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Vector3)
            {
                EditorGUI.HelpBox(position, "[ScenePositionHandle] sadece Vector3 alanlarda kullanılabilir.", MessageType.Warning);
                return;
            }

            // Sol: normal alan
            var fieldRect = position;
            fieldRect.width -= 24f;

            EditorGUI.PropertyField(fieldRect, property, label, true);

            // Sağ: toggle butonu
            var btnRect = new Rect(fieldRect.xMax + 4f, position.y, 20f, position.height);
            bool isOn = ScenePositionHandleRegistry.IsTracked(property);

            var icon = EditorGUIUtility.IconContent("MoveTool");
            var newOn = GUI.Toggle(btnRect, isOn, icon, GUI.skin.button);

            if (newOn != isOn)
            {
                var attr = (ScenePositionHandleAttribute)attribute;
                if (newOn) ScenePositionHandleRegistry.Track(property, attr);
                else ScenePositionHandleRegistry.Untrack(property);
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, true);
        }
    }
}
#endif
