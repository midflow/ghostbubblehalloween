# Shared staging functions for a fresh isolated Unity export.
stageAndroidHost() {
    host="$out/sdk"
    tools=Tools/PlayIntegration
    mkdir -p "$host/Tools"
    cp -R Assets Packages ProjectSettings docs "$host/"
    mkdir -p "$host/Assets/Editor"
    cp -R Tools/Campaign "$host/Tools/"
    cp -R "$sdk"/Assets/{GooglePlayGames,GooglePlayGames.meta,ExternalDependencyManager,ExternalDependencyManager.meta} "$host/Assets/"
    android="$host/Assets/Plugins/Android"
    cp "$sdk"/Assets/Plugins/Android/{mainTemplate.gradle*,settingsTemplate.gradle*,gradleTemplate.properties*} "$android/"
    lib="$android/GooglePlayGamesManifest.androidlib"
}

stagePlayerServices() {
    mkdir "$lib"
    cp "$sdk/Assets/Plugins/Android/GooglePlayGamesManifest.androidlib/project.properties" "$lib/"
    sed '/^dependencies/,$d' "$tools/Guest.gradle" > "$lib/build.gradle"
    sed '/^<!--/d;/<meta-data/d' "$tools/GuestManifest.xml" > "$lib/AndroidManifest.xml"
    cp "$tools"/{PlayerBridge,PlayServices}.cs "$host/Assets/"
    cp "$tools"/{GuestBuild,ReleaseExport}.cs "$host/Assets/Editor/"
    python3 - "$host/Packages/manifest.json" <<'PY'
import json,sys
from pathlib import Path
p=Path(sys.argv[1])
m=json.loads(p.read_text())
assert 'com.unity.purchasing' not in m['dependencies']
m['dependencies']['com.unity.modules.unitywebrequesttexture']='1.0.0'
p.write_text(json.dumps(m,indent=2))
PY
}
