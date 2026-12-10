# 移动端输入与日文残留修复（v54）

日期：2026-12-10
目标：Android ARM64 / IL2CPP / Unity 2019.4.9f1
产物：`KoikatsuSunshine_arm64_zh_static_v54.apk`

## 1. 根因

### 1.1 相机触摸旋转被 CameraUpdate 覆盖

原实现只写 `base.transform.rotation`，但 `BaseCameraControl_Ver2.LateUpdate()` 每帧末尾会根据旧的
`CamDat.Rot` 重算相机姿态。触摸旋转因此会在同一帧被回滚，表现为拖动不跟手、抖动或完全不动。

修复：

```csharp
CamDat.Rot.y = Mathf.Repeat(CamDat.Rot.y + delta.x * xRotSpeed * 0.04f, 360f);
CamDat.Rot.x = Mathf.Repeat(CamDat.Rot.x - delta.y * yRotSpeed * 0.04f, 360f);
base.transform.rotation = Quaternion.Euler(CamDat.Rot);
```

旋转量直接使用 `Touch.deltaPosition`，不再乘 `Time.deltaTime`，因此不受帧率影响。两指手势增加缩放与平移；三指误触不再触发相机重置。

### 1.2 触摸手势抢占角色朝向拖拽

原 `InputTouchProc()` 只要 `touchCount >= 1` 就返回 `true`，包括 `Began`、`Ended` 和点在 UI 上的触摸。它会把
`isControlNow` 置真，而 guide 拖拽又通过 `GlobalMethod.IsCameraActionFlag()` 判断是否处理拖拽，导致角色朝向拖拽被相机抢占。

修复：`KksMobileInput` 在触摸开始时锁存 UI finger；该 finger 整个生命周期都不会驱动相机。guide 拖拽使用独立的相机锁，
不再依赖瞬态的 `isControlNow`。`InputTouchProc()` 只在确实应用了位移时返回 `true`。鼠标模拟输入在存在真实触摸时不再重复处理。

### 1.3 guide 拖拽结束后相机不恢复

原 `CustomGuideBase.OnEndDrag()` 只清理 `isDrag`，没有恢复 `NoCtrlCondition`；`CustomControl.Update()` 又用鼠标事件直接改写
`camCtrl.NoCtrlCondition`，会覆盖 guide/输入框/场景自己的锁。拖拽在物体外结束时，相机可能永久无法移动。

修复：`KksMobileInput.GuideCameraLock` 保存旧的 `NoCtrlCondition`，只有当前条件仍是本 guide 的 token 时才恢复旧值。
该逻辑覆盖 `CustomGuideRotation`、`CustomGuideMove`、`HSceneGuideRotation`、`HSceneGuideMove`；
`OnPointerUp`、`OnEndDrag`、`OnDisable`、`OnDestroy`、`OnApplicationPause` 都会释放锁。

### 1.4 日文残留

原 `StaticChineseCompat.UiTextMap` 只有约一百个固定词条，且只在场景加载/资源加载时执行一次。延迟创建的 UI、下拉框选项、
动态对话和短词条不会被覆盖。

修复：新增 `KksJapaneseTranslator`，从 `Resources/Localization/ja_zh_runtime.txt` 加载运行时映射。映射由
`Tools/build_localization_map.py` 生成，覆盖 `static_text_zh.tsv` 的全部静态缺失词条、12 字以内的短 UI 词条、
C# 源文件内出现的日文字面量，以及 `@inline` 方言/短语替换。

`StaticChineseCompatBehaviour.LateUpdate()` 在移动端每 0.25 秒扫描活动 Canvas，自动翻译后来创建的 `TMP_Text`、`Text`、
`TMP_Dropdown`、`Dropdown`。`[Hあだ名]`/`[Pあだ名]` 保留原样，它们由 `CommandController` 在运行时替换成角色昵称；
翻译器不会破坏这类占位符。

## 2. 新增/修改文件

```text
Assets/Scripts/Assembly-CSharp/KksMobileInput.cs
Assets/Scripts/Assembly-CSharp/KksJapaneseTranslator.cs
Assets/Scripts/Assembly-CSharp/StaticChineseCompat.cs
Assets/Scripts/Assembly-CSharp/BaseCameraControl.cs
Assets/Scripts/Assembly-CSharp/BaseCameraControl_Ver2.cs
Assets/Scripts/Assembly-CSharp/ChaCustom/CustomControl.cs
Assets/Scripts/Assembly-CSharp/CustomUtility/CustomGuideBase.cs
Assets/Scripts/Assembly-CSharp/CustomUtility/CustomGuideRotation.cs
Assets/Scripts/Assembly-CSharp/CustomUtility/CustomGuideMove.cs
Assets/Scripts/Assembly-CSharp/HSceneUtility/HSceneGuideBase.cs
Assets/Scripts/Assembly-CSharp/HSceneUtility/HSceneGuideRotation.cs
Assets/Scripts/Assembly-CSharp/HSceneUtility/HSceneGuideMove.cs
Assets/Resources/Localization/ja_zh_runtime.txt
Assets/Editor/KKSInputRegressionTest.cs
Tools/build_localization_map.py
Tools/audit_localization.py
Tools/build_v54_remote.sh
```

`Esthetic/EstheticCameraBase.cs` 在编译工程中同步了相同的触摸/缩放逻辑。

## 3. 防回归门禁

构建脚本执行顺序：

```text
audit_localization.py --fail
        ↓
KKSInputRegressionTest.Run
        ↓
KKSAndroidBuildArm64.BuildArm64
```

`audit_localization.py` 扫描工程内 `.unity`、`.prefab`、`.asset` 的文本字段，以及 `custom`、`ui`、`etcetra`、
`list`、`shortcut`、`communication`、`esthetic` 等 294 个文本数据 bundle。所有含假名且不属于
`[Hあだ名]`/`[Pあだ名]` 占位符的文本，必须能被运行时映射覆盖。

编译前还会检查运行时映射文件、移动输入仲裁和 guide 相机锁是否仍在工程中。

## 4. 验证结果

```text
runtime translations loaded=27071
KKS_INPUT_LOCALIZATION_SELFTEST_OK
localization keys: 27071
bundles scanned: 294
untranslated findings: 0
```

Unity 编辑器回归测试同时验证：触摸相机锁能获取并恢复 `NoCtrlCondition`；`CustomGuideRotation` 拖动会产生非零旋转
（测试值 `x=0.9`）；拖动结束后 `guideObject.isDrag == false`；核心词条、内联方言词条和嵌套映射均无假名残留。

## 5. 复现构建

编译必须在编译服务器执行，本机只做验收：

```bash
scp Tools/build_v54_remote.sh root@64.20.61.133:/root/lianhuo/build_v54_remote.sh
scp Tools/*.py root@64.20.61.133:/root/lianhuo/kks_arm64_build/ExportedProject/Tools/
ssh root@64.20.61.133 /root/lianhuo/build_v54_remote.sh
```

脚本结束会删除 `Temp/StagingArea`、IL2CPP cache 和 Gradle/Bee 中间缓存。

## 6. 约束

本修复未使用 `adb`，未使用 Frida/设备转发，未使用 stub、空实现或 fallback。最终输入行为依赖 Unity EventSystem 的同一套坐标和触摸数据，交付物仍是纯 ARM64 APK。
