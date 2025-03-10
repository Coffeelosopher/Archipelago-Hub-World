using System;
using System.Collections.Generic;
using System.Text;
using System.Reflection;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

public class MagnifyingGlass : MonoBehaviour
{
    [Header("Inspection Settings")]
    public float maxInspectionDistance = 30f;
    public LayerMask inspectionLayer;
    
    // Change inspectKey to Q (you can remove inspectKey if not needed)
    public KeyCode toggleInspectKey = KeyCode.Q;  

    [Header("Player Controller Reference (Optional)")]
    public MonoBehaviour playerController; // assign your FPS/camera controller here

    [Header("Scale Manipulation")]
    public KeyCode scaleManipulationKey = KeyCode.O;
    public float scaleMultiplier = 1.1f;

    [Header("UI References")]
    public GameObject inspectionPanel;
    public GameObject tooltipPanel;
    public GameObject pathPanel;
    public Text objectNameText;
    public Text componentDataText;
    public Text prefabHierarchyPathText;
    public Text prefabBrowserPathText;
    
    [Header("UI Prefabs (TextMeshPro)")]
    public GameObject componentHeaderPrefab;      // Should contain TMP_Text
    public GameObject fieldRowPrefab;               // Designed to display label and control side by side
    public TMP_InputField inputFieldPrefab;         
    public TMP_Dropdown dropdownPrefab;             
    public TMP_Text readOnlyTextPrefab;             
    public Toggle togglePrefab;                     
    public Slider sliderPrefab;                     

    [Header("UI References")]
    public RectTransform componentContentPanel; // Assign the Content panel of the ScrollView

    private Camera playerCamera;
    private bool isInspecting;
    private GameObject lastInspectedObject;
    private GameObject currentInspectedObject; // Tracks the currently inspected object

    // Caches for reflection info
    private static Dictionary<Type, FieldInfo[]> fieldCache = new Dictionary<Type, FieldInfo[]>();
    private static Dictionary<Type, PropertyInfo[]> propertyCache = new Dictionary<Type, PropertyInfo[]>();

    void Start()
    {
        playerCamera = Camera.main;
        inspectionPanel.SetActive(false);
        tooltipPanel.SetActive(false);
        // Lock and hide the mouse by default
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // Toggle inspection mode on Q press
        if (Input.GetKeyDown(toggleInspectKey))
        {
            if (isInspecting)
                StopInspection();
            else
                StartInspection();
        }
        
        if (isInspecting)
        {
            UpdateInspection();

            // Allow scale manipulation while in inspection mode
            if (Input.GetKeyDown(scaleManipulationKey) && currentInspectedObject != null)
            {
                currentInspectedObject.transform.localScale *= scaleMultiplier;
            }
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            CopyToClipboard(prefabBrowserPathText.text);
        }
    }

    private void ClearComponentUI()
    {
        foreach (Transform child in componentContentPanel)
        {
            Destroy(child.gameObject);
        }
    }

    private void DisplayObjectInfo(GameObject target)
    {
        ClearComponentUI();

        objectNameText.text = target.name;
#if UNITY_EDITOR
        prefabBrowserPathText.text = GetProjectLocation(target);
#endif
        prefabHierarchyPathText.text = GetHierarchyPath(target);
        pathPanel.SetActive(prefabHierarchyPathText.text != "");

        Component[] components = target.GetComponents<Component>();
        foreach (Component component in components)
        {
            if (new List<string> { "Transform", "MeshRenderer", "Player", "Collider", "AudioSource" }
                .Contains(component.GetType().Name))
                continue;

            AddComponentUI(component);
        }

        // Refresh the layout so the UI elements are spaced correctly.
        LayoutRebuilder.ForceRebuildLayoutImmediate(componentContentPanel);
    }

    private void AddComponentUI(Component component)
    {
        // Instantiate a header for the component type
        GameObject header = Instantiate(componentHeaderPrefab, componentContentPanel);
        header.GetComponentInChildren<TMP_Text>().text = component.GetType().Name;

        Type compType = component.GetType();
        foreach (FieldInfo field in GetCachedFields(compType))
        {
            CreateFieldUI(component, field);
        }

        foreach (PropertyInfo property in GetCachedProperties(compType))
        {
            CreatePropertyUI(component, property);
        }
    }

    private FieldInfo[] GetCachedFields(Type type)
    {
        if (!fieldCache.ContainsKey(type))
        {
            fieldCache[type] = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(f => f.IsPublic || f.GetCustomAttributes(typeof(SerializeField), false).Length > 0)
                .ToArray();
        }
        return fieldCache[type];
    }

    private PropertyInfo[] GetCachedProperties(Type type)
    {
        if (!propertyCache.ContainsKey(type))
        {
            propertyCache[type] = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(p => p.CanRead)
                .ToArray();
        }
        return propertyCache[type];
    }

    private void CreateFieldUI(Component component, FieldInfo field)
    {
        try
        {
            object value = field.GetValue(component);
            bool isWritable = field.IsPublic || field.GetCustomAttributes(typeof(SerializeField), false).Length > 0;

            CreateUIElement(
                field.Name,
                value,
                field.FieldType,
                isWritable,
                newValue => field.SetValue(component, newValue)
            );
        }
        catch (Exception e)
        {
            Debug.LogError($"Error processing field {field.Name}: {e.Message}");
        }
    }

    private void CreatePropertyUI(Component component, PropertyInfo property)
    {
        try
        {
            object value = property.GetValue(component);
            bool isWritable = property.CanWrite;

            CreateUIElement(
                property.Name,
                value,
                property.PropertyType,
                isWritable,
                newValue => property.SetValue(component, newValue)
            );
        }
        catch (Exception e)
        {
            Debug.LogError($"Error processing property {property.Name}: {e.Message}");
        }
    }

    private void CreateUIElement(string label, object value, Type type, bool isWritable, Action<object> onValueChanged)
    {
        // Instantiate a row for the field/property
        GameObject row = Instantiate(fieldRowPrefab, componentContentPanel);
        
        // IMPORTANT: Ensure your fieldRowPrefab has a Horizontal Layout Group!
        // It should have two children:
        //   1. A child for the label (with a TMP_Text component)
        //   2. A child named "ControlContainer" where the input control is added.
        TMP_Text labelText = row.GetComponentInChildren<TMP_Text>();
        labelText.text = label;

        Transform controlContainer = row.transform.Find("ControlContainer");
        if (controlContainer == null)
        {
            Debug.LogWarning("ControlContainer not found in the fieldRowPrefab");
            return;
        }

        if (!isWritable)
        {
            TMP_Text readOnly = Instantiate(readOnlyTextPrefab, controlContainer);
            readOnly.text = value?.ToString() ?? "null";
            return;
        }

        if (type == typeof(bool))
        {
            Toggle toggle = Instantiate(togglePrefab, controlContainer);
            toggle.isOn = (bool)value;
            toggle.onValueChanged.AddListener(b => onValueChanged(b));
        }
        else if (type == typeof(int))
        {
            TMP_InputField input = Instantiate(inputFieldPrefab, controlContainer);
            input.text = value.ToString();
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            input.onEndEdit.AddListener(s =>
            {
                if (int.TryParse(s, out int i)) onValueChanged(i);
            });
        }
        else if (type == typeof(float))
        {
            TMP_InputField input = Instantiate(inputFieldPrefab, controlContainer);
            input.text = value.ToString();
            input.contentType = TMP_InputField.ContentType.DecimalNumber;
            input.onEndEdit.AddListener(s =>
            {
                if (float.TryParse(s, out float f)) onValueChanged(f);
            });
        }
        else if (type.IsEnum)
        {
            TMP_Dropdown dropdown = Instantiate(dropdownPrefab, controlContainer);
            dropdown.ClearOptions();
            dropdown.AddOptions(Enum.GetNames(type).ToList());
            dropdown.value = (int)value;
            dropdown.onValueChanged.AddListener(i =>
            {
                onValueChanged(Enum.ToObject(type, i));
            });
        }
        else
        {
            TMP_InputField input = Instantiate(inputFieldPrefab, controlContainer);
            input.text = value?.ToString() ?? "";
            input.onEndEdit.AddListener(s => onValueChanged(s));
        }
    }

    private void UpdateInspection()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        if (Physics.Raycast(ray, out RaycastHit hit, maxInspectionDistance, inspectionLayer))
        {
            GameObject inspectedObject = hit.collider.gameObject;
            currentInspectedObject = inspectedObject;
            if (inspectedObject != lastInspectedObject)
            {
                DisplayObjectInfo(inspectedObject);
                lastInspectedObject = inspectedObject;
            }
        }
        else
        {
            currentInspectedObject = null;
            ClearDisplay();
            lastInspectedObject = null;
        }
    }

    private string GetHierarchyPath(GameObject obj)
    {
        StringBuilder path = new StringBuilder(obj.name);
        Transform current = obj.transform.parent;
        while (current != null)
        {
            path.Insert(0, current.name + "/");
            current = current.parent;
        }
        return path.ToString();
    }

    private string GetProjectLocation(GameObject target)
    {
        string scenePath = GetHierarchyPath(target);
        string searchName = ExtractSearchName(scenePath);
        return FindPrefabInAssets(searchName);
    }

    private string ExtractSearchName(string scenePath)
    {
        string[] parts = scenePath.Split('/');
        return parts.Length > 1 && parts[^1] == "default" ? parts[^2] : parts[^1];
    }

    private string FindPrefabInAssets(string searchName)
    {
#if UNITY_EDITOR
        string[] allPrefabGUIDs = AssetDatabase.FindAssets("t:Prefab");
        foreach (string guid in allPrefabGUIDs)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab != null && prefab.name == searchName)
                return assetPath;
        }
#endif
        return "Prefab not found.";
    }

    private void ClearDisplay()
    {
        objectNameText.text = "No Object Detected";
        componentDataText.text = "";
        prefabBrowserPathText.text = "";
        prefabHierarchyPathText.text = "";
        pathPanel.SetActive(false);
    }

    private void CopyToClipboard(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            GUIUtility.systemCopyBuffer = text;
            Debug.Log($"Copied to clipboard: {text}");
        }
    }

    private void StartInspection()
    {
        isInspecting = true;
        // Free and show the mouse cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        // Optionally disable the player controller to prevent camera movement
        if (playerController != null)
            playerController.enabled = false;
        inspectionPanel.SetActive(true);
        tooltipPanel.SetActive(true);
    }

    private void StopInspection()
    {
        isInspecting = false;
        // Lock and hide the mouse cursor again
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (playerController != null)
            playerController.enabled = true;
        inspectionPanel.SetActive(false);
        tooltipPanel.SetActive(false);
        lastInspectedObject = null;
    }
}
