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
    [Header("Inspection Settings")] public float maxInspectionDistance = 30f;
    public LayerMask inspectionLayer;
    public KeyCode inspectKey = KeyCode.Mouse1;

    public List<string> excludedComponents = new List<string>
    {
        "Transform",
        "MeshRenderer",
        "Player",
        "Collider",
        "AudioSource",
    };

    [Header("Scale Manipulation")] public KeyCode scaleManipulationKey = KeyCode.O;
    public float scaleMultiplier = 1.1f;

    [Header("UI References")] public GameObject inspectionPanel;
    public GameObject tooltipPanel;
    public GameObject scrollAreaContent;

    
    //public GameObject pathPanel;
    //public Text objectNameText;
    //public Text componentDataText;
    //public Text prefabHierarchyPathText;
    public Text prefabBrowserPathText;
    public GameObject collapsiblePrefab;
    

    private Camera playerCamera;
    private CameraFirstPerson firstPersonCam;
    private bool isInspecting;
    private GameObject lastInspectedObject;
    

    private GameObject currentInspectedObject; // Tracks the currently inspected object

    // Caches for reflection info (avoid re-reflecting each frame)
    private static Dictionary<Type, FieldInfo[]> fieldCache = new Dictionary<Type, FieldInfo[]>();
    private static Dictionary<Type, PropertyInfo[]> propertyCache = new Dictionary<Type, PropertyInfo[]>();

    private bool isNavigating;

    [Header("Script References")]
    public magnifierController magnifierController;
    public ToolSwitcher toolSwitcher;
    void Start()
    {
        playerCamera = Camera.main;
        inspectionPanel.SetActive(false);
        tooltipPanel.SetActive(false);
        firstPersonCam = playerCamera.GetComponent<CameraFirstPerson>();
    }

    void Update()
    {
        HandleInspectionInput();

        if (Input.GetKeyDown(KeyCode.C))
        {
            CopyToClipboard(prefabBrowserPathText.text);
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            StopInspection();
        }
        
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
        if (magnifierController.magnifierON || magnifierController.lockMagnifierON)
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
        tooltipPanel.SetActive(true);
        toolSwitcher.enabled = false;
    }

    private void StopInspection()
    {
        isInspecting = false;
        inspectionPanel.SetActive(false);
        tooltipPanel.SetActive(false);
        lastInspectedObject = null;
        toolSwitcher.enabled = true; 
    }

    private void UpdateInspection()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxInspectionDistance, inspectionLayer))
        {
            GameObject inspectedObject = hit.collider.gameObject;
            currentInspectedObject = inspectedObject; // Update current inspected object
            if (inspectedObject != lastInspectedObject)
            {
                DisplayObjectInfo(inspectedObject);
                lastInspectedObject = inspectedObject;
            }
        }
        else
        {
            currentInspectedObject = null; // Clear when not inspecting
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

    private void DisplayObjectInfo(GameObject target)
    {
        //objectNameText.text = target.name;

#if UNITY_EDITOR
        prefabBrowserPathText.text = GetProjectLocation(target);
#endif

        //prefabHierarchyPathText.text = GetHierarchyPath(target);
        //if(prefabHierarchyPathText.text != "" || prefabHierarchyPathText.text != "") pathPanel.SetActive(true);

        StringBuilder sb = new StringBuilder();
        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        Component[] components = target.GetComponents<Component>();
        
        //clear the scrollAreaContent before adding new collapsibles
        foreach (Transform child in scrollAreaContent.transform)
        {
            Destroy(child.gameObject);
        }
        
        //new method which fills the scrollContentArea with collabsiple prefabs and append the data to them

        foreach (Component component in components)
        {
            if (excludedComponents.Contains(component.GetType().Name))
                continue;

            GameObject collapsible = Instantiate(collapsiblePrefab, scrollAreaContent.transform, false);

            
            var headerTextTransform = collapsible.transform.Find("HeaderButton/HeaderText");
            if(headerTextTransform != null)
            {
                TMP_Text headerTMP = headerTextTransform.GetComponent<TMP_Text>();
                if(headerTMP != null)
                    headerTMP.text = component.GetType().Name;
                else
                    Debug.LogError("TMP_Text component not found on HeaderText.");
            }
            else
            {
                Debug.LogError("HeaderText not found. Check the hierarchy path.");
            }

            
        }
    }

    private bool IsFieldSerialized(FieldInfo field)
    {
        return field.IsPublic || field.GetCustomAttributes(typeof(SerializeField), false).Length > 0;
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
            {
                return assetPath;
            }
        }
#endif
        return "Prefab not found.";
    }

    private void ClearDisplay()
    {
        prefabBrowserPathText.text = "";
        foreach (Transform child in scrollAreaContent.transform)
        {
            Destroy(child.gameObject);
        }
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