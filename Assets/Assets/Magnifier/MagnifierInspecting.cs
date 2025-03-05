using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Text;
using System.Reflection;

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

    /*public List<string> includedComponents = new List<string>
    {
        "scale",
        "mesh",
        "material",
        "texture",
        "mass"
    };*/
    
    [Header("UI References")]
    public GameObject inspectionPanel;
    public Text objectNameText;
    public Text componentDataText;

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
    }

    private void HandleInspectionInput()
    {
        if (Input.GetKeyDown(inspectKey)) {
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

    private void DisplayObjectInfo(GameObject target)
    {
        objectNameText.text = target.name;
        
        Debug.Log("BananaTest: " + target.name);
        
        StringBuilder sb = new StringBuilder();
        foreach (Component component in target.GetComponents<Component>())
        {
            
            if (excludedComponents.Contains(component.GetType().Name)) continue;
            
            if (component is MonoBehaviour scriptInstance)
            {
                sb.AppendLine($"<b>Script: {component.GetType().Name}</b>");
            }
            else
            {
                sb.AppendLine($"<b>{component.GetType().Name}</b>");
            }
            
            
            
            BindingFlags flags = BindingFlags.Public | 
                                BindingFlags.NonPublic | 
                                BindingFlags.Instance;
            
            //gets the information of a script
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
            
            //Gets the Property Information of an component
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
        Debug.Log("Banana Result: " + componentDataText.text);
    }

    private bool IsFieldSerialized(FieldInfo field)
    {
        return field.IsPublic || 
               field.GetCustomAttributes(typeof(SerializeField), false).Length > 0;
    }

    private void ClearDisplay()
    {
        objectNameText.text = "No Object Detected";
        componentDataText.text = "";
    }
}