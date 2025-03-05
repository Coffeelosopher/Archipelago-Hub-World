#!/bin/bash

# URL of the repository
repoUrl="https://gitlab.rlp.net/top/25s/hub-world/game-hub-world.git"

# Folder where the repo gets cloned to
targetDir="Archipelago"

# Clone repository with blob filtering and no checkout so no files are downloaded
echo "Cloning repository..."
git clone --filter=blob:none --no-checkout "$repoUrl" "$targetDir" --branch dev-ArchiHelper #TODO: REMOVE FOR RELEASE

# Navigate to the cloned repository
cd "$targetDir" || exit

# Initialize sparse checkout with --no-cone for .gitignore-like behavior
echo "Initializing sparse checkout..."
git sparse-checkout init --no-cone

# Configure sparse checkout: avoid checkout of /Assets/UserContent/
echo "Configuring sparse checkout..."
git sparse-checkout set "/*" "!/Assets/UserContent/"

# Reapply sparse-checkout settings
echo "Reapplying sparse-checkout settings..."
git sparse-checkout reapply

# Checkout the selected files (start downloading the remaining repo)
echo "Checking out files..."
git checkout

echo "Git operations completed."
