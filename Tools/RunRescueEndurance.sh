#!/bin/bash
# Requires an authorized dedicated USB QA device and a calibrated three-shot probe.
set -euo pipefail
exec python3 -Bu Tools/EnduranceController.py "$@"
