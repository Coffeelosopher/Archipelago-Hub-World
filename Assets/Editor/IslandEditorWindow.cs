using UnityEditor;
using UnityEngine;

namespace IslandEditor
{
    public class IslandEditorWindow : EditorWindow
    {
        private Camera _previewCamera;
        private RenderTexture _renderTexture;

        [MenuItem("Tools/Island Editor")]
        public static void ShowWindow()
        {
            var window = GetWindow<IslandEditorWindow>("Island Editor");
            DockWindow(window);
            window.Initialize();
        }
    
        private static void DockWindow(EditorWindow window)
        {
            var sceneViewWindow = EditorWindow.GetWindow<SceneView>();
            var dockArea = typeof(EditorWindow).Assembly.GetType("UnityEditor.DockArea");

            if (sceneViewWindow != null && dockArea != null)
            {
                var sceneViewParent = sceneViewWindow.GetType().GetProperty("m_Parent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(sceneViewWindow);
                var dockAreaField = dockArea.GetField("m_Panes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var dockAreaPanes = dockAreaField.GetValue(sceneViewParent) as System.Collections.IList;
                if (dockAreaPanes != null)
                {
                    dockAreaPanes.Add(window);
                }
            }
        }
        private void Initialize()
        {
            // Create a new camera for the preview
            _previewCamera = new GameObject("Island Editor Camera").AddComponent<Camera>();
            _previewCamera.cullingMask = ~0; // Render everything
            _previewCamera.enabled = false; // Disable automatic rendering

            // Create a RenderTexture for the camera
            _renderTexture = new RenderTexture(512, 512, 24);
            _previewCamera.targetTexture = _renderTexture;

            // Position the camera
            _previewCamera.transform.position = new Vector3(0, 10, -10);
            _previewCamera.transform.rotation = Quaternion.Euler(45, 0, 0);
        }

        private void OnGUI()
        {
            if (_renderTexture == null)
                return;

            // Draw the RenderTexture in the editor window
            GUI.DrawTexture(new Rect(0, 0, position.width, position.height), _renderTexture);

            // Add custom UI elements here
            GUILayout.BeginArea(new Rect(10, 10, 200, 100));
            GUILayout.Label("Island Editor", EditorStyles.boldLabel);
            if (GUILayout.Button("Create New Island"))
            {
                // Logic to spawn a new island
            }
            GUILayout.EndArea();
        }

        private void Update()
        {
            if (_previewCamera != null)
            {
                // Manually render the camera
                _previewCamera.Render();
            }
        }

        private void OnDestroy()
        {
            // Clean up
            if (_previewCamera != null)
                DestroyImmediate(_previewCamera.gameObject);
            if (_renderTexture != null)
                _renderTexture.Release();
        }
    }
}