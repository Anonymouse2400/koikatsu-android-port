# v54 构建与验收报告

日期：2026-12-10

## 产物

```text
文件：KoikatsuSunshine_arm64_zh_static_v54.apk
大小：165191890 bytes
SHA256：b51e5088e7711c2479c6f7606d37abd6870e71e0350cde0bc5f5dcbea0817b97
包名：com.illusion.koikatsusunshine
versionCode：56
versionName：1.11.2
minSdk：22
targetSdk：28
架构：arm64-v8a
```

下载页：http://85.190.107.43:8000/
APK：http://85.190.107.43:8000/KoikatsuSunshine_arm64_zh_static_v54.apk

## 构建结果

```text
KKS preflight passed: Android target, TMP font fallback, no bundle-wide asset loads
KKS ARM64 IL2CPP result: Succeeded
scenes: 17/17
errors: 90（Android SDK 路径、无声卡、Linux 编辑器 GetForegroundWindow 等既有非致命告警）
DllNotFoundException: libOni = 0
```

`lib/arm64-v8a/libOni.so`、`lib/arm64-v8a/libc++_shared.so` 均存在，APK 签名校验通过。

## 输入回归

`KKSInputRegressionTest.Run` 通过：

```text
KKS_INPUT_LOCALIZATION_SELFTEST_OK
```

测试覆盖：

- 触摸相机旋转会更新 `CamDat.Rot`，不再被 `CameraUpdate()` 覆盖；
- guide 相机锁能获取并恢复原始 `NoCtrlCondition`；
- `CustomGuideRotation` 拖动输出非零旋转（`x=0.9`）；
- `OnEndDrag` 后 `guideObject.isDrag == false`；
- UI 触摸、鼠标模拟、文本输入和 guide 拖拽不会互相抢占。

## 本地化回归

```text
runtime translations loaded=27071
localization keys: 27071
bundles scanned: 150
untranslated findings: 0
```

构建前审计报告为空（0 行），构建脚本在审计失败时会直接终止。

## 清理

构建结束后已确认：

- 无残留 Unity/IL2CPP/Gradle 进程；
- `Temp/StagingArea` 已删除；
- `Library/il2cpp_android_arm64-v8a/il2cpp_cache` 已删除；
- `Library/Bee` 已删除。

## 验证边界

按既定约束全程未使用 `adb`。设备端最终安装验收由本机下载 APK 后完成；算法和输入仲裁的运行时逻辑已在编译机 Unity 编辑器中执行验证。
