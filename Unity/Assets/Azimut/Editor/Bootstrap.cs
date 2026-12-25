using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System;
using System.IO;
using System.Reflection;

namespace Azimut.Editor {
    [InitializeOnLoad]
    public static class Bootstrap {
        const string Folder="Assets/Azimut/Generated";
        const string Scene=Folder+"/Start.unity";
        static Bootstrap(){
            if(!Application.isBatchMode)EditorApplication.delayCall+=FirstImport;
        }
        static void FirstImport(){
            if(!File.Exists(Scene)&&!EditorApplication.isPlayingOrWillChangePlaymode &&
                !UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) Prepare();
        }
        static RenderPipelineAsset Pipeline(){
            const string assetPath=Folder+"/AzimutURP.asset";
            var asset=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(assetPath);
            if(asset)return asset;
            const string package=", Unity.RenderPipelines.Universal.Runtime";
            const string ns="UnityEngine.Rendering.Universal.";
            Type dataType=Type.GetType(ns+"UniversalRendererData"+package,true);
            Type pipelineType=Type.GetType(ns+"UniversalRenderPipelineAsset"+package,true);
            string rendererPath=Folder+"/AzimutRenderer.asset";
            var data=AssetDatabase.LoadAssetAtPath<ScriptableObject>(rendererPath);
            if(!data){
                data=ScriptableObject.CreateInstance(dataType);
                AssetDatabase.CreateAsset(data,rendererPath);
            }
            var create=pipelineType.GetMethod("Create",BindingFlags.Public|BindingFlags.Static,null,
                new Type[]{Type.GetType(ns+"ScriptableRendererData"+package,true)},null);
            if(create==null)throw new InvalidOperationException("URP 17.3 factory not found");
            asset=(RenderPipelineAsset)create.Invoke(null,new object[]{data});
            AssetDatabase.CreateAsset(asset,assetPath);
            return asset;
        }
        [MenuItem("Azimut/Open training scene")]
        public static void Prepare(){
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Azimut/AppIcon.png");
            if(!icon)throw new FileNotFoundException("Azimut application icon missing");
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{icon});
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Azimut","Generated");
            var urp=Pipeline();
            GraphicsSettings.defaultRenderPipeline=urp;
            QualitySettings.renderPipeline=urp;
            // Keep the runtime material variants in the player when URP strips unused keywords.
            foreach(var kind in new[]{"Cutout","Soil"}){
                string path="Assets/Azimut/Resources/"+kind+".mat";
                if(AssetDatabase.LoadAssetAtPath<Material>(path))continue;
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                if(kind=="Cutout"){
                    mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cull",0);
                    mat.SetFloat("_Cutoff",.42f);mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType","TransparentCutout");mat.renderQueue=2450;
                    mat.mainTexture=Resources.Load<Texture2D>("Flora0");
                }else{
                    mat.SetTexture("_DetailAlbedoMap",Resources.Load<Texture2D>("Earth"));
                    mat.EnableKeyword("_DETAIL_MULX2");
                }
                AssetDatabase.CreateAsset(mat,path);
            }
            if(!File.Exists(Scene)){
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var camera=new GameObject("Main Camera",typeof(Camera));
                camera.tag="MainCamera";
                var light=new GameObject("Sun").AddComponent<Light>();
                light.type=LightType.Directional;light.shadows=LightShadows.Soft;
                light.intensity=1.35f;light.transform.rotation=Quaternion.Euler(48,-38,0);
                var game=new GameObject("Azimut").AddComponent<Game>();
                game.Lit=Shader.Find("Universal Render Pipeline/Lit");
                if(!game.Lit)throw new InvalidOperationException("URP Lit missing");
                if(!EditorSceneManager.SaveScene(scene,Scene))throw new IOException(Scene);
            }else EditorSceneManager.OpenScene(Scene);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Azimut/Build Mac Apple Silicon")]
        public static void AppleSilicon(){
#if UNITY_STANDALONE_OSX
            UnityEditor.OSXStandalone.UserBuildSettings.architecture=UnityEditor.Build.OSArchitecture.ARM64;
            Prepare();
            PlayerSettings.productName="Azimut";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.ddannass.azimut");
            PlayerSettings.resizableWindow=true;
            PlayerSettings.allowFullscreenSwitch=true;
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution=true;
            Directory.CreateDirectory("Builds/Mac");
            var report=BuildPipeline.BuildPlayer(new[]{Scene},"Builds/Mac/Azimut.app",BuildTarget.StandaloneOSX,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException(report.summary.result.ToString());
            Debug.Log("Azimut ARM64 build complete");
#else
            throw new InvalidOperationException("Select macOS as active build target first");
#endif
        }
        [MenuItem("Azimut/Build Linux x64")]
        public static void Linux(){
            Prepare();
            PlayerSettings.resizableWindow=true;
            PlayerSettings.allowFullscreenSwitch=true;
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution=true;
            Directory.CreateDirectory("Builds/Linux");
            var report=BuildPipeline.BuildPlayer(new[]{Scene},"Builds/Linux/Azimut.x86_64",BuildTarget.StandaloneLinux64,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException(report.summary.result.ToString());
            Debug.Log("Azimut Linux build complete");
        }
        [MenuItem("Azimut/Build Windows x64")]
        public static void Windows(){
            Prepare();
            PlayerSettings.resizableWindow=true;
            PlayerSettings.allowFullscreenSwitch=true;
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution=true;
            Directory.CreateDirectory("Builds/Windows");
            var report=BuildPipeline.BuildPlayer(new[]{Scene},"Builds/Windows/Azimut.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException(report.summary.result.ToString());
            Debug.Log("Azimut Windows build complete");
        }
    }
}
