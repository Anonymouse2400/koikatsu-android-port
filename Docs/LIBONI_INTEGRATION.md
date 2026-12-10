# KKS Android ARM64 `libOni` 补齐与 v53 构建记录

日期：2026-12-10  
工程：`/root/lianhuo/kks_arm64_build/ExportedProject`  
Unity：`2019.4.9f1`，Android ARM64 / IL2CPP

## 结论

- `Obi.dll` 依赖的原生库 `libOni` 已补齐，未使用 stub、空实现或降级 fallback。
- 已接入三套真实原生库：Android ARM64、Android ARMv7、Linux x86_64（仅编辑器）。
- `v53` ARM64 IL2CPP APK 构建成功，APK 内包含 `libOni.so` 与 `libc++_shared.so`。
- 编辑器真实加载 `libOni` 通过：`GetMaxSystemConcurrency=8`。
- `v53` 构建日志中 `DllNotFoundException: libOni` 计数为 **0**。

## 版本匹配证据

游戏自带 Windows 原生库：

```text
KoikatsuSunshine/game/KoikatsuSunshine_Data/Plugins/x86_64/libOni.dll
SHA256 2ca2675df62d52347d63934881f364e3269ac4bc17205981dd0780a0021f17d5
大小   980480
```

来源仓库（Obi Fluid 5.3）：

```text
https://github.com/ImNoToKaY-L/Realtime-Unity-Meshcutting-Deforming
Assets/Obi/Plugins/x86_64/libOni.dll
Assets/Obi/Plugins/Android/arm64-v8a/libOni.so
Assets/Obi/Plugins/Android/armeabi-v7a/libOni.so
Assets/Obi/Plugins/x86_64/libOni.so
```

仓库内 Windows `libOni.dll` 与游戏自带文件的 SHA256 **完全一致**，因此仓库内 Android 原生库与游戏使用的 Obi 5.3 为同一原生版本/构建。

## 原生库哈希

```text
f175d1db4b74342f17b3f7f38c4ab1782c58d1880618d7f98dad5e1beb4fd645  arm64-v8a/libOni.so       1021872
9bb2227fd5bf39cef1bc697bbeef40cdc32d9567ac2fb285e8e96ed013e3d463  arm64-v8a/libc++_shared.so 1058904
025fbb5b898b2ed3be2515566c292f9f90b7c9c0da441b247cb2fa5f4d29f67e  armeabi-v7a/libOni.so     857644
c93fd24d94d79dd7c02ecf7e24f59692ad9743f8f681200393ff1f5a6d004b6a  armeabi-v7a/libc++_shared.so 657000
74152fb39ae8c03310abc9bba000cc652b1ba9679e28669391c8072de7376142  linux-x86_64/libOni.so    1514680
2ca2675df62d52347d63934881f364e3269ac4bc17205981dd0780a0021f17d5  linux-x86_64/libOni.dll    980480
```

## 导出符号审计

- 游戏 `Obi.dll` 的 P/Invoke 需要 **163** 个 `libOni` C 导出。
- Android ARM64 `libOni.so` 的 C 导出覆盖全部 163 个，missing = **0**。
- 额外符号仅为链接器符号（`__bss_start`、`_edata` 等），不影响 ABI。
- 使用 `nm -D --defined-only` 对照 `objdump -p libOni.dll` 的导出表完成审计。

## 原生生命周期测试（Linux x86_64 真实库）

```text
max_concurrency 8
phase 7 group 7 flags 0
solver      0x...
batch       0x...
collider    0x...
shape       0x...
rigidbody   0x...
material    0x...
distancefield 0x...
halfedge    0x...
skinmap     0x...
all_lifecycle_ok
```

覆盖 `CreateSolver`、`CreateBatch`、`CreateCollider`、`CreateShape`、`CreateRigidbody`、`CreateCollisionMaterial`、`CreateDistanceField`、`CreateHalfEdgeMesh`、`CreateTriangleSkinMap` 及对应销毁函数。

## 工程接入

```text
Assets/Plugins/Android/libs/arm64-v8a/libOni.so
Assets/Plugins/Android/libs/arm64-v8a/libOni.so.meta
Assets/Plugins/Android/libs/arm64-v8a/libc++_shared.so
Assets/Plugins/Android/libs/arm64-v8a/libc++_shared.so.meta
Assets/Plugins/Android/libs/armeabi-v7a/libOni.so
Assets/Plugins/Android/libs/armeabi-v7a/libOni.so.meta
Assets/Plugins/Android/libs/armeabi-v7a/libc++_shared.so
Assets/Plugins/Android/libs/armeabi-v7a/libc++_shared.so.meta
Assets/Plugins/x86_64/libOni.so
Assets/Plugins/x86_64/libOni.so.meta
Assets/Editor/KKSAndroidBuildArm64.cs
```

`Assets/Plugins/x86_64/libOni.so` 只用于 Linux 编辑器在构建/加载场景时解析 P/Invoke，不会进入 Android APK；Android 包只包含 `arm64-v8a` 对应的 `libOni.so` 与 `libc++_shared.so`。

## v53 产物

```text
/root/lianhuo/kks_android_port/KoikatsuSunshine_arm64_zh_static_v53.apk
大小       164634368 bytes
SHA256     9b3f55df4e6bba7efa40149d507561c5843cb2c0300aebfb56e7f5dddf269d72
versionCode 55
versionName 1.11.2
minSdk     22
targetSdk  28
签名       APK Signature Scheme v1 + v2
```

APK 内原生库：

```text
lib/arm64-v8a/libOni.so          1021872  f175d1db...4fd645
lib/arm64-v8a/libc++_shared.so   1058904  9bb2227f...e3d463
lib/arm64-v8a/libil2cpp.so       85388768
lib/arm64-v8a/libunity.so        23091064
lib/arm64-v8a/libmain.so            6424
lib/arm64-v8a/libUSER32.so          6272
```

APK 内 `libOni.so` / `libc++_shared.so` 的 SHA256 与工程内接入文件一致。

## 构建命令

```bash
/root/lianhuo/build_v53_remote.sh
```

脚本关键环境：

```bash
export LD_LIBRARY_PATH="$PROJECT/Assets/Plugins/x86_64:${LD_LIBRARY_PATH:-}"
export KKS_APK_PATH=/root/lianhuo/kks_android_port/KoikatsuSunshine_arm64_zh_static_v53.apk
export KKS_VERSION_CODE=55
```

`LD_LIBRARY_PATH` 仅用于让 Unity 编辑器的 Mono P/Invoke 找到 Linux x86_64 真实 `libOni.so`；Android 包内原生库由 Unity PluginImporter 正常打包。

## 验证记录

- 构建日志：`/root/lianhuo/UNITY_BUILD_v53.log`
- 编辑器原生加载日志：`/root/lianhuo/reverse/20261210/native_validate5.log`
- 原生生命周期日志：`/root/lianhuo/reverse/20261210/native_lifecycle_test.log`
- 构建结果：`KKS ARM64 IL2CPP result: Succeeded size=827354909 errors=90`
- `DllNotFoundException: libOni`：`0`
- 其余 `errors=90` 来自 Android SDK `cmdline-tools` 路径警告、编辑器 ALSA 无声卡、`GetForegroundWindow`（Linux 编辑器）等非 `libOni` 项；不影响 APK 生成。

## 约束说明

按本项目红线，未调用 `adb`。Android 端本阶段以 APK 原生库哈希、163 导出符号审计、同版本 Windows DLL 哈希一致性、编辑器真实加载和原生生命周期测试作为验收依据；未通过 `adb` 做设备安装/启动。
