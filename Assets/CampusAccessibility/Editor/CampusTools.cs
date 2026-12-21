using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace Campus.Editor
{
    public static class CampusTools
    {
        const string Scenes="Assets/CampusAccessibility/Scenes/";
        [InitializeOnLoadMethod]
        static void FirstOpen()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state!=PlayModeStateChange.ExitingEditMode)return;
                var preview=GameObject.Find("Editör önizlemesi");
                if(preview && preview.CompareTag("EditorOnly"))Object.DestroyImmediate(preview);
            };
            EditorApplication.delayCall+=()=>{
                if(Application.isBatchMode||EditorApplication.isPlayingOrWillChangePlaymode)return;
                var active=SceneManager.GetActiveScene();
                if(active.isDirty||!string.IsNullOrEmpty(active.path)||SceneManager.sceneCount!=1)return;
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Scenes+"MainMenu.unity"))
                    EditorSceneManager.OpenScene(Scenes+"MainMenu.unity");
            };
        }
        [MenuItem("Campus/OpenXR kur (Windows)")]
        public static void ConfigureXR()
        {
            const BuildTargetGroup group=BuildTargetGroup.Standalone;
            if(!EditorBuildSettings.TryGetConfigObject<XRGeneralSettingsPerBuildTarget>(XRGeneralSettings.k_SettingsKey,out var settings)||!settings)
            {
                settings=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings,AssetDatabase.GenerateUniqueAssetPath("Assets/CampusAccessibility/CampusXR.asset"));
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,settings,true);
            }
            if(!settings.HasManagerSettingsForBuildTarget(group))settings.CreateDefaultManagerSettingsForBuildTarget(group);
            var general=settings.SettingsForBuildTarget(group);
            general.InitManagerOnStart=false;
            EditorUtility.SetDirty(general);
            if(!general.Manager.activeLoaders.Any(l=>l is OpenXRLoader))
                XRPackageMetadataStore.AssignLoader(general.Manager,typeof(OpenXRLoader).FullName,group);
            AssetDatabase.SaveAssets();
            EditorApplication.delayCall+=()=>{
                FeatureHelpers.RefreshFeatures(group);
                var config=OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if(!config){Debug.LogWarning("OpenXR ayarlarını Project Settings üzerinden denetleyin.");return;}
                config.renderMode=OpenXRSettings.RenderMode.MultiPass;
                var touch=config.GetFeature<OculusTouchControllerProfile>();
                if(touch){touch.enabled=true;EditorUtility.SetDirty(touch);}
                var simple=config.GetFeature<KHRSimpleControllerProfile>();
                if(simple){simple.enabled=true;EditorUtility.SetDirty(simple);}
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            };
        }
    }
}
