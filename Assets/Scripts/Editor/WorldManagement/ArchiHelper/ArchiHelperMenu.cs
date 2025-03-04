using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.SceneTemplate;
using System.Collections.Generic;
using System.Threading.Tasks;


public class ArchiHelperMenu : EditorWindow
{
    /// <summary>
    /// Menu has multiple Pages:
    /// Login: User enters his Username (inf4201) and presses login (no password)
    /// Main: User can select "create new world", "download worlds", "upload my worlds", "delete my worlds"
    /// -> "create new world"-page has a textfield for the world name and a button to create the world and modes
    /// -> "download worlds"-page has a world list browser
    /// -> "upload my worlds"-shows current working changes and allows to upload them
    /// -> "delete my worlds"-shows a list of worlds and allows to delete them (from repo)
    ///
    /// All Pages have a Login info bord at the top showing the current user and a logout button
    /// </summary>
    [SerializeField]
    private VisualTreeAsset m_VisualTreeAsset;
    
    

    [MenuItem("Tools/ArchiHelperMenu")]
    public static void ShowArchiHelper()
    {
        ArchiHelperMenu wnd = GetWindow<ArchiHelperMenu>();
        wnd.titleContent = new GUIContent("ArchiHelper");
    }
    
    
    /// <summary>
    /// Contains all scene templates that can be used to create new levels.
    /// </summary>
    private List<SceneTemplateAsset> sceneTemplates = new List<SceneTemplateAsset>();
    
    private VisualElement gRoot;
    

    private string projectName = string.Empty;

    
    private string gUsername = "";
    //0 = empty, 1 = My Worlds, 2 = Create World, 3 = Download Worlds, 4 = Sync/Publish Worlds
    private int gCurrentPageIndex = 0;
    private VisualElement gPageContainer;

    public void CreateGUI()
    {
        VisualElement root = rootVisualElement;
        gRoot = root;
        m_VisualTreeAsset.CloneTree(root);
        var styleSheetPath = "Assets/Scripts/Editor/WorldManagement/ArchiHelper/ArchiHelperMenu.uss";
        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(styleSheetPath);
        if (!root.styleSheets.Contains(styleSheet))
        {
            root.styleSheets.Add(styleSheet);
        }
        
        CreateUserBanner(root);

        gPageContainer = new VisualElement();
        gPageContainer.AddToClassList("pageContainer");
        
        CreateMenu(root);
        
        root.Add(gPageContainer);
        
        
    }


    

#region UserBanner
private void CreateUserBanner(VisualElement root)
{

    var userLabel = new Label();
    string loginButtonText = "";
    var loginButton = new Button();
    var userInfoBox = root.Q<VisualElement>(name: "userInfoBox");
    
    if (string.IsNullOrEmpty(AppDataManager.GetUsername()))
    {
        Debug.Log("No username found in login.json.");
        userLabel = new Label("Hello");
        
        var usernameInput = new TextField();
        usernameInput.AddToClassList("loginInputField");
        
        SetPlaceholderText(usernameInput, "inf####");
        
        loginButton.text = "Login";
        loginButton.clicked += () =>
        {
            AppDataManager.Login(usernameInput.text);
            reloadArchiHelper(root);

        };
        
        userLabel.AddToClassList("hellouserlabel");
        userInfoBox.Add(userLabel);
        
        userInfoBox.Add(usernameInput);
 
        loginButton.AddToClassList("loginButton");
        userInfoBox.Add(loginButton);
    }
    else
    {
        userLabel = new Label("Hello " + AppDataManager.GetUsername() + "!");
        loginButton.text = "Logout";
        loginButton.clicked += () =>
        {
            AppDataManager.Logout();
            reloadArchiHelper(root);
        };
        userLabel.AddToClassList("hellouserlabel");
        userInfoBox.Add(userLabel);

        loginButton.AddToClassList("loginButton");
        userInfoBox.Add(loginButton);
    }


}
//creates a placeholder text for the provided textfield
public void SetPlaceholderText( TextField textField, string placeholder)
{
    string placeholderClass = TextField.ussClassName + "__placeholder";

    onFocusOut();
    textField.RegisterCallback<FocusInEvent>(evt => onFocusIn());
    textField.RegisterCallback<FocusOutEvent>(evt => onFocusOut());

    void onFocusIn()
    {
        if (textField.ClassListContains(placeholderClass))
        {
            textField.value = string.Empty;
            textField.RemoveFromClassList(placeholderClass);
        }
    }

    void onFocusOut()
    {
        if (string.IsNullOrEmpty(textField.text))
        {
            textField.SetValueWithoutNotify(placeholder);
            textField.AddToClassList(placeholderClass);
        }
    }
}

private void reloadArchiHelper(VisualElement root)
{
    root.Clear();
    CreateGUI();
}

#endregion

#region Menu

private void CreateMenu(VisualElement root)
{
    var menu = new VisualElement();
    menu.AddToClassList("menu");
    root.Add(menu);
    
    var menubar1 = new VisualElement();
    var menubar2 = new VisualElement();
    
    menubar1.AddToClassList("submenu");
    menubar2.AddToClassList("submenu");
    
    menu.Add(menubar1);
    menu.Add(menubar2);

    var myWorldsButton = new Button();
    myWorldsButton.text = "My Worlds";
    myWorldsButton.AddToClassList("menuButton");
    myWorldsButton.clicked += () => menuButtonHandler(1, myWorldsButton);
    menubar1.Add(myWorldsButton);

    var createWorldButton = new Button();
    createWorldButton.text = "Create World";
    createWorldButton.AddToClassList("menuButton");
    createWorldButton.clicked += () => menuButtonHandler(2, createWorldButton);
    menubar1.Add(createWorldButton);

    var downloadWorldsButton = new Button();
    downloadWorldsButton.text = "Download Worlds";
    downloadWorldsButton.AddToClassList("menuButton");
    downloadWorldsButton.clicked += () => menuButtonHandler(3, downloadWorldsButton);
    menubar2.Add(downloadWorldsButton);

    var publishWorldsButton = new Button();
    publishWorldsButton.text = "Sync/Publish Worlds";
    publishWorldsButton.AddToClassList("menuButton");
    publishWorldsButton.clicked += () => menuButtonHandler(4, publishWorldsButton);
    menubar2.Add(publishWorldsButton);
}
private void menuButtonHandler(int menuID, Button sender)
{
    gCurrentPageIndex = menuID;
    
    foreach (var child in sender.parent.parent.Children())
    {
        foreach (var grandChild in child.Children())
        {
            if (grandChild is Button button)
            {
                button.RemoveFromClassList("selectedMenuButton");
                button.AddToClassList("menuButton");
            }
        }
    }
    
    sender.AddToClassList("selectedMenuButton");
    sender.RemoveFromClassList("menuButton");
    
    RefreshPage();

}


private void RefreshPage()
{
    gPageContainer.Clear();
    GitManager.getOnlineWorlds();
    AppDataManager.GetLocalWorlds();
    switch (gCurrentPageIndex)
    {
        case 1:
            CreateMyWorldsPage(gPageContainer);
            break;
        case 2:
            CreateCreateWorldPage(gPageContainer);
            break;
        case 3:
            CreateDownloadWorldsPage(gPageContainer);
            break;
        case 4:
            CreateSyncWorldsPage(gPageContainer);
            break;
        default:
            break;
    }
    
}

private async void refreshButtonClicked(Button button)
{
    button.style.width = new Length(100, LengthUnit.Percent);
    button.text = "Refreshing...";
    await Task.Yield();
    refreshAsync(button);
}

private async Task refreshAsync(Button button)
{
    Debug.Log("calling refresh");
    await GitManager.SparseRefreshRepoAsync();
    button.text = "\u21BB Refresh";
    button.style.width = new Length(30, LengthUnit.Percent);
    Debug.Log("Refreshed");
}



private void CreateMyWorldsPage(VisualElement page)
{
    var header = new VisualElement();
    header.AddToClassList("pageHeader");
    page.Add(header);
    
    
    var refreshButton = new Button();
    refreshButton.text = "\u21BB Refresh";
    refreshButton.AddToClassList("refreshButton");
    refreshButton.clicked += () => refreshButtonClicked(refreshButton);
    header.Add(refreshButton);
    
    var localLabel = new Label("Local:");
    localLabel.AddToClassList("onOffTypeLabel");
    page.Add(localLabel);
    
    var myWorldsList = new VisualElement();
    myWorldsList.AddToClassList("worldList");
    page.Add(myWorldsList);
    
    fetchWorldsList(myWorldsList);
    
    var remoteLabel = new Label("Online Available:");
    remoteLabel.AddToClassList("onOffTypeLabel");
    page.Add(remoteLabel);
    
    var onlineWorldsList = new VisualElement();
    onlineWorldsList.AddToClassList("worldList");
    page.Add(onlineWorldsList);

    fetchWorldsListOnline(onlineWorldsList);
}
private void fetchWorldsList(VisualElement list)
{
    var AppDataM = new AppDataManager();
    List<string>  myWorlds = AppDataM.GetMyLocalWorlds();
    foreach (string worldName in myWorlds)
    {
        var worldentry = new VisualElement();
        var label = new Label(worldName);
        var uploadButton = new Button();
        
        worldentry.AddToClassList("worldEntry");
        uploadButton.AddToClassList("uploadButton");
        
        uploadButton.text = "\u2191";
        label.text = worldName;
        worldentry.Add(label);
        list.Add(worldentry);
    }
}

private void fetchWorldsListOnline(VisualElement list)
{
    var AppDataM = new AppDataManager();
    List<string>  myWorlds = AppDataM.GetMyOnlineWorlds();
    foreach (string worldName in myWorlds)
    {
        var worldentry = new VisualElement();
        var label = new Label(worldName);
        var downloadButton = new Button();
        
        worldentry.AddToClassList("worldEntry");
        downloadButton.AddToClassList("downloadButton");
        
        downloadButton.text = "\u2193";
        label.text = worldName;
        worldentry.Add(label);
        worldentry.Add(downloadButton);
        list.Add(worldentry);
        
        downloadButton.clicked += () => downloadWorld(worldName);
        
    }
}
private void downloadWorld(string worldName)
{
    var GitM = new GitManager();
    GitM.downloadWorld(AppDataManager.GetUsername(), worldName);
    reloadArchiHelper(gRoot);
    
    AssetDatabase.Refresh();
}



private void CreateCreateWorldPage(VisualElement page)
{
    LoadSceneTemplates();
    
    var createWorldLabel = new Label("Create World");
    createWorldLabel.AddToClassList("pageTitle");
    page.Add(createWorldLabel);
    
    
    var projectNameInput = new TextField();
    projectNameInput.AddToClassList("projectNameInput");
    projectNameInput.RegisterValueChangedCallback(evt => projectName = evt.newValue);
    page.Add(projectNameInput);
    
    foreach (SceneTemplateAsset template in sceneTemplates)
    {
        var button = new Button(() =>
        {
            if (!string.IsNullOrEmpty(projectName))
            {
                var createWorldProcess = new CreateWorldProcess();
                createWorldProcess.InstantiateSceneTemplate(template, projectName);
            }
            else
            {
                EditorUtility.DisplayDialog("Error", "Please enter a project name before creating the scene.", "OK");
            }
        })
        {
            text = $"Create {template.name} Game"
        };
        button.style.width = new Length(90, LengthUnit.Percent);
        button.style.height = 50;
        button.AddToClassList("sceneTemplateButton");
        page.Add(button);
        page.Add(new VisualElement { style = { height = 10 } }); // Add spacing between buttons
    }
}

private void LoadSceneTemplates()
{
    sceneTemplates.Clear();
    string[] guids = AssetDatabase.FindAssets("t:SceneTemplateAsset", new[] { "Assets/CoreLevels" });

    foreach (string guid in guids)
    {
        string assetPath = AssetDatabase.GUIDToAssetPath(guid);
        SceneTemplateAsset template = AssetDatabase.LoadAssetAtPath<SceneTemplateAsset>(assetPath);
        if (template != null)
        {
            sceneTemplates.Add(template);
        }
    }
}


private void CreateDownloadWorldsPage(VisualElement page)
{
    
    var downloadWorldsLabel = new Label("Download Worlds");
    downloadWorldsLabel.AddToClassList("pageTitle");
    page.Add(downloadWorldsLabel);
    
    var downloadWorldsList = new VisualElement();
    downloadWorldsList.AddToClassList("worldList");
    page.Add(downloadWorldsList);

    
    var downloadWorldsListButton = new Button();
    downloadWorldsListButton.text = "Refresh";
    downloadWorldsListButton.AddToClassList("worldListButton");
    downloadWorldsListButton.clicked += () => Debug.Log("Refresh");
    downloadWorldsList.Add(downloadWorldsListButton);
}





private void CreateSyncWorldsPage(VisualElement page)
{
    var header = new VisualElement();
    header.AddToClassList("pageHeader");
    page.Add(header);
    
    
    var refreshButton = new Button();
    refreshButton.text = "\u21BB Refresh";
    refreshButton.AddToClassList("refreshButton");
    refreshButton.clicked += () => refreshButtonClicked(refreshButton);
    header.Add(refreshButton);
    
    //var localLabel = new Label("Not Uploaded yet:");
    var localLabel = new Label("Upload worlds:");
    localLabel.AddToClassList("onOffTypeLabel");
    page.Add(localLabel);
    
    var myWorldsList = new VisualElement();
    myWorldsList.AddToClassList("worldList");
    page.Add(myWorldsList);
    
    fetchWorldsListUpload(myWorldsList);
    
    var remoteLabel = new Label("Online Worlds:");
    remoteLabel.AddToClassList("onOffTypeLabel");
    page.Add(remoteLabel);
    
    var onlineWorldsList = new VisualElement();
    onlineWorldsList.AddToClassList("worldList");
    page.Add(onlineWorldsList);
    
    FetchWorldsListUpdatable(onlineWorldsList);
    
    
    
    
    
}

private void fetchWorldsListUpload(VisualElement list)
{
    string[] worldFolders = AssetDatabase.GetSubFolders($"Assets/UserContent/{AppDataManager.GetUsername()}");
    foreach (string folder in worldFolders)
    {
        string worldName = folder.Substring(folder.LastIndexOf('/') + 1);
        var worldentry = new VisualElement();
        var label = new Label(worldName);
        var uploadButton = new Button();
        
        worldentry.AddToClassList("worldEntry");
        uploadButton.AddToClassList("uploadButton");
        
        uploadButton.clicked += () => publishNewWorld(worldName);
        
        uploadButton.text = "\u2191";
        label.text = worldName;
        worldentry.Add(label);
        worldentry.Add(uploadButton);
        
        list.Add(worldentry);
    }
}

private void FetchWorldsListUpdatable(VisualElement list)
{
    var appDataM = new AppDataManager();
    List<string>  myWorlds = appDataM.GetALLMyOnlineWorlds();
    List<string>  myWorldsLocal = appDataM.GetMyLocalWorlds();
    
    //debug myWorldsLocal contains
    foreach (var myWorld in myWorldsLocal)
    {
        Debug.LogError("MyWorldLocal: " + myWorld);
    }
    
    foreach (string worldName in myWorlds)
    {
        var worldentry = new VisualElement();
        var label = new Label(worldName);
        var updateButton = new Button();
        var deleteButton = new Button();
        
        worldentry.AddToClassList("worldEntry");
        deleteButton.AddToClassList("deleteButton");
        updateButton.AddToClassList("uploadButton");
        
        updateButton.text = "\u21BB";
        deleteButton.text = "X";
        label.text = worldName;
        worldentry.Add(label);
        if (myWorldsLocal.Contains(worldName))
        {
            worldentry.Add(updateButton);
            worldentry.Add(deleteButton);
        }

        
        list.Add(worldentry);
        
        deleteButton.clicked += () => deleteWorld(worldName);
        updateButton.clicked += () => updateWorld(worldName);
        
    }
}

private void updateWorld(string worldname)
{
    var GitM = new GitManager();
    GitM.uploadupdateWorld(AppDataManager.GetUsername(), worldname);
    reloadArchiHelper(gRoot);
}

private void publishNewWorld(string worldname)
{
    var GitM = new GitManager();
    GitM.uploadupdateWorld(AppDataManager.GetUsername(), worldname);
    reloadArchiHelper(gRoot);
}

private void deleteWorld(string worldname)
{
    var GitM = new GitManager();
    GitM.deleteWorld(AppDataManager.GetUsername(), worldname);
    string path = $"Assets/UserContent/{AppDataManager.GetUsername()}/{worldname}";
    AssetDatabase.DeleteAsset(path);
    AssetDatabase.Refresh();
    
    
    reloadArchiHelper(gRoot);
}


#endregion


}
