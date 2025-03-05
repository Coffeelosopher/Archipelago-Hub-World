$repoUrl = "https://gitlab.rlp.net/top/25s/hub-world/game-hub-world.git"

# Folder where Repo gets cloned to
$targetDir = "Archipelago"

# Start Clone with filter blob:none and no checkout so no files get downloaded
Write-Host "Cloning repository..."
git clone --filter=blob:none --no-checkout $repoUrl $targetDir --branch dev-ArchiHelper #TODO: REMOVE FOR RELEASE

# Navigate to the cloned repository
Set-Location -Path $targetDir

# Initialize sparse checkout with --no-cone to enable .gitignore like behaviour
Write-Host "Initializing sparse checkout..."
git sparse-checkout init --no-cone

# Avoid checkout of /Assets/UserContent/
Write-Host "Configuring sparse-checkout..."
git sparse-checkout set "/*" "!/Assets/UserContent/"

# Reapply sparse-checkout settings
Write-Host "Reapplying sparse-checkout settings..."
git sparse-checkout reapply

# Checkout the selected files (starting download of the remaining Repo)
Write-Host "Checking out files..."
git checkout

Write-Host "Git operations completed."
