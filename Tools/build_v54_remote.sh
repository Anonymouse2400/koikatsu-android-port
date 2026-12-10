#!/bin/bash
set -euo pipefail

PROJECT=/root/lianhuo/kks_arm64_build/ExportedProject
APK=/root/lianhuo/kks_android_port/KoikatsuSunshine_arm64_zh_static_v54.apk
MAP="$PROJECT/Assets/Resources/Localization/ja_zh_runtime.txt"
BUNDLE_LIST="$PROJECT/Tools/localization_bundle_list.txt"
REPORT=/root/lianhuo/localization_audit_v54_build.jsonl

cd "$PROJECT"

export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
export COMPlus_ReadyToRun=0
export ANDROID_SDK_ROOT=/opt/android-sdk
export ANDROID_HOME=/opt/android-sdk
export ANDROID_NDK_HOME=/opt/android-sdk/ndk/19.0.5232133
export ANDROID_NDK_ROOT=/opt/android-sdk/ndk/19.0.5232133
export JAVA_HOME=/opt/jdk8
export PATH=/opt/jdk8/bin:$PATH
export LD_LIBRARY_PATH="$PROJECT/Assets/Plugins/x86_64:${LD_LIBRARY_PATH:-}"
export KKS_APK_PATH="$APK"
export KKS_VERSION_CODE=57

/root/Knight/.venv/bin/python Tools/audit_localization.py \
  --project "$PROJECT" \
  --map "$MAP" \
  --data /root/lianhuo/kks_emulator_data \
  --bundle-list "$BUNDLE_LIST" \
  --report "$REPORT" \
  --fail

/opt/unity-2019.4.9f1/Editor/Unity \
  -projectPath "$PROJECT" \
  -buildTarget Android \
  -batchmode \
  -nographics \
  -quit \
  -executeMethod KKSInputRegressionTest.Run \
  -logFile /root/lianhuo/UNITY_INPUT_TEST_v54_build.log

/opt/unity-2019.4.9f1/Editor/Unity \
  -projectPath "$PROJECT" \
  -buildTarget Android \
  -batchmode \
  -nographics \
  -quit \
  -executeMethod KKSAndroidBuildArm64.BuildArm64 \
  -logFile /root/lianhuo/UNITY_BUILD_v54.log

test -s "$APK"
sha256sum "$APK" | tee /root/lianhuo/UNITY_BUILD_v54.sha256

if [ "${KKS_KEEP_CACHE:-0}" != "1" ]; then
  rm -rf "$PROJECT/Temp/StagingArea"
  rm -rf "$PROJECT/Library/il2cpp_android_arm64-v8a/il2cpp_cache"
  rm -rf "$PROJECT/Library/Bee"
fi
