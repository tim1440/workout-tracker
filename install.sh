#!/usr/bin/env bash
# Publishes the app and adds it to your applications menu. Run again to update.
# To uninstall, delete the three paths below. Your workouts are stored elsewhere.
set -euo pipefail
cd "$(dirname "$(readlink -f "$0")")"

app="$HOME/.local/opt/workout-tracker"
entry="$HOME/.local/share/applications/workout-tracker.desktop"
icon="$HOME/.local/share/icons/hicolor/scalable/apps/workout-tracker.svg"

# Build beside the installed copy, and only replace it once the build succeeds
rm -rf "$app.new"
dotnet publish WorkoutTracker.fsproj -c Release -r linux-x64 --self-contained -o "$app.new" --nologo -v quiet
rm -rf "$app"
mv "$app.new" "$app"

install -Dm644 icon.svg "$icon"
mkdir -p "$(dirname "$entry")"
cat > "$entry" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Workout Tracker
Comment=Mark your workouts on a yearly calendar
Exec="$app/WorkoutTracker"
Icon=workout-tracker
Categories=Utility;
StartupWMClass=WorkoutTracker
DESKTOP

echo "Installed. Look for Workout Tracker in your applications menu."
