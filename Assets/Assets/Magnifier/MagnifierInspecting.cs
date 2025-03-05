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
       // check if user wants to copy path to clipboard 
        if (Input.GetKeyDown(KeyCode.C))
        {
            CopyToClipboard(prefabHierarchyPathText.text);
        } 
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
        
        // get Hierarchy path via calling unity api with raycast hit gameobject
         prefabHierarchyPathText.text = SearchUtils.GetObjectPath(target);
         
         // get Browser path via calling unity api with raycast hit gameobject 
         //prefabBrowserPathText.text = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target);
         prefabBrowserPathText.text = AssetDatabase.GetAssetPath(target.GetInstanceID());
         
         // Get the prefab asset associated with the target object
         GameObject prefabAsset = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(target);

         if (prefabAsset != null)
         {
             // Ping the prefab asset in the Project window
             EditorGUIUtility.PingObject(prefabAsset);
         }
         else
         {
             Debug.Log("shits fucked");
         }
         
        StringBuilder sb = new StringBuilder();
        foreach (Component component in target.GetComponents<Component>())
        {
            if (excludedComponents.Contains(component.GetType().Name)) continue;
             
            sb.AppendLine($"<b>{component.GetType().Name}</b>");
            
            BindingFlags flags = BindingFlags.Public | 
                                BindingFlags.NonPublic | 
                                BindingFlags.Instance;
            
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