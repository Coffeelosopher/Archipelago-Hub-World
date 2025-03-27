using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using UnityEngine.EventSystems;

public class ComponentInspector : MonoBehaviour
{
    [Header("UI References")] public GameObject inspectionPanel;
    public RectTransform componentContentPanel;
    [System.NonSerialized] public GameObject collapsible;
    public GameObject tooltipPanel;

    [Header("UI Settings")] public FontStyles defaultFontStyle = FontStyles.Normal;

    [Header("UI Prefabs")] public TMP_InputField inputFieldPrefab; // For text input
    public TMP_Dropdown dropdownPrefab; // For enum types
    public TMP_Text readOnlyTextPrefab; // For read-only labels and headers
    public Toggle togglePrefab; // For bool values
    public Slider sliderPrefab; // For numeric values and vectors

    private static Dictionary<Type, FieldInfo[]> fieldCache = new Dictionary<Type, FieldInfo[]>();
    private static Dictionary<Type, PropertyInfo[]> propertyCache = new Dictionary<Type, PropertyInfo[]>();

    void Start()
    {
        EnsureEventSystem();
        // Set a fixed width for the content panel to help with layout.
        componentContentPanel.sizeDelta = new Vector2(600, componentContentPanel.sizeDelta.y);
        // Start with the UI hidden.
        // inspectionPanel.SetActive(false);
        //tooltipPanel.SetActive(false);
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
        //tooltipPanel.SetActive(active);
    }

    public void AddComponentUI(Component component)
    {
        Type compType = component.GetType();

        // Check if the component is a Behaviour (like MonoBehaviour)
        bool isBehaviour = component is Behaviour;
        PropertyInfo enabledProperty = null;
        if (isBehaviour)
        {
            // Get the 'enabled' property from the Behaviour type
            enabledProperty = typeof(Behaviour).GetProperty("enabled");
            // Create the 'enabled' toggle UI element first
            CreatePropertyUI(component, enabledProperty);
        }

        // Process fields
        foreach (FieldInfo field in GetCachedFields(compType))
        {
            CreateFieldUI(component, field);
        }

        // Process properties, skipping 'enabled' if it's a Behaviour
        foreach (PropertyInfo property in GetCachedProperties(compType))
        {
            if (isBehaviour && property == enabledProperty)
                continue; // Skip the 'enabled' property as it's already processed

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
            propertyCache[type] = type
                .GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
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
            CreateUIElement(field.Name, value, field.FieldType, isWritable,
                newValue => field.SetValue(component, newValue));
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
        //row.SetActive(false);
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

    private void CreateControl(Transform parent, object value, Type type, bool isWritable,
        Action<object> onValueChanged)
    {
        if (!isWritable && (type != typeof(int) && type != typeof(float) && type != typeof(Vector2) &&
                            type != typeof(Vector3)))
        {
            TMP_Text roText = Instantiate(readOnlyTextPrefab, parent);
            roText.text = value?.ToString() ?? "null";
            return;
        }

        if (type == typeof(bool))
        {
            Toggle toggle = Instantiate(togglePrefab, parent);
            toggle.isOn = (bool)value;
            toggle.onValueChanged.AddListener(b =>
            {
                onValueChanged(b);
                toggle.isOn = b; // Ensure the toggle's state is updated
            });

            LayoutElement toggleLayout = toggle.gameObject.AddComponent<LayoutElement>();
            toggleLayout.preferredWidth = 100;
        }

        if (type == typeof(int))
        {
            int currentValue = (int)value;
            // Use a fixed minimum delta (or calculate as e.g., Mathf.Max(Mathf.Abs(currentValue)*0.1f, 1))
            int delta = currentValue == 0 ? 1 : Mathf.Max(Mathf.Abs(currentValue) / 10, 1);
            Slider intSlider = Instantiate(sliderPrefab, parent);
            intSlider.wholeNumbers = true;
            intSlider.minValue = currentValue - delta;
            intSlider.maxValue = currentValue + delta;
            intSlider.value = currentValue;
            intSlider.onValueChanged.AddListener(v => onValueChanged((int)v));
            LayoutElement intLayout = intSlider.gameObject.AddComponent<LayoutElement>();
            intLayout.preferredWidth = 200;
        }
        else if (type == typeof(float) || type == typeof(double))
        {
            float currentValue = (float)value;
            // For floats, use a relative delta or a default value if near zero.
            Debug.Log("Current Value: " + currentValue);
            float delta = Mathf.Abs(currentValue) < 1.0f ? 1.0f : Mathf.Max(Mathf.Abs(currentValue) * 0.1f, 0.1f);
            Slider floatSlider = Instantiate(sliderPrefab, parent);
            floatSlider.minValue = currentValue - delta;
            floatSlider.maxValue = currentValue + delta;
            floatSlider.value = currentValue;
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
            CreateVectorSlider(parent, "X", vec.x, v =>
            {
                vec.x = v;
                onValueChanged(vec);
            });
            CreateVectorSlider(parent, "Y", vec.y, v =>
            {
                vec.y = v;
                onValueChanged(vec);
            });
            CreateVectorSlider(parent, "Z", vec.z, v =>
            {
                vec.z = v;
                onValueChanged(vec);
            });
        }
        else if (type == typeof(Vector2))
        {
            Vector2 vec = (Vector2)value;
            CreateVectorSlider(parent, "X", vec.x, v =>
            {
                vec.x = v;
                onValueChanged(vec);
            });
            CreateVectorSlider(parent, "Y", vec.y, v =>
            {
                vec.y = v;
                onValueChanged(vec);
            });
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
        // Calculate delta based on the current value.
        float delta = Mathf.Abs(value) < 1.0f ? 1.0f : Mathf.Max(Mathf.Abs(value) * 0.1f, 0.1f);
        slider.minValue = value - delta;
        slider.maxValue = value + delta;
        slider.value = value;
        slider.onValueChanged.AddListener(new UnityEngine.Events.UnityAction<float>(onValueChanged));

        // Update a value display if one is present in the slider's children.
        TMP_Text valueDisplay = slider.GetComponentsInChildren<TMP_Text>(true)
            .FirstOrDefault(tmp => tmp.name == "Value Display");
        if (valueDisplay != null)
        {
            valueDisplay.text = slider.value.ToString("F2");
            slider.onValueChanged.AddListener(v =>
            {
                onValueChanged(v);
                valueDisplay.text = v.ToString("F2");
            });
        }
        else
        {
            // Fallback if no value display is found.
            slider.onValueChanged.AddListener(new UnityEngine.Events.UnityAction<float>(onValueChanged));
        }

        LayoutElement sliderLayout = slider.gameObject.AddComponent<LayoutElement>();
        sliderLayout.preferredWidth = 150;
    }
}
