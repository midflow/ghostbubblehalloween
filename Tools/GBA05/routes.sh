#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
s="${UNITY_SCRIPTING:?Set UNITY_SCRIPTING to the Editor Resources/Scripting directory}"
lib="$s/MonoBleedingEdge/lib/mono/4.5"
mkdir -p Builds/G05
export DOTNET_CLI_HOME="$PWD/Builds/G05"
"$s/NetCoreRuntime/dotnet" "$s/DotNetSdkRoslyn/csc.dll" -nologo -langversion:9 -out:Builds/G05/Study.exe -nostdlib \
    -r:"$lib/mscorlib.dll" -r:"$lib/System.dll" -r:"$lib/System.Core.dll" -r:"$lib/System.Xml.dll" -r:"$lib/System.Xml.Linq.dll" \
    Assets/SweetHalloween/Scripts/Bubbles/BoardEngine.cs Assets/SweetHalloween/Editor/CampaignTools/{CampaignSolver,CampaignAudit}.cs Assets/SweetHalloween/Scripts/Bubbles/VillagePuzzles.cs Tools/GBA05/Routes.cs
"$s/MonoBleedingEdge/bin/mono" Builds/G05/Study.exe
