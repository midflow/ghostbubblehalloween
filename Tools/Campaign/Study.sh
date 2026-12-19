#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
s="${UNITY_SCRIPTING:?Set UNITY_SCRIPTING to the Editor Resources/Scripting directory}"
lib="$s/MonoBleedingEdge/lib/mono/4.5"
mkdir -p Builds/BudgetStudy
export DOTNET_CLI_HOME="$PWD/Builds/BudgetStudy"
"$s/NetCoreRuntime/dotnet" "$s/DotNetSdkRoslyn/csc.dll" -nologo -langversion:9 -out:Builds/BudgetStudy/Study.exe -nostdlib \
    -r:"$lib/mscorlib.dll" -r:"$lib/System.dll" -r:"$lib/System.Core.dll" -r:"$lib/System.Xml.dll" -r:"$lib/System.Xml.Linq.dll" \
    Assets/SweetHalloween/Scripts/Bubbles/BoardEngine.cs Assets/SweetHalloween/Editor/CampaignTools/{CampaignSolver,CampaignAudit}.cs Tools/Campaign/BudgetStudy.cs
"$s/MonoBleedingEdge/bin/mono" Builds/BudgetStudy/Study.exe
