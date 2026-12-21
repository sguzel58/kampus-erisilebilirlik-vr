using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Campus.Editor
{
    // Batch mod:  Unity.exe -batchmode -quit -projectPath . -executeMethod Campus.Editor.BuildTools.BuildWindows
    //             Unity.exe -batchmode -quit -projectPath . -executeMethod Campus.Editor.BuildTools.BuildAndroid
    public static class BuildTools
    {
        const string Scenes="Assets/CampusAccessibility/Scenes/";
        static readonly string[] Zones={"BinaOnu","RealCampus","KoridorA","KoridorB","KoridorC"};
        static string[] Existing(params string[] names)=>names.Select(n=>Scenes+n+".unity").Where(File.Exists).ToArray();
        static string[] Desktop=>Existing(new[]{"MainMenu"}.Concat(Zones).ToArray());
        // Quest'te IMGUI menüsü görünmez; gezi doğrudan bina önünde VR'da başlar
        static string[] Quest=>Existing(Zones);

        [MenuItem("Campus/Proje ayarlarını uygula (D3D12, Quest 2)")]
        public static void Configure()
        {
            PlayerSettings.companyName="BUU Muhendislik";
            PlayerSettings.productName="Kampus Erisilebilirligi VR";
            PlayerSettings.bundleVersion="2.0";
            PlayerSettings.colorSpace=ColorSpace.Linear;
            // aras-p Gaussian Splatting: Windows'ta D3D12/Vulkan, Android'de Vulkan zorunlu (D3D11, GLES çalışmaz)
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D12,GraphicsDeviceType.Vulkan});
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"edu.uludag.kampuserisim");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android,true);
            PlayerSettings.runInBackground=true;
            for(int q=0;q<QualitySettings.names.Length;q++){QualitySettings.SetQualityLevel(q,false);QualitySettings.antiAliasing=4;QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;}
            EditorBuildSettings.scenes=Desktop.Select(s=>new EditorBuildSettingsScene(s,true)).ToArray();
            ConfigureXR(BuildTargetGroup.Standalone,false);
            ConfigureXR(BuildTargetGroup.Android,true);
            AssetDatabase.SaveAssets();
            Debug.Log("[BuildTools] Ayarlar uygulandı.");
        }

        static void ConfigureXR(BuildTargetGroup group,bool startOnLaunch)
        {
            if(!EditorBuildSettings.TryGetConfigObject<XRGeneralSettingsPerBuildTarget>(XRGeneralSettings.k_SettingsKey,out var settings)||!settings)
            {
                settings=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings,"Assets/CampusAccessibility/CampusXR.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,settings,true);
            }
            if(!settings.HasManagerSettingsForBuildTarget(group))settings.CreateDefaultManagerSettingsForBuildTarget(group);
            var general=settings.SettingsForBuildTarget(group);
            // PC: VR menüden istenince başlar (başlık yoksa masaüstü). Quest: açılışta başlar.
            general.InitManagerOnStart=startOnLaunch;
            EditorUtility.SetDirty(general);
            if(!general.Manager.activeLoaders.Any(l=>l is OpenXRLoader))
                XRPackageMetadataStore.AssignLoader(general.Manager,typeof(OpenXRLoader).FullName,group);
            FeatureHelpers.RefreshFeatures(group);
            var config=OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if(!config){Debug.LogError("[BuildTools] OpenXR ayarı yok: "+group);return;}
            config.renderMode=OpenXRSettings.RenderMode.MultiPass;
            Enable(config.GetFeature<OculusTouchControllerProfile>());
            Enable(config.GetFeature<KHRSimpleControllerProfile>());
            if(group==BuildTargetGroup.Android)Enable(config.GetFeature<MetaQuestFeature>());
            EditorUtility.SetDirty(config);
        }
        static void Enable(UnityEngine.XR.OpenXR.Features.OpenXRFeature f)
        {
            if(!f)return;
            f.enabled=true;EditorUtility.SetDirty(f);
        }

        public static void BuildWindows()=>Build(BuildTarget.StandaloneWindows64,Desktop,"Builds/Windows/KampusErisim.exe");
        public static void BuildAndroid()=>Build(BuildTarget.Android,Quest,"Builds/Android/KampusErisim.apk");

        static void Build(BuildTarget target,string[] scenes,string output)
        {
            Configure();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=scenes,locationPathName=output,target=target,options=BuildOptions.None});
            var s=report.summary;
            Debug.Log($"[BuildTools] {target}: {s.result}, {s.totalErrors} hata, {s.totalSize/1048576} MB, {s.totalTime}");
            if(Application.isBatchMode)EditorApplication.Exit(s.result==BuildResult.Succeeded?0:1);
        }
    }
}
