using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine.EventSystems;

public class ComponentInspector : MonoBehaviour
{
    [Header("UI References")]
    public GameObject inspectionPanel;
    public RectTransform componentContentPanel;
    [System.NonSerialized]public GameObject collapsible;
    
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
    public TMP_InputField inputFieldPrefab;   // For text input
    public TMP_Dropdown dropdownPrefab;         // For enum types
    public TMP_Text readOnlyTextPrefab;         // For read-only labels and headers
    public Toggle togglePrefab;                 // For bool values
    public Slider sliderPrefab;                 // For numeric values and vectors

    private static Dictionary<Type, FieldInfo[]> fieldCache = new Dictionary<Type, FieldInfo[]>();
    private static Dictionary<Type, PropertyInfo[]> propertyCache = new Dictionary<Type, PropertyInfo[]>();

    void Start()
    {
        EnsureEventSystem();
        // Set a fixed width for the content panel to help with layout.
        componentContentPanel.sizeDelta = new Vector2(600, componentContentPanel.sizeDelta.y);
        // Start with the UI hidden.
        // inspectionPanel.SetActive(false);
        tooltipPanel.SetActive(false);
    }

    void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    // Call this to show/hide the inspection UI.
    public void SetActive(bool active)
    {
        inspectionPanel.SetActive(active);
        tooltipPanel.SetActive(active);
    }

    // Displays the inspected object's info and its components.
    public void DisplayObjectInfo(GameObject target)
    {
        ClearComponentUI();
        objectNameText.text = target.name;
        prefabHierarchyPathText.text = GetHierarchyPath(target);
        prefabBrowserPathText.text = GetProjectLocation(target);
        pathPanel.SetActive(!string.IsNullOrEmpty(prefabHierarchyPathText.text));

        foreach (Component component in target.GetComponents<Component>())
        {
            if (ShouldSkipComponent(component))
                continue;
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

    // Clears the displayed object info.
    public void ClearDisplay()
    {
        objectNameText.text = "No Object Detected";
        prefabHierarchyPathText.text = "";
        prefabBrowserPathText.text = "";
        pathPanel.SetActive(false);
    }

    public void AddComponentUI(Component component)
    {
        // CreateComponentHeader(component.GetType().Name);
        Type compType = component.GetType();

        foreach (FieldInfo field in GetCachedFields(compType))
        {
            Debug.Log(field.Name);   
            CreateFieldUI(component, field);
        }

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
            if (!field.IsPublic && field.GetCustomAttributes(typeof(SerializeField), false).Length == 0)
                return;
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
            if (!property.CanRead)
                return;
            object value = property.GetValue(component, null);
            
            Action<object> setterAction;
            // Special-case for Transform.localScale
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
            if (component is Transform && property.Name == "localScale")
                isWritable = true;

            CreateUIElement(property.Name, value, property.PropertyType, isWritable, setterAction);
        }
        catch (TargetInvocationException tie)
        {
            // Debug.Log($"Error processing property {property.Name}: {tie.InnerException?.Message ?? tie.Message}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error processing property {property.Name}: {e.Message}");
        }
    }

    private void CreateComponentHeader(string headerText)
    {
        TMP_Text header = Instantiate(readOnlyTextPrefab, componentContentPanel);
        header.text = headerText;
        header.fontSize = 30;
        header.color = headerColor;
        header.fontStyle = FontStyles.Bold;
        LayoutElement layout = header.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 30;
        layout.preferredWidth = 830;
    }

    private void CreateUIElement(string label, object value, Type type, bool isWritable, Action<object> onValueChanged)
    {
        GameObject row = new GameObject("Row");
        row.AddComponent<CanvasRenderer>();
        row.transform.SetParent(collapsible.transform, false);
        

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.padding = new RectOffset(5, 5, 2, 2);
        hlg.childControlHeight = false;
        hlg.childControlWidth = true;
        hlg.childForceExpandHeight = false;
        hlg.childForceExpandWidth = false;
        row.AddComponent<LayoutElement>().minHeight = 30;
        row.GetComponent<LayoutElement>().preferredWidth = 830;

        CreateLabel(row.transform, label);
        CreateControl(row.transform, value, type, isWritable, onValueChanged);
        row.SetActive(false);
    }

    private void CreateLabel(Transform parent, string text)
    {
        TMP_Text labelText = Instantiate(readOnlyTextPrefab, parent);
        labelText.text = text;
        labelText.fontSize = 25;
        labelText.color = Color.white;
        labelText.fontStyle = defaultFontStyle;
        labelText.enableWordWrapping = false;
        labelText.overflowMode = TextOverflowModes.Ellipsis;
        labelText.verticalAlignment = VerticalAlignmentOptions.Middle;
        LayoutElement layout = labelText.gameObject.AddComponent<LayoutElement>();
        // layout.preferredWidth = 150;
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
            int altValue = (int)value < 1 && (int)value > -1 ? 1 : Math.Abs((int)value);
            Slider intSlider = Instantiate(sliderPrefab, parent);
            intSlider.wholeNumbers = true;
            intSlider.minValue = altValue * -2;
            intSlider.maxValue = altValue * 2;
            intSlider.value = Convert.ToSingle(value);
            intSlider.onValueChanged.AddListener(v => onValueChanged((int)v));
            LayoutElement intLayout = intSlider.gameObject.AddComponent<LayoutElement>();
            intLayout.preferredWidth = 200;
        }
        else if (type == typeof(float))
        {
            float altValue = (float)value < 1 && (float)value > -1 ? 1.0f : Math.Abs((float)value);
            Slider floatSlider = Instantiate(sliderPrefab, parent);
            floatSlider.minValue = altValue * -2;
            floatSlider.maxValue = altValue * 2;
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
        hlg.childControlHeight = false;
        hlg.childControlWidth = true;
        hlg.childForceExpandHeight = true;
        hlg.childForceExpandWidth = false;
        row.AddComponent<LayoutElement>().preferredWidth = 200;

        TMP_Text sliderLabel = Instantiate(readOnlyTextPrefab, row.transform);
        sliderLabel.text = label;
        sliderLabel.fontSize = 18;
        sliderLabel.color = Color.white;
        sliderLabel.enableWordWrapping = false;
        sliderLabel.overflowMode = TextOverflowModes.Ellipsis;
        sliderLabel.alignment = TextAlignmentOptions.Center;
        LayoutElement labelLayout = sliderLabel.gameObject.AddComponent<LayoutElement>();
        labelLayout.preferredWidth = 30;
        labelLayout.minWidth = 30;

        Slider slider = Instantiate(sliderPrefab, row.transform);
        float altValue = value < 1 && value > -1 ? 1.0f : Math.Abs(value);
        slider.minValue = altValue * -2;
        slider.maxValue = altValue * 2;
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

}
