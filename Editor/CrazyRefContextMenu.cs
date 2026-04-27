using UnityEngine;
using UnityEditor;

namespace CrazyRefTool
{
    /// <summary>
    /// Adds a right-click context menu item to the Unity Hierarchy:
    ///   GameObject → CrazyRef / Find References
    /// Opens the CrazyRef Tool window and runs a scan on the selected object.
    /// </summary>
    public static class CrazyRefContextMenu
    {
        private const string MenuPath = "GameObject/CrazyRef \u26a1 Find References";
        private const int Priority = 49; // Just above the default "Properties" group

        [MenuItem(MenuPath, false, Priority)]
        private static void FindReferences()
        {
            var selected = Selection.activeGameObject;
            if (selected == null)
            {
                Debug.LogWarning("[CrazyRef] No GameObject selected.");
                return;
            }

            // Open (or focus) the CrazyRef Tool window and trigger a scan
            var window = CrazyRefToolWindow.OpenWindow();
            window.RunScanOn(selected);
        }

        // Only show the menu item when exactly one GameObject is selected
        [MenuItem(MenuPath, true)]
        private static bool FindReferences_Validate()
        {
            return Selection.activeGameObject != null;
        }
    }
}