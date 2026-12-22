#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
[[ ! -e Builds/G04/sdk ]]
# Stage only the guest SDK inputs. No Play project or sign-in settings.
export GB_INTERNAL_PGS_ID=unused
bash Tools/GBA04/qa.sh stage "$1"
