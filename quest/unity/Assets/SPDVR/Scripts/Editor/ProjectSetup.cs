// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.Meta;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace SPDVR.Editor {

/// Writes every project setting. Safe to run again at any time: quest/tools/unity-setup.sh. Change settings here, not
/// by hand in the Editor.
public static class ProjectSetup {
	const string Settings = "Assets/SPDVR/Settings";
	const string BootScene = "Assets/SPDVR/Scenes/Boot.unity";
	public const string PackageId = "com.spdvr.vrpixeldungeon";
	const string GameVersion = "4.0.4";
	const int VersionCode = 5; // one more with every release: 5 is 1.4

	/// For -executeMethod. Exits with an error code when something could not be set.
	public static void Run() {
		try {
			Player();
			Pipeline();
			Variants();
			Quality();
			Xr();
			Boot();
			AssetDatabase.SaveAssets();
			// some of the package's own checks only work while Android is the active platform; Builder.Android runs them too
			int bad = EditorUserBuildSettings.selectedBuildTargetGroup == BuildTargetGroup.Android ? Validate() : 0;
			Debug.Log("SPDVR setup finished, open validation issues: " + bad);
			if (Application.isBatchMode && bad > 0) EditorApplication.Exit(1);
		} catch (Exception e) {
			Debug.LogException(e);
			if (Application.isBatchMode) EditorApplication.Exit(1);
			else throw;
		}
	}

	static void Player() {
		EditorSettings.serializationMode = SerializationMode.ForceText;
		VersionControlSettings.mode = "Visible Meta Files";
		var android = NamedBuildTarget.Android;
		PlayerSettings.companyName = "VR Pixel Dungeon contributors";
		PlayerSettings.productName = "VR Pixel Dungeon";
		PlayerSettings.bundleVersion = GameVersion;
		PlayerSettings.Android.bundleVersionCode = VersionCode;
		PlayerSettings.SetApplicationIdentifier(android, PackageId);
		PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, PackageId);
		PlayerSettings.colorSpace = ColorSpace.Linear;
		PlayerSettings.runInBackground = true;
		PlayerSettings.SplashScreen.show = false;
		PlayerSettings.SplashScreen.showUnityLogo = false;

		PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
		PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Release);
		PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSpeed);
		PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
		PlayerSettings.SetApiCompatibilityLevel(android, ApiCompatibilityLevel.NET_Standard);
		PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
		// Mono, so that unity-shot.sh can exchange the scripts without another build
		PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
		PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
		PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
		PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
		PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
		PlayerSettings.Android.androidIsGame = true;
		PlayerSettings.Android.forceInternetPermission = true;
		PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
		PlayerSettings.Android.optimizedFramePacing = false; // the XR runtime paces frames
		PlayerSettings.Android.blitType = AndroidBlitType.Never;
		PlayerSettings.Android.startInFullscreen = true;
		PlayerSettings.Android.renderOutsideSafeArea = true;
		PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
		PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
		PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
		PlayerSettings.SetMobileMTRendering(android, true);
		PlayerSettings.stripEngineCode = true;
		PlayerSettings.SetNormalMapEncoding(android, NormalMapEncoding.XYZ);
		PlayerSettings.muteOtherAudioSources = false;
		EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

		PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
		PlayerSettings.defaultScreenWidth = 1280;
		PlayerSettings.defaultScreenHeight = 800;
		PlayerSettings.resizableWindow = true;

		SetPlayerProperty("activeInputHandler", 1); // Input System only

		var icon = AssetImporter.GetAtPath(Settings + "/Icon.png") as TextureImporter;
		if (icon != null && (icon.textureCompression != TextureImporterCompression.Uncompressed || icon.mipmapEnabled)) {
			icon.textureCompression = TextureImporterCompression.Uncompressed;
			icon.mipmapEnabled = false;
			icon.npotScale = TextureImporterNPOTScale.None;
			icon.SaveAndReimport();
		}
		var image = AssetDatabase.LoadAssetAtPath<Texture2D>(Settings + "/Icon.png");
		if (image != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { image }, IconKind.Any);
	}

	static void SetPlayerProperty(string name, int value) {
		var o = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
		var p = o.FindProperty(name) ?? throw new Exception("no player setting " + name);
		if (p.intValue == value) return;
		p.intValue = value;
		o.ApplyModifiedPropertiesWithoutUndo();
	}

	static T LoadOrCreate<T>(string path, Func<T> make) where T : UnityEngine.Object {
		var a = AssetDatabase.LoadAssetAtPath<T>(path);
		if (a != null) return a;
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		a = make();
		AssetDatabase.CreateAsset(a, path);
		return a;
	}

	static UniversalRenderPipelineAsset pipeline;

	static void Pipeline() {
		var renderer = LoadOrCreate(Settings + "/SPDVR_Renderer.asset", ScriptableObject.CreateInstance<UniversalRendererData>);
		renderer.postProcessData = null;
		renderer.renderingMode = RenderingMode.Forward;
		renderer.depthPrimingMode = DepthPrimingMode.Disabled;
		renderer.intermediateTextureMode = IntermediateTextureMode.Auto;
		renderer.accurateGbufferNormals = false;
		Set(renderer, o => {
			o.Find("m_CopyDepthMode").intValue = (int)CopyDepthMode.AfterOpaques;
			o.Find("m_ShadowTransparentReceive").boolValue = false;
		});

		pipeline = LoadOrCreate(Settings + "/SPDVR_URP.asset", () => UniversalRenderPipelineAsset.Create(renderer));
		pipeline.msaaSampleCount = 4;
		pipeline.supportsHDR = false;
		pipeline.renderScale = 1f;
		pipeline.supportsCameraDepthTexture = false;
		pipeline.supportsCameraOpaqueTexture = false;
		pipeline.maxAdditionalLightsCount = 4;
		pipeline.useSRPBatcher = true;
		pipeline.supportsDynamicBatching = false;
		pipeline.colorGradingMode = ColorGradingMode.LowDynamicRange;
		Set(pipeline, o => {
			o.Find("m_MainLightRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
			o.Find("m_MainLightShadowsSupported").boolValue = false;
			o.Find("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
			o.Find("m_AdditionalLightShadowsSupported").boolValue = false;
			o.Find("m_AnyShadowsSupported").boolValue = false;
			o.Find("m_SoftShadowsSupported").boolValue = false;
			o.Find("m_SupportsLightCookies").boolValue = false;
			o.Find("m_MixedLightingSupported").boolValue = false;
			o.Find("m_ReflectionProbeBlending").boolValue = false;
			o.Find("m_ReflectionProbeBoxProjection").boolValue = false;
			o.Find("m_SupportsTerrainHoles").boolValue = false;
			o.Find("m_EnableLODCrossFade").boolValue = false;
			o.Find("m_UseAdaptivePerformance").boolValue = false;
			o.Find("m_SupportDataDrivenLensFlare").boolValue = false;
			o.Find("m_SupportScreenSpaceLensFlare").boolValue = false;
			o.Find("m_UseFastSRGBLinearConversion").boolValue = true;
			o.Find("m_VolumeFrameworkUpdateMode").intValue = (int)VolumeFrameworkUpdateMode.ViaScripting;
		});
		GraphicsSettings.defaultRenderPipeline = pipeline;
		GraphicsSettings.lightsUseLinearIntensity = true;
		GraphicsSettings.lightsUseColorTemperature = false;
	}

	/// Unity throws away the variants that no scene and no material in the build seems to need. Here everything is made by
	/// code: fog is switched on at run time (the Boot scene has none) and instancing by scripts, so both have to be kept
	/// by order. ShaderGuard checks every build for them.
	static void Variants() {
		var o = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
		void Num(string name, int v) {
			var p = o.FindProperty(name) ?? throw new Exception("no graphics setting " + name);
			if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v;
		}
		Num("m_InstancingStripping", 2);                                              // keep all
		Num("m_FogStripping", 1);                                                     // custom: as told below
		Num("m_FogKeepLinear", 1); Num("m_FogKeepExp", 0); Num("m_FogKeepExp2", 0);   // FxMood uses linear fog only
		o.ApplyModifiedPropertiesWithoutUndo();
	}

	sealed class Props {
		public SerializedObject O;
		public SerializedProperty Find(string name) => O.FindProperty(name) ?? throw new Exception("no property " + name + " in " + O.targetObject.GetType().Name);
	}

	static void Set(UnityEngine.Object target, Action<Props> change) {
		var o = new SerializedObject(target);
		change(new Props { O = o });
		o.ApplyModifiedPropertiesWithoutUndo();
		EditorUtility.SetDirty(target);
	}

	/// One quality level for every platform.
	static void Quality() {
		var o = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
		var levels = o.FindProperty("m_QualitySettings");
		while (levels.arraySize > 1) levels.DeleteArrayElementAtIndex(levels.arraySize - 1);
		var l = levels.GetArrayElementAtIndex(0);
		void Num(string n, float v) {
			var p = l.FindPropertyRelative(n);
			if (p == null) { Debug.LogWarning("no quality setting " + n); return; }
			if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v;
			else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0;
			else p.intValue = (int)v;
		}
		l.FindPropertyRelative("name").stringValue = "Quest";
		l.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
		Num("antiAliasing", 4); Num("vSyncCount", 0); Num("anisotropicTextures", 1); Num("shadows", 0);
		Num("globalTextureMipmapLimit", 0); Num("skinWeights", 2); Num("lodBias", 1); Num("realtimeReflectionProbes", 0);
		Num("softParticles", 0); Num("billboardsFaceCameraPosition", 1); Num("pixelLightCount", 4);
		o.FindProperty("m_CurrentQuality").intValue = 0;
		var defaults = o.FindProperty("m_PerPlatformDefaultQuality");
		for (int i = 0; i < defaults.arraySize; i++) defaults.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 0;
		o.ApplyModifiedPropertiesWithoutUndo();
	}

	static void Xr() {
		// plug-in management: OpenXR on Android only; macOS has no OpenXR runtime
		if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget all) || all == null) {
			all = LoadOrCreate("Assets/XR/XRGeneralSettingsPerBuildTarget.asset", ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>);
			EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, all, true);
		}
		foreach (var group in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
			if (!all.HasManagerSettingsForBuildTarget(group)) all.CreateDefaultManagerSettingsForBuildTarget(group);
		var general = all.SettingsForBuildTarget(BuildTargetGroup.Android);
		general.InitManagerOnStart = true;
		var manager = all.ManagerSettingsForBuildTarget(BuildTargetGroup.Android);
		string loader = typeof(OpenXRLoader).FullName;
		if (!manager.activeLoaders.Any(x => x is OpenXRLoader) && !XRPackageMetadataStore.AssignLoader(manager, loader, BuildTargetGroup.Android))
			throw new Exception("the OpenXR loader could not be assigned");
		EditorUtility.SetDirty(all);
		EditorUtility.SetDirty(general);
		EditorUtility.SetDirty(manager);
		AssetDatabase.SaveAssets();

		FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
		FeatureHelpers.RefreshFeatures(BuildTargetGroup.Standalone);
		var xr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android) ?? throw new Exception("no OpenXR settings for Android");
		xr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced; // multiview on Android
		xr.latencyOptimization = OpenXRSettings.LatencyOptimization.PrioritizeRendering;
		xr.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.None;
		xr.foveatedRenderingApi = OpenXRSettings.BackendFovationApi.SRPFoveation;

		var wanted = new HashSet<Type> {
			typeof(MetaQuestFeature), typeof(FoveatedRenderingFeature), typeof(DisplayUtilitiesFeature),
			typeof(XrPerformanceSettingsFeature), typeof(MetaQuestTouchPlusControllerProfile), typeof(OculusTouchControllerProfile)
		};
		foreach (var f in xr.GetFeatures()) {
			if (f == null) continue;
			f.enabled = wanted.Remove(f.GetType());
			EditorUtility.SetDirty(f);
		}
		if (wanted.Count > 0) throw new Exception("OpenXR features not found: " + string.Join(", ", wanted.Select(t => t.Name)));

		var quest = xr.GetFeature<MetaQuestFeature>();
		quest.ForceRemoveInternetPermission = false;
		Set(quest, o => {
			var devices = o.Find("targetDevices");
			for (int i = 0; i < devices.arraySize; i++) {
				var d = devices.GetArrayElementAtIndex(i);
				string name = d.FindPropertyRelative("manifestName").stringValue;
				d.FindPropertyRelative("enabled").boolValue = name == "eureka" || name == "quest3s";
			}
			o.Find("m_symmetricProjection").boolValue = false; // with it and the regions below, a strip at the nose is missing in the right eye
			o.Find("m_optimizeBufferDiscards").boolValue = true;
			o.Find("m_multiviewRenderRegionsOptimizationMode").intValue = (int)OpenXRSettings.MultiviewRenderRegionsOptimizationMode.None;
		});
		Set(xr.GetFeature<FoveatedRenderingFeature>(), o => {
			o.Find("useEyeTracking").boolValue = false; // Quest 3 has none, and it would add permissions
			o.Find("enableSubsampledLayout").boolValue = true;
		});
		EditorUtility.SetDirty(xr);
	}

	static void Boot() {
		Directory.CreateDirectory(Path.GetDirectoryName(BootScene));
		if (!File.Exists(BootScene)) {
			var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
			new GameObject("SPDVR").AddComponent<App.Bootstrap>();
			RenderSettings.skybox = null;
			RenderSettings.ambientMode = AmbientMode.Flat;
			RenderSettings.ambientLight = new Color(0.35f, 0.35f, 0.4f);
			RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
			RenderSettings.fog = false;
			if (!EditorSceneManager.SaveScene(scene, BootScene)) throw new Exception("the Boot scene could not be saved");
		}
		EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScene, true) };
	}

	/// Unity's own checks of the OpenXR project settings. Returns the number of errors.
	public static int Validate() {
		var issues = new List<OpenXRFeature.ValidationRule>();
		OpenXRProjectValidation.GetCurrentValidationIssues(issues, BuildTargetGroup.Android);
		int errors = 0;
		foreach (var i in issues) {
			if (i.error) errors++;
			Debug.Log("XR validation " + (i.error ? "ERROR: " : "note: ") + i.message);
		}
		return errors;
	}
}
}
