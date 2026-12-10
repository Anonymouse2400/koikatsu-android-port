using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class KKSAndroidBuildArm64
{
	private const string DefaultApkPath = "/root/lianhuo/kks_android_port/KoikatsuSunshine_arm64_zh_static_v53.apk";
	private const int DefaultVersionCode = 55;

	[MenuItem("KKS/Build Android ARM64 IL2CPP")]
	public static void BuildArm64()
	{
		string apkPath = GetApkPath();
		int versionCode = GetVersionCode();
		ValidateProject();
		ValidateNativeLibraries();
		KKSAndroidShaderValidation.ValidateOrThrow();

		EditorPrefs.SetString("AndroidNdkRootR19", "/opt/android-sdk/ndk/19.0.5232133");
		EditorPrefs.SetBool("NdkUseEmbedded", false);
		EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
		if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) { throw new Exception("Active build target is " + EditorUserBuildSettings.activeBuildTarget); }
		UnityEngine.Debug.Log("KKS active build target: " + EditorUserBuildSettings.activeBuildTarget);
		EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
		EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
		EditorUserBuildSettings.buildAppBundle = false;

		PlayerSettings.companyName = "illusion\\KoikatsuSunshine";
		PlayerSettings.productName = "KoikatsuSunshine";
		PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.illusion.koikatsusunshine");
		PlayerSettings.bundleVersion = "1.11.2";
		PlayerSettings.Android.bundleVersionCode = versionCode;
		PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel22;
		PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel28;
		PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
		PlayerSettings.Android.forceInternetPermission = true;
		PlayerSettings.Android.forceSDCardPermission = true;
		PlayerSettings.Android.useAPKExpansionFiles = false;
		PlayerSettings.Android.useCustomKeystore = true;
		PlayerSettings.Android.keystoreName = "/root/lianhuo/kks_apk/kks.keystore";
		PlayerSettings.Android.keyaliasName = "kks";
		PlayerSettings.Android.keystorePass = "android";
		PlayerSettings.Android.keyaliasPass = "android";
		PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
		PlayerSettings.allowedAutorotateToPortrait = false;
		PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
		PlayerSettings.allowedAutorotateToLandscapeLeft = true;
		PlayerSettings.allowedAutorotateToLandscapeRight = true;
		PlayerSettings.runInBackground = true;
		PlayerSettings.gpuSkinning = true;
		PlayerSettings.MTRendering = true;
		PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
		PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
		PlayerSettings.stripEngineCode = false;
		PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.Android, Il2CppCompilerConfiguration.Release);
		PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
		PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new GraphicsDeviceType[]
		{
			GraphicsDeviceType.OpenGLES3
		});

		EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes
			.Where(s => s.enabled)
			.ToArray();
		if (scenes.Length == 0)
		{
			throw new Exception("KKS build scenes were not found in EditorBuildSettings");
		}

		Directory.CreateDirectory(Path.GetDirectoryName(apkPath));
		BuildPlayerOptions options = new BuildPlayerOptions
		{
			scenes = scenes.Select(s => s.path).ToArray(),
			locationPathName = apkPath,
			target = BuildTarget.Android,
			options = BuildOptions.None
		};

		UnityEngine.Debug.Log("KKS ARM64 IL2CPP output: " + apkPath + " versionCode=" + versionCode);
		UnityEngine.Debug.Log("KKS ARM64 IL2CPP scenes: " + string.Join(", ", options.scenes));
		BuildReport report = BuildPipeline.BuildPlayer(options);
		UnityEngine.Debug.Log("KKS ARM64 IL2CPP result: " + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
		if (report.summary.result != BuildResult.Succeeded)
		{
			throw new Exception("KKS ARM64 IL2CPP build failed: " + report.summary.result);
		}
	}

	public static void ValidateNativeOnly()
	{
		ValidateNativeLibraries();
		UnityEngine.Debug.Log("KKS native validation only passed");
	}

	private static string GetApkPath()
	{
		string path = Environment.GetEnvironmentVariable("KKS_APK_PATH");
		return string.IsNullOrEmpty(path) ? DefaultApkPath : path;
	}

	private static int GetVersionCode()
	{
		string value = Environment.GetEnvironmentVariable("KKS_VERSION_CODE");
		int parsed;
		return int.TryParse(value, out parsed) && parsed > 0 ? parsed : DefaultVersionCode;
	}

	private static void ValidateNativeLibraries()
	{
		string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
		string[] required =
		{
			"Assets/Plugins/Android/libs/arm64-v8a/libOni.so",
			"Assets/Plugins/Android/libs/arm64-v8a/libc++_shared.so",
			"Assets/Plugins/x86_64/libOni.so"
		};
		foreach (string relative in required)
		{
			string path = Path.Combine(project, relative);
			if (!File.Exists(path))
			{
				throw new Exception("KKS native library is missing: " + path);
			}
		}
		Type oni = typeof(Obi.ObiSolver).Assembly.GetType("Oni");
		if (oni == null)
		{
			throw new Exception("KKS Obi assembly does not expose the Oni native binding type");
		}
		MethodInfo concurrency = oni.GetMethod("GetMaxSystemConcurrency", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
		if (concurrency == null)
		{
			throw new Exception("KKS Oni.GetMaxSystemConcurrency binding was not found");
		}
		try
		{
			object result = concurrency.Invoke(null, null);
			UnityEngine.Debug.Log("KKS native Oni loaded in editor: GetMaxSystemConcurrency=" + result);
		}
		catch (Exception e)
		{
			Exception cause = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
			throw new Exception("KKS native Oni editor validation failed: " + cause);
		}
	}

	private static void ValidateProject()
	{
		string assets = Application.dataPath;
		string tmpSettings = Path.Combine(assets, "Resources/TMP Settings.asset");
		string notoAsset = Path.Combine(assets, "Resources/Fonts/NotoSansSC SDF.asset");
		string compat = Path.Combine(assets, "Scripts/Assembly-CSharp/StaticChineseCompat.cs");
		string tmp = File.ReadAllText(tmpSettings);
		if (!tmp.Contains("m_defaultFontAsset: {fileID: 11400000, guid: 44cb56d868015f362b89250932a6b124"))
		{
			throw new Exception("TMP Settings does not use NotoSansSC SDF as the default font");
		}
		if (!tmp.Contains("m_fallbackFontAssets:") || !tmp.Contains("guid: 44cb56d868015f362b89250932a6b124"))
		{
			throw new Exception("TMP Settings is missing the NotoSansSC fallback font");
		}
		if (!File.ReadAllText(notoAsset).Contains("guid: a9bd4bfe6ca43ebbfb925f1db72838a7"))
		{
			throw new Exception("NotoSansSC SDF is missing its source font reference");
		}
		string compatSource = File.ReadAllText(compat);
		if (compatSource.Contains("bundle.LoadAllAssets"))
		{
			throw new Exception("StaticChineseCompat must not load all assets from a bundle");
		}
		UnityEngine.Debug.Log("KKS preflight passed: Android target, TMP font fallback, no bundle-wide asset loads");
	}
}

