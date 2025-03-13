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
    public CameraFirstPerson cameraFirstPerson;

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
    public TMP_InputField inputFieldPrefab;   // For text (if needed)
    public TMP_Dropdown dropdownPrefab;         // For enum types
    public TMP_Text readOnlyTextPrefab;         // For read-only display and labels
    public Toggle togglePrefab;                 // For bool values
    public Slider sliderPrefab;                 // For numeric values and vector sliders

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

        // Set a fixed width for the content panel to help with layout.
        componentContentPanel.sizeDelta = new Vector2(600, componentContentPanel.sizeDelta.y);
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
        if (cameraFirstPerson != null)
            cameraFirstPerson.enabled = false;
        inspectionPanel.SetActive(true);
        tooltipPanel.SetActive(true);
    }

    private void StopInspection()
    {
        isInspecting = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (cameraFirstPerson != null)
            cameraFirstPerson.enabled = true;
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
        string[] skipComponents = { "MeshRenderer", "Player", "Collider", "AudioSource" };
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
            // Force slider for int/float even if not writable.
            bool isWritable = (field.IsPublic || field.GetCustomAttributes(typeof(SerializeField), false).Length > 0)
                              || field.FieldType == typeof(int)
                              || field.FieldType == typeof(float)
                              || field.FieldType == typeof(Vector2)
                              || field.FieldType == typeof(Vector3);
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
            Action<object> setterAction;
            // Special-case for Transform.localScale (or similar non-public setters)
            if (component is Transform && property.Name == "localScale")
            {
                setterAction = newValue => { ((Transform)component).localScale = (Vector3)newValue; };
            }
            else
            {
                MethodInfo setter = property.GetSetMethod(true);
                if (setter != null)
                {
                    setterAction = newValue => { setter.Invoke(component, new object[] { newValue }); };
                }
                else
                {
                    setterAction = newValue => { Debug.LogWarning("Property " + property.Name + " is not writable"); };
                }
            }
            // Force slider for int/float even if property is not writable.
            bool isWritable = property.CanWrite ||
                              property.PropertyType == typeof(int) ||
                              property.PropertyType == typeof(float) ||
                              property.PropertyType == typeof(Vector2) ||
                              property.PropertyType == typeof(Vector3);
            // Force writable for Transform.localScale even if its setter is non-public.
            if (component is Transform && property.Name == "localScale")
                isWritable = true;

            CreateUIElement(property.Name, value, property.PropertyType, isWritable, setterAction);
        }
        catch (TargetInvocationException tie)
        {
            Debug.LogError($"Error processing property {property.Name}: {tie.InnerException?.Message ?? tie.Message}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error processing property {property.Name}: {e.Message}");
        }
    }

    private void CreateComponentHeader(string headerText)
    {
        // Use the readOnlyTextPrefab as a header template.
        TMP_Text header = Instantiate(readOnlyTextPrefab, componentContentPanel);
        header.text = headerText;
        header.fontSize = 30;
        header.color = headerColor;
        header.fontStyle = FontStyles.Bold;
        LayoutElement layout = header.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 30;
        layout.preferredWidth = 600;
    }

    private void CreateUIElement(string label, object value, Type type, bool isWritable, Action<object> onValueChanged)
    {
        // Create a container row with a HorizontalLayoutGroup.
        GameObject row = new GameObject("Row");
        row.AddComponent<CanvasRenderer>();
        row.transform.SetParent(componentContentPanel, false);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.padding = new RectOffset(5, 5, 2, 2);
        hlg.childControlHeight = true;
        hlg.childControlWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.childForceExpandWidth = false;
        row.AddComponent<LayoutElement>().minHeight = 30;

        // Create the label.
        CreateLabel(row.transform, label);
        // Create the control element.
        CreateControl(row.transform, value, type, isWritable, onValueChanged);
    }

    private void CreateLabel(Transform parent, string text)
    {
        // Use readOnlyTextPrefab as a label template.
        TMP_Text labelText = Instantiate(readOnlyTextPrefab, parent);
        labelText.text = text;
        labelText.fontSize = 25;
        labelText.color = Color.black;
        labelText.fontStyle = defaultFontStyle;
        labelText.enableWordWrapping = false;
        labelText.overflowMode = TextOverflowModes.Ellipsis;
        LayoutElement layout = labelText.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = 150;
        layout.minWidth = 100;
        layout.flexibleWidth = 0;
    }

    private void CreateControl(Transform parent, object value, Type type, bool isWritable, Action<object> onValueChanged)
    {
        if (!isWritable && (type != typeof(int) && type != typeof(float) && type != typeof(Vector2) && type != typeof(Vector3)))
        {
            TMP_Text roText = Instantiate(readOnlyTextPrefab, parent);
            roText.text = value?.ToString() ?? "null";
            return;
        }

        if (type == typeof(bool))
        {
            Toggle toggle = Instantiate(togglePrefab, parent);
            toggle.isOn = (bool)value;
            toggle.onValueChanged.AddListener(b => onValueChanged(b));
            LayoutElement toggleLayout = toggle.gameObject.AddComponent<LayoutElement>();
            toggleLayout.preferredWidth = 100;
        }
        else if (type == typeof(int))
        {
            Slider intSlider = Instantiate(sliderPrefab, parent);
            intSlider.wholeNumbers = true;
            intSlider.minValue = -100f;
            intSlider.maxValue = 100f;
            intSlider.value = Convert.ToSingle(value);
            intSlider.onValueChanged.AddListener(v => onValueChanged((int)v));
            LayoutElement intLayout = intSlider.gameObject.AddComponent<LayoutElement>();
            intLayout.preferredWidth = 200;
        }
        else if (type == typeof(float))
        {
            Slider floatSlider = Instantiate(sliderPrefab, parent);
            floatSlider.minValue = -100f;
            floatSlider.maxValue = 100f;
            floatSlider.value = (float)value;
            floatSlider.onValueChanged.AddListener(v => onValueChanged(v));
            LayoutElement floatLayout = floatSlider.gameObject.AddComponent<LayoutElement>();
            floatLayout.preferredWidth = 200;
        }
        else if (type == typeof(string))
        {
            TMP_InputField stringInput = Instantiate(inputFieldPrefab, parent);
            stringInput.contentType = TMP_InputField.ContentType.Standard;
            stringInput.text = value as string;
            stringInput.onEndEdit.AddListener(newVal => onValueChanged(newVal));
            LayoutElement stringLayout = stringInput.gameObject.AddComponent<LayoutElement>();
            stringLayout.preferredWidth = 200;
        }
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
            LayoutElement dropdownLayout = dropdown.gameObject.AddComponent<LayoutElement>();
            dropdownLayout.preferredWidth = 200;
        }
        else if (type == typeof(Vector3))
        {
            Vector3 vec = (Vector3)value;
            CreateVectorSlider(parent, "X", vec.x, v => { vec.x = v; onValueChanged(vec); });
            CreateVectorSlider(parent, "Y", vec.y, v => { vec.y = v; onValueChanged(vec); });
            CreateVectorSlider(parent, "Z", vec.z, v => { vec.z = v; onValueChanged(vec); });
        }
        else if (type == typeof(Vector2))
        {
            Vector2 vec = (Vector2)value;
            CreateVectorSlider(parent, "X", vec.x, v => { vec.x = v; onValueChanged(vec); });
            CreateVectorSlider(parent, "Y", vec.y, v => { vec.y = v; onValueChanged(vec); });
        }
        else
        {
            TMP_InputField input = Instantiate(inputFieldPrefab, parent);
            input.contentType = TMP_InputField.ContentType.Standard;
            input.text = value?.ToString() ?? "";
            input.onEndEdit.AddListener(str =>
            {
                try
                {
                    var converted = Convert.ChangeType(str, type);
                    onValueChanged(converted);
                }
                catch
                {
                    Debug.LogWarning($"Failed to convert '{str}' to {type.Name}");
                }
            });
            LayoutElement defaultLayout = input.gameObject.AddComponent<LayoutElement>();
            defaultLayout.preferredWidth = 200;
        }
    }

    private void CreateVectorSlider(Transform parent, string label, float value, Action<float> onValueChanged)
    {
        GameObject row = new GameObject($"{label} Row");
        row.AddComponent<CanvasRenderer>();
        row.transform.SetParent(parent, false);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 5;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlHeight = true;
        hlg.childControlWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.childForceExpandWidth = false;
        row.AddComponent<LayoutElement>().preferredWidth = 200;

        TMP_Text sliderLabel = Instantiate(readOnlyTextPrefab, row.transform);
        sliderLabel.text = label;
        sliderLabel.fontSize = 14;
        sliderLabel.color = Color.gray;
        sliderLabel.enableWordWrapping = false;
        sliderLabel.overflowMode = TextOverflowModes.Ellipsis;
        LayoutElement labelLayout = sliderLabel.gameObject.AddComponent<LayoutElement>();
        labelLayout.preferredWidth = 30;
        labelLayout.minWidth = 30;

        Slider slider = Instantiate(sliderPrefab, row.transform);
        slider.minValue = -100f;
        slider.maxValue = 100f;
        slider.value = value;
        slider.onValueChanged.AddListener(new UnityEngine.Events.UnityAction<float>(onValueChanged));
        LayoutElement sliderLayout = slider.gameObject.AddComponent<LayoutElement>();
        sliderLayout.preferredWidth = 150;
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

    // Modified to look only for prefabs inside an "Island" folder.
    private string GetProjectLocation(GameObject target)
    {
#if UNITY_EDITOR
        // Try to get the prefab asset path for the nearest instance root.
        string assetPath = UnityEditor.PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target);
        if (!string.IsNullOrEmpty(assetPath))
        {
            // Check if the path contains an Island folder.
            if (assetPath.IndexOf("/Island/", StringComparison.OrdinalIgnoreCase) >= 0)
                return assetPath;
            else
                return "Prefab not in an Island folder: " + assetPath;
        }
        return "Prefab asset path not found";
#else
        return "Project location available in Editor only";
#endif
    }
}
