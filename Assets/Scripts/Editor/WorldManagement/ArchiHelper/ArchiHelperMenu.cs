using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.SceneTemplate;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Global;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;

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
        [SerializeField] private VisualTreeAsset m_VisualTreeAsset;



        [MenuItem("Tools/ArchiHelperMenu")]
        public static void ShowArchiHelper()
        {
            ArchiHelperMenu wnd = GetWindow<ArchiHelperMenu>();
            wnd.titleContent = new GUIContent("ArchiHelper");
        }


        /// <summary>
        /// Contains all scene templates that can be used to create new levels.
        /// </summary>
        internal List<SceneTemplateAsset> sceneTemplates;
        private VisualElement gRoot;
        private string projectName = string.Empty;
        private bool usingSparse = false;

        //0 = empty, 1 = My Worlds, 2 = Create World, 3 = Download Worlds, 4 = Sync/Publish Worlds
        private int gCurrentPageIndex;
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

            GitManager.InitAppdata();

            CheckSparse();
            
            gCurrentPageIndex = int.Parse(AppDataManager.ConfigReader("selectedPage"));


            CreateUserBanner(root);

            gPageContainer = new VisualElement();
            gPageContainer.AddToClassList("pageContainer");

            // Check if the user is logged in
            if (!string.IsNullOrEmpty(AppDataManager.ConfigReader("username")))
            {
                CreateMenu(root);
            }

            root.Add(gPageContainer);

            RefreshPage();


        }
        
        private void CheckSparse()
        {
            usingSparse = File.Exists(".git/info/sparse-checkout");
        }




        #region UserBanner

        private void CreateUserBanner(VisualElement root)
        {

            Label userLabel;
            var loginButton = new Button();
            var userInfoBox = root.Q<VisualElement>(name: "userInfoBox");

            if (string.IsNullOrEmpty(AppDataManager.ConfigReader("username")))
            {
                userLabel = new Label("Hello");

                var usernameInput = new TextField();
                usernameInput.AddToClassList("loginInputField");

                SetPlaceholderText(usernameInput, "inf####");

                loginButton.text = "Login";
                loginButton.clicked += () =>
                {
                    AppDataManager.Login(usernameInput.text);
                    ReloadArchiHelper(root);

                };

                userLabel.AddToClassList("hellouserlabel");
                userInfoBox.Add(userLabel);

                userInfoBox.Add(usernameInput);

                loginButton.AddToClassList("loginButton");
                userInfoBox.Add(loginButton);
            }
            else
            {
                userLabel = new Label("Hello " + AppDataManager.ConfigReader("username") + "!");
                loginButton.text = "Logout";
                loginButton.clicked += () =>
                {
                    AppDataManager.Logout();
                    ReloadArchiHelper(root);
                };
                userLabel.AddToClassList("hellouserlabel");
                userInfoBox.Add(userLabel);

                loginButton.AddToClassList("loginButton");
                userInfoBox.Add(loginButton);
            }


        }

//creates a placeholder text for the provided textfield
        public void SetPlaceholderText(TextField textField, string placeholder)
        {
            string placeholderClass = TextField.ussClassName + "__placeholder";

            OnFocusOut();
            textField.RegisterCallback<FocusInEvent>(evt => OnFocusIn());
            textField.RegisterCallback<FocusOutEvent>(evt => OnFocusOut());

            void OnFocusIn()
            {
                if (textField.ClassListContains(placeholderClass))
                {
                    textField.value = string.Empty;
                    textField.RemoveFromClassList(placeholderClass);
                }
            }

            void OnFocusOut()
            {
                if (string.IsNullOrEmpty(textField.text))
                {
                    textField.SetValueWithoutNotify(placeholder);
                    textField.AddToClassList(placeholderClass);
                }
            }
        }

        private void ReloadArchiHelper(VisualElement root)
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
            if (!usingSparse)
            {
                menubar2.style.display = DisplayStyle.None;
            }



            menu.Add(menubar1);
            menu.Add(menubar2);

            var myWorldsButton = new Button();
            myWorldsButton.text = "My Worlds";
            myWorldsButton.AddToClassList("menuButton");
            myWorldsButton.clicked += () => MenuButtonHandler(1, myWorldsButton);
            menubar1.Add(myWorldsButton);

            var createWorldButton = new Button();
            createWorldButton.text = "Create";
            createWorldButton.AddToClassList("menuButton");
            createWorldButton.clicked += () => MenuButtonHandler(2, createWorldButton);
            menubar1.Add(createWorldButton);


            var downloadWorldsButton = new Button();
            downloadWorldsButton.text = "Download";
            downloadWorldsButton.AddToClassList("menuButton");
            downloadWorldsButton.clicked += () => MenuButtonHandler(3, downloadWorldsButton);
            menubar2.Add(downloadWorldsButton);

            var publishWorldsButton = new Button();
            publishWorldsButton.text = "Upload";
            publishWorldsButton.AddToClassList("menuButton");
            publishWorldsButton.clicked += () => MenuButtonHandler(4, publishWorldsButton);
            menubar2.Add(publishWorldsButton);

        }

        private void MenuButtonHandler(int menuID, Button sender)
        {
            gCurrentPageIndex = menuID;
            AppDataManager.SetCurrentPage(menuID); //save the current page to the config file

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
            AppDataManager.WriteLocalWorldsToJson();

            if (!usingSparse && gCurrentPageIndex >= 3)
            {
                gCurrentPageIndex = 1;
            }
            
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
            }

        }



        private void AddHubButton(VisualElement page)
        {
            var header = new VisualElement();
            header.AddToClassList("pageHeader");
            page.Add(header);


            var backToHubButton = new Button();
            backToHubButton.AddToClassList("backToHubButton");
            backToHubButton.clicked += () => BackToHubButtonClicked(backToHubButton);
            
            var container = new VisualElement();
            container.AddToClassList("backToHubContainer");
            
            var text = new Label("Back to Hub");
            text.AddToClassList("backToHubText");
            container.Add(text);
            
            var image = new Image();
            image.image = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Scripts/Editor/WorldManagement/ArchiHelper/Assets/islands.png");
            image.AddToClassList("backToHubImage");
            container.Add(image);
            
            backToHubButton.Add(container);
            header.Add(backToHubButton);
        }
        
        
        
        private async void BackToHubButtonClicked(Button button)
        {
            await Task.Yield();
            await Task.Delay(200);
            EditorSceneManager.SaveOpenScenes();

            // Load the SampleScene
            EditorSceneManager.OpenScene(Manager.mainHubPath, OpenSceneMode.Single);
        }

        private async Task RefreshAsync(Button button)
        {
            await GitManager.SparseRefreshRepoAsync();
            button.text = "\u21BB Refresh";
            button.style.width = new Length(30, LengthUnit.Percent);
        }



        private void CreateMyWorldsPage(VisualElement page)
        {
            AddHubButton(page);

            var buttonContainer = new VisualElement();
            buttonContainer.AddToClassList("buttonContainer");
            page.Add(buttonContainer);

            var localLabel = new Label("Local:");
            localLabel.AddToClassList("onOffTypeLabel");
            buttonContainer.Add(localLabel);

            var scrollView = new ScrollView();
            scrollView.AddToClassList("worldListScrollView");
            page.Add(scrollView);

            var myWorldsList = new VisualElement();
            myWorldsList.AddToClassList("worldList");
            scrollView.Add(myWorldsList);

            FetchMyWorldsList(myWorldsList);

            var remoteLabel = new Label("Online Available:");
            remoteLabel.AddToClassList("onOffTypeLabel");
            buttonContainer.Add(remoteLabel);

            var onlineWorldsList = new VisualElement();
            onlineWorldsList.AddToClassList("worldList");
            page.Add(onlineWorldsList);

            FetchMyWorldsListOnline(onlineWorldsList);
        }

        private void FetchMyWorldsList(VisualElement list)
        {
            var appDataM = new AppDataManager();
            List<string> myWorlds = appDataM.GetMyLocalWorlds();
            foreach (string worldName in myWorlds)
            {
                var worldentry = new VisualElement();
                var label = new Label(worldName);
                

                worldentry.AddToClassList("worldEntry");
                
                var openButton = new Button();
                openButton.AddToClassList("openButton");
                openButton.text = "\u25b6";
                
                openButton.clicked += () =>
                {
                    EditorSceneManager.SaveOpenScenes();
                    EditorSceneManager.OpenScene($"Assets/UserContent/{AppDataManager.ConfigReader("username")}/{worldName}/{worldName}.unity", OpenSceneMode.Single);
                };
                
                
                
                
                var editIslandButton = new Button();
                string islandFile = $"Assets/UserContent/{AppDataManager.ConfigReader("username")}/{worldName}/Island/{worldName}_Island.unity";
                string islandFileF = $"Assets/UserContent/{AppDataManager.ConfigReader("username")}/{worldName}/{worldName}.unity";
                

                if (File.Exists(islandFile))
                {
                    editIslandButton.AddToClassList("editIslandButtonExisting");
                    editIslandButton.clicked += () =>
                    {
                        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                        EditorSceneManager.OpenScene(islandFile, OpenSceneMode.Single);
                        
                        // IslandPreviewWindow window = new IslandPreviewWindow();
                        // window.Show();
                    };
                    
                }
                else
                { 
                    editIslandButton.AddToClassList("editIslandButton");
                    editIslandButton.clicked += () =>
                    {
                     
                        
                        
                        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                        
                        IslandPreviewWindow window = new IslandPreviewWindow();
                        
                        window.OnSceneSelectedCallback(islandFileF);
                        
                        AssetDatabase.Refresh();
                        
                        EditorSceneManager.OpenScene(islandFile, OpenSceneMode.Single);
                        
                        window.Show();
                    };
                }
                
                var image = new Image();
                image.image = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Scripts/Editor/WorldManagement/ArchiHelper/Assets/island.png");
                image.AddToClassList("editIslandImage");
                editIslandButton.Add(image);
                

                
                
                
                
                
                label.text = worldName;
                worldentry.Add(label);
                worldentry.Add(editIslandButton);
                worldentry.Add(openButton);
                list.Add(worldentry);
            }
        }

        private void FetchMyWorldsListOnline(VisualElement list)
        {
            var appDataM = new AppDataManager();
            List<string> myWorlds = appDataM.GetMyOnlineWorlds();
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

                downloadButton.clicked += () => DownloadMyWorld(worldName);

            }
        }

        private void DownloadMyWorld(string worldName)
        {
            var gitM = new GitManager();
            gitM.DownloadWorld(AppDataManager.ConfigReader("username"), worldName);
            ReloadArchiHelper(gRoot);

            AssetDatabase.Refresh();
        }



        private void CreateCreateWorldPage(VisualElement page)
        {
            LoadSceneTemplates();
            

            
            
            AddHubButton(page);

            var createWorldLabel = new Label("Create World from Template");
            createWorldLabel.AddToClassList("pageTitle");
            page.Add(createWorldLabel);


            var projectNameInput = new TextField();
            projectNameInput.AddToClassList("projectNameInput");
            projectNameInput.RegisterValueChangedCallback(evt => projectName = evt.newValue);
            SetPlaceholderText(projectNameInput, "Project Name");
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
                        EditorUtility.DisplayDialog("Error", "Please enter a project name before creating the scene.",
                            "OK");
                    }
                })
                {
                    text = $"{template.name}"
                };
                button.AddToClassList("createFromTemplateButton");
                page.Add(button);
                page.Add(new VisualElement { style = { height = 10 } }); // Add spacing between buttons
            }
        }

        private void LoadSceneTemplates()
        {
            if(sceneTemplates == null) sceneTemplates = new List<SceneTemplateAsset>();
            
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
            var header = new VisualElement();
            header.AddToClassList("pageHeader");
            //page.Add(header);

            var refreshButton = new Button();
            refreshButton.text = "\u21BB Refresh";
            refreshButton.AddToClassList("refreshButton");
            refreshButton.clicked += () => BackToHubButtonClicked(refreshButton);
            //header.Add(refreshButton);

            var localLabel = new Label("User Worlds");
            localLabel.AddToClassList("onOffTypeLabel");
            page.Add(localLabel);

            var usernameList = new VisualElement();
            usernameList.AddToClassList("userList");
            page.Add(usernameList);

            UserNameList(usernameList);
        }

        private void UserNameList(VisualElement page)
        {
            var appDataM = new AppDataManager();
            List<string> usernames = appDataM.GetAllUsernames();

            foreach (string username in usernames.Except(new List<string> { AppDataManager.ConfigReader("username") }))            {
                var userEntryContainer = new VisualElement();
                userEntryContainer.AddToClassList("userEntryContainer");

                var userButton = new Button();
                userButton.text = username;
                userButton.AddToClassList("userButton");
                userEntryContainer.Add(userButton);

                var worldList = new VisualElement();
                worldList.AddToClassList("worldListCollapsible");
                worldList.style.display = DisplayStyle.None;
                userEntryContainer.Add(worldList);

                userButton.clicked += () => ToggleWorldList(username, worldList);

                page.Add(userEntryContainer);
            }
        }

        private void ToggleWorldList(string username, VisualElement worldList)
        {
            if (worldList.style.display == DisplayStyle.None)
            {
                if (worldList.childCount == 0)
                {
                    PopulateWorldList(username, worldList);
                }

                worldList.style.display = DisplayStyle.Flex;
            }
            else
            {
                worldList.style.display = DisplayStyle.None;
            }
        }

        private void PopulateWorldList(string username, VisualElement worldList)
        {
            var appDataM = new AppDataManager();
            List<string> myWorlds = appDataM.GetFromSpecificUser(username);

            foreach (string worldName in myWorlds)
            {
                var worldEntry = new VisualElement();
                worldEntry.AddToClassList("worldEntry");

                var label = new Label(worldName);
                var downloadButton = new Button();
                downloadButton.AddToClassList("downloadButton");
                downloadButton.text = "\u2193";

                worldEntry.Add(label);
                worldEntry.Add(downloadButton);
                worldList.Add(worldEntry);

                downloadButton.clicked += () => DownloadWorld(username, worldName);
            }
        }

        private void DownloadWorld(string username, string worldName)
        {
            var GitM = new GitManager();
            GitM.DownloadWorld(username, worldName);
            ReloadArchiHelper(gRoot);

            AssetDatabase.Refresh();
        }




        private void CreateSyncWorldsPage(VisualElement page)
        {
            var header = new VisualElement();
            header.AddToClassList("pageHeader");
            //page.Add(header);


            var refreshButton = new Button();
            refreshButton.text = "\u21BB Refresh";
            refreshButton.AddToClassList("refreshButton");
            refreshButton.clicked += () => BackToHubButtonClicked(refreshButton);
            //header.Add(refreshButton);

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
            var appDataM = new AppDataManager();
            List<string> myOnlineWorlds = appDataM.GetALLMyOnlineWorlds();
            List<string> myWorldsLocal = appDataM.GetMyLocalWorlds();


            foreach (string worldName in myWorldsLocal)
            {
                if (!myOnlineWorlds.Contains(worldName))
                {
                    var worldentry = new VisualElement();
                    var label = new Label(worldName);
                    var uploadButton = new Button();
                    var localDeleteButton = new Button();

                    worldentry.AddToClassList("worldEntry");
                    uploadButton.AddToClassList("uploadButton");
                    localDeleteButton.AddToClassList("deleteButton");

                    uploadButton.clicked += () => publishNewWorld(worldName);
                    localDeleteButton.clicked += () => DeleteWorld(worldName);

                    localDeleteButton.text = "X";


                    uploadButton.text = "\u2191";
                    label.text = worldName;
                    worldentry.Add(label);


                    worldentry.Add(uploadButton);
                    worldentry.Add(localDeleteButton);


                    list.Add(worldentry);
                }
            }

        }

        private void FetchWorldsListUpdatable(VisualElement list)
        {
            var appDataM = new AppDataManager();
            List<string> myWorlds = appDataM.GetALLMyOnlineWorlds();
            List<string> myWorldsLocal = appDataM.GetMyLocalWorlds();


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

                deleteButton.clicked += () => DeleteWorld(worldName);
                updateButton.clicked += () => updateWorld(worldName);

            }
        }

        private void updateWorld(string worldname)
        {
            var GitM = new GitManager();
            GitM.UploadUpdateWorld(AppDataManager.ConfigReader("username"), worldname);
            ReloadArchiHelper(gRoot);
        }

        private void publishNewWorld(string worldname)
        {
            var GitM = new GitManager();
            GitM.UploadUpdateWorld(AppDataManager.ConfigReader("username"), worldname);
            ReloadArchiHelper(gRoot);
        }

        private void DeleteWorld(string worldname)
        {
            var gitM = new GitManager();
            gitM.DeleteWorld(AppDataManager.ConfigReader("username"), worldname);
            string path = $"Assets/UserContent/{AppDataManager.ConfigReader("username")}/{worldname}";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.Refresh();


            ReloadArchiHelper(gRoot);
        }
        #endregion
    }

