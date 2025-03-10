using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class MagnifyingGlass : MonoBehaviour
{
    [Header("Inspection Settings")]
    public float maxInspectionDistance = 30f;
    public LayerMask inspectionLayer;
    public KeyCode toggleInspectKey = KeyCode.Q;

    [Header("Player Controller Reference (Optional)")]
    public MonoBehaviour playerController;

    [Header("Scale Manipulation")]
    public KeyCode scaleManipulationKey = KeyCode.O;
    public float scaleMultiplier = 1.1f;

    [Header("UI References")]
    public GameObject inspectionPanel;
    public RectTransform componentContentPanel;
    public TextMeshProUGUI objectNameText;
    public TextMeshProUGUI prefabHierarchyPathText;
    public TextMeshProUGUI prefabBrowserPathText;
    public GameObject pathPanel;
    public GameObject tooltipPanel;

    [Header("UI Settings")]
    public Color headerColor = new Color(0.2f, 0.6f, 1f);
    public Color backgroundColor = new Color(0.9f, 0.9f, 0.9f);
    public Color controlColor = new Color(0.7f, 0.7f, 0.7f);
    public Sprite uiBackgroundSprite;
    public FontStyles defaultFontStyle = FontStyles.Normal;

    [Header("UI Prefabs")]
    public TMP_InputField inputFieldPrefab;   // For numeric and text fields
    public TMP_Dropdown dropdownPrefab;         // For enum types
    public TMP_Text readOnlyTextPrefab;         // For read-only display
    public Toggle togglePrefab;                 // For bool values
    public Slider sliderPrefab;                 // For Vector3 slider controls

    private Camera playerCamera;
    private bool isInspecting;
    private GameObject lastInspectedObject;
    private GameObject currentInspectedObject;

    private static Dictionary<Type, FieldInfo[]> fieldCache = new Dictionary<Type, FieldInfo[]>();
    private static Dictionary<Type, PropertyInfo[]> propertyCache = new Dictionary<Type, PropertyInfo[]>();

    void Start()
    {
        EnsureEventSystem();
        playerCamera = Camera.main;
        inspectionPanel.SetActive(false);
        tooltipPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    void Update()
    {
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

            if (Input.GetKeyDown(scaleManipulationKey) && currentInspectedObject != null)
            {
                currentInspectedObject.transform.localScale *= scaleMultiplier;
            }
        }
    }

    private void StartInspection()
    {
        isInspecting = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (playerController != null)
            playerController.enabled = false;
        inspectionPanel.SetActive(true);
        tooltipPanel.SetActive(true);
    }

    private void StopInspection()
    {
        isInspecting = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (playerController != null)
            playerController.enabled = true;
        inspectionPanel.SetActive(false);
        tooltipPanel.SetActive(false);
        ClearComponentUI();
        lastInspectedObject = null;
    }

    private void UpdateInspection()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        if (Physics.Raycast(ray, out RaycastHit hit, maxInspectionDistance, inspectionLayer))
        {
            currentInspectedObject = hit.collider.gameObject;
            if (currentInspectedObject != lastInspectedObject)
            {
                DisplayObjectInfo(currentInspectedObject);
                lastInspectedObject = currentInspectedObject;
            }
        }
        else
        {
            currentInspectedObject = null;
            ClearDisplay();
            lastInspectedObject = null;
        }
    }

    private void DisplayObjectInfo(GameObject target)
    {
        ClearComponentUI();
        objectNameText.text = target.name;
        prefabHierarchyPathText.text = GetHierarchyPath(target);
        prefabBrowserPathText.text = GetProjectLocation(target);
        pathPanel.SetActive(!string.IsNullOrEmpty(prefabHierarchyPathText.text));

        foreach (Component component in target.GetComponents<Component>())
        {
            if (ShouldSkipComponent(component)) continue;
            AddComponentUI(component);
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(componentContentPanel);
    }

    private bool ShouldSkipComponent(Component component)
    {
        string[] skipComponents = { "Transform", "MeshRenderer", "Player", "Collider", "AudioSource" };
        return skipComponents.Contains(component.GetType().Name);
    }

    private void ClearComponentUI()
    {
        foreach (Transform child in componentContentPanel)
        {
            Destroy(child.gameObject);
        }
    }

    private void ClearDisplay()
    {
        objectNameText.text = "No Object Detected";
        prefabHierarchyPathText.text = "";
        prefabBrowserPathText.text = "";
        pathPanel.SetActive(false);
    }

    private void AddComponentUI(Component component)
    {
        CreateComponentHeader(component.GetType().Name);
        Type compType = component.GetType();

        foreach (FieldInfo field in GetCachedFields(compType))
            CreateFieldUI(component, field);

        foreach (PropertyInfo property in GetCachedProperties(compType))
            CreatePropertyUI(component, property);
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
            CreateUIElement(field.Name, value, field.FieldType, isWritable, newValue => field.SetValue(component, newValue));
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
            CreateUIElement(property.Name, value, property.PropertyType, isWritable, newValue => property.SetValue(component, newValue));
        }
        catch (Exception e)
        {
            Debug.LogError($"Error processing property {property.Name}: {e.Message}");
        }
    }

    private void CreateComponentHeader(string headerText)
    {
        // Instantiate header using a simple TextMeshPro object
        GameObject header = new GameObject("Header");
        header.AddComponent<CanvasRenderer>();
        RectTransform rt = header.AddComponent<RectTransform>();
        rt.SetParent(componentContentPanel, false);

        TMP_Text tmp = header.AddComponent<TextMeshProUGUI>();
        tmp.text = headerText;
        tmp.fontSize = 20;
        tmp.color = headerColor;
        tmp.fontStyle = FontStyles.Bold;

        LayoutElement layout = header.AddComponent<LayoutElement>();
        layout.minHeight = 30;
        layout.preferredWidth = 300;
    }

    private void CreateUIElement(string label, object value, Type type, bool isWritable, Action<object> onValueChanged)
    {
        // Create a row container that uses a Horizontal Layout Group.
        GameObject row = new GameObject("Row");
        row.AddComponent<CanvasRenderer>();
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.padding = new RectOffset(5, 5, 2, 2);
        row.AddComponent<LayoutElement>().minHeight = 30;
        row.transform.SetParent(componentContentPanel, false);

        CreateLabel(row.transform, label);
        CreateControl(row.transform, value, type, isWritable, onValueChanged);
    }

    private void CreateLabel(Transform parent, string text)
    {
        // Instantiate your label prefab if available or create a new TextMeshPro object.
        GameObject labelObj = new GameObject("Label");
        labelObj.AddComponent<CanvasRenderer>();
        RectTransform rt = labelObj.AddComponent<RectTransform>();
        rt.SetParent(parent, false);

        TMP_Text tmp = labelObj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 16;
        tmp.color = Color.black;
        tmp.fontStyle = defaultFontStyle;

        LayoutElement layout = labelObj.AddComponent<LayoutElement>();
        layout.preferredWidth = 150;
        layout.minWidth = 100;
    }

    private void CreateControl(Transform parent, object value, Type type, bool isWritable,
        Action<object> onValueChanged)
    {
        if (!isWritable)
        {
            TMP_Text roText = Instantiate(readOnlyTextPrefab, parent);
            roText.text = value?.ToString() ?? "null";
            return;
        }

        // === Boolean: Use Toggle Prefab ===
        if (type == typeof(bool))
        {
            Toggle toggle = Instantiate(togglePrefab, parent);
            toggle.isOn = (bool)value;
            toggle.onValueChanged.AddListener(b => onValueChanged(b));
        }
        // === Integer: Use InputField or Slider Prefab (if range is required, can customize) ===
        else if (type == typeof(int))
        {
            TMP_InputField inputField = Instantiate(inputFieldPrefab, parent);
            inputField.contentType = TMP_InputField.ContentType.IntegerNumber;
            inputField.text = value.ToString();
            inputField.onEndEdit.AddListener(text =>
            {
                if (int.TryParse(text, out int newVal))
                    onValueChanged(newVal);
            });
        }
        // === Float: Use InputField for arbitrary floats ===
        else if (type == typeof(float))
        {
            TMP_InputField inputField = Instantiate(inputFieldPrefab, parent);
            inputField.contentType = TMP_InputField.ContentType.DecimalNumber;
            inputField.text = value.ToString();
            inputField.onEndEdit.AddListener(text =>
            {
                if (float.TryParse(text, out float newVal))
                    onValueChanged(newVal);
            });
        }
        // === String: Use InputField Prefab ===
        else if (type == typeof(string))
        {
            TMP_InputField inputField = Instantiate(inputFieldPrefab, parent);
            inputField.contentType = TMP_InputField.ContentType.Standard;
            inputField.text = value as string;
            inputField.onEndEdit.AddListener(newVal => onValueChanged(newVal));
        }
        // === Enum: Use Dropdown Prefab ===
        else if (type.IsEnum)
        {
            TMP_Dropdown dropdown = Instantiate(dropdownPrefab, parent);
            dropdown.ClearOptions();
            List<string> options = Enum.GetNames(type).ToList();
            dropdown.AddOptions(options);
            dropdown.value = Array.IndexOf(Enum.GetValues(type), value);
            dropdown.onValueChanged.AddListener(index =>
            {
                object enumValue = Enum.Parse(type, options[index]);
                onValueChanged(enumValue);
            });
        }
        // === Vector3: Use 3 InputFields in a Horizontal Layout ===
        else if (type == typeof(Vector3))
        {
            Vector3 vector = (Vector3)value;

            GameObject vectorContainer = new GameObject("Vector3Container");
            vectorContainer.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = vectorContainer.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 5;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            void CreateVectorInputField(float val, Action<float> onValueChangedAxis)
            {
                TMP_InputField inputField = Instantiate(inputFieldPrefab, vectorContainer.transform);
                inputField.contentType = TMP_InputField.ContentType.DecimalNumber;
                inputField.text = val.ToString();
                inputField.onEndEdit.AddListener(text =>
                {
                    if (float.TryParse(text, out float newVal))
                        onValueChangedAxis(newVal);
                });
            }

            CreateVectorInputField(vector.x, newX => onValueChanged(new Vector3(newX, vector.y, vector.z)));
            CreateVectorInputField(vector.y, newY => onValueChanged(new Vector3(vector.x, newY, vector.z)));
            CreateVectorInputField(vector.z, newZ => onValueChanged(new Vector3(vector.x, vector.y, newZ)));
        }
        // === Default: Read-Only Text if unsupported type ===
        else
        {
            TMP_Text roText = Instantiate(readOnlyTextPrefab, parent);
            roText.text = value?.ToString() ?? "null";
        }
    }


  

    private void CreateVector3Control(Transform parent, Vector3 value, Action<object> callback)
    {
        // Create a container that will hold three sliders (one for each axis)
        GameObject container = new GameObject("Vector3");
        container.transform.SetParent(parent, false);
        HorizontalLayoutGroup hlg = container.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 5;

        CreateVectorComponentField("X", value.x, container.transform, f => {
            callback(new Vector3(f, value.y, value.z));
        });
        CreateVectorComponentField("Y", value.y, container.transform, f => {
            callback(new Vector3(value.x, f, value.z));
        });
        CreateVectorComponentField("Z", value.z, container.transform, f => {
            callback(new Vector3(value.x, value.y, f));
        });
    }

    private void CreateVectorComponentField(string axis, float value, Transform parent, Action<float> callback)
    {
        // For each axis, instantiate a slider prefab and a label if needed.
        GameObject field = new GameObject(axis + "Field");
        field.transform.SetParent(parent, false);
        VerticalLayoutGroup vlg = field.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 2;
        vlg.childAlignment = TextAnchor.MiddleCenter;

        // Create axis label (using a simple TextMeshPro object)
        GameObject axisLabelObj = new GameObject(axis + "Label");
        axisLabelObj.transform.SetParent(field.transform, false);
        TMP_Text axisLabel = axisLabelObj.AddComponent<TextMeshProUGUI>();
        axisLabel.text = axis;
        axisLabel.fontSize = 14;
        axisLabel.color = Color.gray;

        // Instantiate the slider prefab.
        Slider slider = Instantiate(sliderPrefab, field.transform);
        slider.minValue = -100f;
        slider.maxValue = 100f;
        slider.value = value;
        slider.onValueChanged.AddListener(val => callback(val));

        // Optionally, you can add a text display for the slider value (or rely on your slider prefab having one).
    }

    private bool IsNumericType(Type type)
    {
        return Type.GetTypeCode(type) switch
        {
            TypeCode.Byte or TypeCode.SByte or TypeCode.UInt16 or TypeCode.UInt32 or
            TypeCode.UInt64 or TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or
            TypeCode.Decimal or TypeCode.Double or TypeCode.Single => true,
            _ => false,
        };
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
        // Implement actual prefab/path detection if needed
        return "Project location not implemented";
    }
}
