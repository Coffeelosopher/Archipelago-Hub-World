using UnityEngine;

public class ToolSwitcher : MonoBehaviour
{
    [Header("Tools")]
    public GameObject magnifier;
    public GameObject compass;
    
    [Header("Script References")]
    //public GameObject inspectionManager; 
    public MagnifyingGlass inspectionScript;
    
    private int currenttoolIndex = 0;
    private readonly int totaltools = 2;

    void Start()
    {
        // Initialize with first tool active
        SetActivetool(currenttoolIndex);
    }

    void Update()
    {
        // Keyboard input handling with switch case
        if (Input.inputString.Length > 0)
        {
            switch (Input.inputString[0])
            {
                case '1':
                    SetActivetool(0);
                    break;
                case '2':
                    SetActivetool(1);
                    break;
            }
        }

        // Mouse wheel handling
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0) Cycletool(1);
        else if (scroll < 0) Cycletool(-1);
    }

    void Cycletool(int direction)
    {
        int newIndex = currenttoolIndex + direction;

        // Handle wrap-around
        if (newIndex >= totaltools) newIndex = 0;
        else if (newIndex < 0) newIndex = totaltools - 1;

        SetActivetool(newIndex);
    }

    void SetActivetool(int toolIndex)
    {
        // Update current index
        currenttoolIndex = toolIndex;

        // Switch case for tool activation
        switch (toolIndex)
        {
            case 0:
                compass.SetActive(false);
                magnifier.SetActive(true);
                inspectionScript.enabled = true;
                break;
            case 1:
                compass.SetActive(true);
                magnifier.SetActive(false);
                inspectionScript.enabled = false;
                break;
            default:
                Debug.LogError("Invalid tool index");
                break;
        }
    }
}