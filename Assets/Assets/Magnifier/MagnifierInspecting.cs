using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Text;
using System.Reflection;
using UnityEditor;
using UnityEditor.Search;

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
    public Text prefabHierarchyPathText;
    public Text prefabBrowserPathText;

    private Camera playerCamera;
    public bool isInspecting;
    private bool isNavigating;
    private CameraFirstPerson firstPersonCam;

    public MagnifierController magnifierController;
    
    
    void Start()
    {
        playerCamera = Camera.main;
        inspectionPanel.SetActive(false);
        firstPersonCam = playerCamera.GetComponent<CameraFirstPerson>();
    }

    void Update()
    {
        HandleInspectionInput();
       // check if user wants to copy path to clipboard 
        if (Input.GetKeyDown(KeyCode.C))
        {
            CopyToClipboard(prefabHierarchyPathText.text);
        } 
        //if user clicks left mouse button, freeze the camera movements
        if (Input.GetKeyDown(KeyCode.Mouse0) && isInspecting && !isNavigating)
        {
            isNavigating = true;
            magnifierController.lockMagnifierON = true;
            firstPersonCam.lockCamera = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Debug.Log("Navigating");
        }
        else if (Input.GetKeyDown(KeyCode.Mouse1) && isInspecting && isNavigating)
        {
            isNavigating = false;
            magnifierController.lockMagnifierON = false;
            firstPersonCam.lockCamera = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Debug.Log("Not Navigating");
        }
    }

    private void HandleInspectionInput()
    {
        if (magnifierController.magnifierON || magnifierController.lockMagnifierON){
            StartInspection();
        }
        else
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
        
        // get Hierarchy path via calling unity api with raycast hit gameobject
         prefabHierarchyPathText.text = SearchUtils.GetObjectPath(target);
         
         // get Browser path via calling unity api with raycast hit gameobject 
         //prefabBrowserPathText.text = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target);
         prefabBrowserPathText.text = AssetDatabase.GetAssetPath(target.GetInstanceID());
         
         // Get the prefab asset associated with the target object
         GameObject prefabAsset = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(target);

         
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
        prefabBrowserPathText.text = "";
        prefabHierarchyPathText.text = "";
    }
    private void CopyToClipboard(string text)
    {
        if (text != "" )
        {
            GUIUtility.systemCopyBuffer = text;
            Debug.Log($"Copied to clipboard: {text}");
        }
    }
}