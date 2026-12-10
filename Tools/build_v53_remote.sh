#!/bin/bash
set -euo pipefail

PROJECT=/root/lianhuo/kks_arm64_build/ExportedProject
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
export KKS_APK_PATH=/root/lianhuo/kks_android_port/KoikatsuSunshine_arm64_zh_static_v53.apk
export KKS_VERSION_CODE=55

/opt/unity-2019.4.9f1/Editor/Unity \
  -projectPath "$PROJECT" \
  -buildTarget Android \
  -batchmode \
  -nographics \
  -quit \
  -executeMethod KKSAndroidBuildArm64.BuildArm64 \
  -logFile /root/lianhuo/UNITY_BUILD_v53.log
