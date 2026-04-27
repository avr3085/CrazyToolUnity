using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace CrazyRefTool
{
    /// <summary>
    /// Handles visual highlighting of GameObjects in the Unity Hierarchy
    /// by drawing a colored background behind their names.
    /// Toggle on/off via ActivateHighlights() / ClearHighlights().
    /// </summary>
    [InitializeOnLoad]
    public static class CrazyRefHighlighter
    {
        // The set of GameObjects to highlight (instance IDs for performance)
        private static readonly HashSet<int> _highlightedIDs = new HashSet<int>();
        private static bool _isActive = false;

        // Highlight color — a vivid accent that reads well on both dark and light Unity themes
        private static readonly Color HighlightColor = new Color(0.18f, 0.78f, 0.56f, 0.28f);
        private static readonly Color HighlightColorHov = new Color(0.18f, 0.78f, 0.56f, 0.42f);
        private static readonly Color TextAccent = new Color(0.18f, 0.78f, 0.56f, 1.00f);

        // Static constructor — subscribe to hierarchy GUI callback on domain reload
        static CrazyRefHighlighter()
        {
            EditorApplication.hierarchyWindowItemOnGUI -= OnHierarchyItemGUI;
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGUI;
        }

        // ─── Public API ──────────────────────────────────────────────────────

        /// <summary>
        /// Highlights the given list of GameObjects in the hierarchy.
        /// </summary>
        public static void ActivateHighlights(List<CrazyRefResult> results)
        {
            _highlightedIDs.Clear();
            foreach (var r in results)
            {
                if (r.OwnerObject != null)
                    _highlightedIDs.Add(r.OwnerObject.GetInstanceID());
            }
            _isActive = true;
            EditorApplication.RepaintHierarchyWindow();
        }

        /// <summary>
        /// Removes all highlights from the hierarchy.
        /// </summary>
        public static void ClearHighlights()
        {
            _highlightedIDs.Clear();
            _isActive = false;
            EditorApplication.RepaintHierarchyWindow();
        }

        /// <summary>
        /// Returns whether highlights are currently active.
        /// </summary>
        public static bool IsActive => _isActive;

        // ─── Hierarchy Draw Callback ─────────────────────────────────────────

        private static void OnHierarchyItemGUI(int instanceID, Rect selectionRect)
        {
            if (!_isActive) return;
            if (!_highlightedIDs.Contains(instanceID)) return;

            // Draw highlight background
            bool hovered = selectionRect.Contains(Event.current.mousePosition);
            EditorGUI.DrawRect(selectionRect, hovered ? HighlightColorHov : HighlightColor);

            // Draw a left accent bar
            var accentBar = new Rect(selectionRect.x, selectionRect.y, 3f, selectionRect.height);
            EditorGUI.DrawRect(accentBar, TextAccent);

            // Redraw the label so it sits on top of our background
            var go = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
            if (go != null)
            {
                var labelStyle = new GUIStyle(EditorStyles.label)
                {
                    normal = { textColor = Color.white },
                    fontStyle = FontStyle.Bold
                };
                var labelRect = new Rect(selectionRect.x + 18f, selectionRect.y,
                                         selectionRect.width - 18f, selectionRect.height);
                GUI.Label(labelRect, go.name, labelStyle);
            }
        }
    }
}