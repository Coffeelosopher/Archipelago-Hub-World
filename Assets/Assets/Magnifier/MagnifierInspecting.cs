using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Text;
using System.Reflection;
using UnityEditor;

public class MagnifyingGlass : MonoBehaviour
{
    [Header("Inspection Settings")]
    public float maxInspectionDistance = 30f;
    public LayerMask inspectionLayer;
    public KeyCode inspectKey = KeyCode.Mouse1;
    public List<string> excludedComponents = new List<string>
    {
        "Transform",
        "MeshRenderer",
        "Player",
        "Collider",
    };

    [Header("UI References")]
    public GameObject inspectionPanel;
    public Text objectNameText;
    public Text componentDataText;
    public Text prefabHierarchyPathText;
    public Text prefabBrowserPathText;
    
    private Camera playerCamera;
    private bool isInspecting;

    void Start()
    {
        playerCamera = Camera.main;
        inspectionPanel.SetActive(false);
    }

    void Update()
    {
        HandleInspectionInput();

        // Allow copying the project location to clipboard with key C
        if (Input.GetKeyDown(KeyCode.C))
        {
            CopyToClipboard(prefabBrowserPathText.text);
        }
    }

    private void HandleInspectionInput()
    {
        if (Input.GetKeyDown(inspectKey))
        {
            StartInspection();
        }
        else if (Input.GetKeyUp(inspectKey))
        {
            StopInspection();
        }

        if (isInspecting)
        {
            UpdateInspection();
        }
    }

    private void StartInspection()
    {
        isInspecting = true;
        inspectionPanel.SetActive(true);
    }

    private void StopInspection()
    {
        isInspecting = false;
        inspectionPanel.SetActive(false);
    }

    private void UpdateInspection()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxInspectionDistance, inspectionLayer))
        {
            GameObject inspectedObject = hit.collider.gameObject;
            DisplayObjectInfo(inspectedObject);
        }
        else
        {
            ClearDisplay();
        }
    }

    // Recursively get the hierarchy path (if needed for additional info)
    private string GetHierarchyPath(GameObject obj)
    {
        if (obj.transform.parent == null)
            return obj.name;
        return GetHierarchyPath(obj.transform.parent.gameObject) + "/" + obj.name;
    }
    
    private void DisplayObjectInfo(GameObject target)
    {
        objectNameText.text = target.name;
        prefabBrowserPathText.text = GetProjectLocation(target);
        
        prefabHierarchyPathText.text = GetHierarchyPath(target);

        StringBuilder sb = new StringBuilder();

        foreach (Component component in target.GetComponents<Component>())
        {
            if (excludedComponents.Contains(component.GetType().Name))
                continue;

            // Label MonoBehaviour scripts differently.
            if (component is MonoBehaviour)
                sb.AppendLine($"<b>Script: {component.GetType().Name}</b>");
            else
                sb.AppendLine($"<b>{component.GetType().Name}</b>");

            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            // Display serialized fields.
            FieldInfo[] fields = component.GetType().GetFields(flags);
            foreach (FieldInfo field in fields)
            {
                if (IsFieldSerialized(field))
                {
                    try
                    {
                        object value = field.GetValue(component);
                        sb.AppendLine($"- {field.Name}: {value}");
                    }
                    catch
                    {
                        sb.AppendLine($"- {field.Name}: [Access Error]");
                    }
                }
            }

            // Display properties.
            PropertyInfo[] properties = component.GetType().GetProperties(flags);
            foreach (PropertyInfo property in properties)
            {
                if (property.CanRead)
                {
                    try
                    {
                        object value = property.GetValue(component);
                        sb.AppendLine($"- {property.Name}: {value}");
                    }
                    catch
                    {
                        sb.AppendLine($"- {property.Name}: [Access Error]");
                    }
                }
            }

            sb.AppendLine();
        }

        componentDataText.text = sb.ToString();
        
    }

    // Check if the field should be serialized (visible in the Inspector)
    private bool IsFieldSerialized(FieldInfo field)
    {
        return field.IsPublic || 
               field.GetCustomAttributes(typeof(SerializeField), false).Length > 0;
    }

    // New method: Get the prefab path using hierarchy analysis
    private string GetProjectLocation(GameObject target)
    {
        string scenePath = GetHierarchyPath(target);
        string searchName = ExtractSearchName(scenePath);
        return FindPrefabInAssets(searchName);
    }

    // Extracts the correct search name from the hierarchy path
    private string ExtractSearchName(string scenePath)
    {
        string[] parts = scenePath.Split('/');
        if (parts.Length > 1 && parts[^1] == "default")
        {
            return parts[^2]; // Get the second-to-last part
        }
        return parts[^1]; // Default to the last part if no "/default"
    }

    // Searches all prefabs in the project for matching name
    private string FindPrefabInAssets(string searchName)
    {
        string[] allPrefabGUIDs = AssetDatabase.FindAssets("t:Prefab");
        foreach (string guid in allPrefabGUIDs)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab != null && prefab.name == searchName)
            {
                return assetPath;
            }
        }
        return "Prefab not found.";
    }

    private void ClearDisplay()
    {
        objectNameText.text = "No Object Detected";
        componentDataText.text = "";
        prefabBrowserPathText.text = "";
        prefabHierarchyPathText.text = "";
    }
    
    private void CopyToClipboard(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            GUIUtility.systemCopyBuffer = text;
            Debug.Log($"Copied to clipboard: {text}");
        }
    }
}