#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
exec "./builds/ArrowLogic.app/Contents/MacOS/Arrow Logic Replica" -screen-width 540 -screen-height 1200 "$@"
