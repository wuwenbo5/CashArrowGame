#!/bin/bash
set -eu
ROOT="/Users/wuwenbo/work/decompilerSkill/ArrowCash_WithdrawGame/ArrowCashReplica"
exec /Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$ROOT" -buildTarget Android -quit -executeMethod RecoveryBuild.BuildAndroid -logFile "$ROOT/validation/build-android.log"
