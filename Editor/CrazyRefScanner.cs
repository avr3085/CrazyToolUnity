using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEditor;

namespace CrazyRefTool
{
    /// <summary>
    /// Holds data about a single found reference.
    /// </summary>
    public class CrazyRefResult
    {
        public GameObject OwnerObject;      // The GameObject that holds the reference
        public MonoBehaviour OwnerScript;   // The script component holding the reference
        public string ScriptName;           // Human-readable script class name
        public string FieldName;            // The field/property name holding the reference
    }

    /// <summary>
    /// Core scanning logic for CrazyRef Tool.
    /// Scans all MonoBehaviours in the active scene and finds
    /// serialized inspector fields that reference the target GameObject.
    /// </summary>
    public static class CrazyRefScanner
    {
        /// <summary>
        /// Scans the entire active scene for inspector references to the target GameObject.
        /// </summary>
        /// <param name="target">The GameObject to find references for.</param>
        /// <returns>List of CrazyRefResult describing each found reference.</returns>
        public static List<CrazyRefResult> FindReferences(GameObject target)
        {
            var results = new List<CrazyRefResult>();

            if (target == null)
                return results;

            // Get all root GameObjects in the active scene
            var allObjects = GetAllSceneGameObjects();

            foreach (var go in allObjects)
            {
                // Skip the target itself
                if (go == target) continue;

                // Get all MonoBehaviour components on this GameObject
                var behaviours = go.GetComponents<MonoBehaviour>();

                foreach (var behaviour in behaviours)
                {
                    if (behaviour == null) continue;

                    // Use reflection to inspect all fields
                    var fields = GetSerializedFields(behaviour.GetType());

                    foreach (var field in fields)
                    {
                        var value = field.GetValue(behaviour);
                        if (value == null) continue;

                        // Check if this field references our target
                        if (IsReferencing(value, target))
                        {
                            results.Add(new CrazyRefResult
                            {
                                OwnerObject = go,
                                OwnerScript = behaviour,
                                ScriptName = behaviour.GetType().Name,
                                FieldName = field.Name
                            });
                        }
                    }
                }
            }

            return results;
        }

        // ─── Private Helpers ────────────────────────────────────────────────

        /// <summary>
        /// Returns all GameObjects in the currently active scene (including children).
        /// </summary>
        private static List<GameObject> GetAllSceneGameObjects()
        {
            var list = new List<GameObject>();
            var roots = UnityEngine.SceneManagement.SceneManager
                            .GetActiveScene().GetRootGameObjects();

            foreach (var root in roots)
                CollectRecursive(root, list);

            return list;
        }

        private static void CollectRecursive(GameObject go, List<GameObject> list)
        {
            list.Add(go);
            foreach (Transform child in go.transform)
                CollectRecursive(child.gameObject, list);
        }

        /// <summary>
        /// Returns all serialized fields for a given type:
        /// public fields and private fields marked with [SerializeField].
        /// </summary>
        private static List<FieldInfo> GetSerializedFields(System.Type type)
        {
            var result = new List<FieldInfo>();
            var current = type;

            while (current != null && current != typeof(MonoBehaviour) &&
                   current != typeof(Behaviour) && current != typeof(Component) &&
                   current != typeof(Object) && current != typeof(object))
            {
                var fields = current.GetFields(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

                foreach (var f in fields)
                {
                    bool isPublic = f.IsPublic && !f.IsDefined(typeof(System.NonSerializedAttribute), true);
                    bool isPrivate = !f.IsPublic && f.IsDefined(typeof(SerializeField), true);

                    if (isPublic || isPrivate)
                        result.Add(f);
                }

                current = current.BaseType;
            }

            return result;
        }

        /// <summary>
        /// Checks if a field value is (or contains) a reference to the target GameObject.
        /// Handles: GameObject, Component, Transform, and arrays/lists of those types.
        /// </summary>
        private static bool IsReferencing(object value, GameObject target)
        {
            if (value is GameObject go)
                return go == target;

            if (value is Component comp)
                return comp != null && comp.gameObject == target;

            // Handle arrays
            if (value is Object[] arr)
            {
                foreach (var item in arr)
                {
                    if (item is GameObject g && g == target) return true;
                    if (item is Component c && c != null && c.gameObject == target) return true;
                }
            }

            // Handle generic lists (List<GameObject>, List<Transform>, etc.)
            if (value is System.Collections.IList list)
            {
                foreach (var item in list)
                {
                    if (item == null) continue;
                    if (item is GameObject g && g == target) return true;
                    if (item is Component c && c != null && c.gameObject == target) return true;
                }
            }

            return false;
        }
    }
}