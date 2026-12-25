using Object=UnityEngine.Object;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

namespace SakuraMail
{
    public static class Campus
    {
        const string Boot = "Assets/Scenes/Boot.unity";
        internal const string Stage = "Assets/Scenes/Garden.unity";
        public static void EnableInstances()
        {
            var ids = AssetDatabase.FindAssets("t:Material",
                new[] { "Assets/Models" });
            foreach (var id in ids)
            {
                string path = AssetDatabase.GUIDToAssetPath(id);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
        }
        static void Compress(TextureImporter ti)
        {
            // Сохраняем размер текстуры воды и применяем BC7 для Windows.
            var settings = ti.GetPlatformTextureSettings("Standalone");
            settings.overridden = true;
            settings.maxTextureSize = 4096;
            settings.format = TextureImporterFormat.BC7;
            settings.compressionQuality = 90;
            ti.SetPlatformTextureSettings(settings);
        }
        public static void Background()
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/Garden.png");
            Compress(ti);
            ti.SaveAndReimport();
            Debug.Log("MAIL BC7 "+AssetDatabase.LoadAssetAtPath<Texture2D>(ti.assetPath).format);
        }

        public static void Generate()
        {
            var ti=(TextureImporter)AssetImporter.GetAtPath("Assets/Art/Garden.png");
            ti.textureType=TextureImporterType.Default;
            ti.mipmapEnabled=false;
            ti.maxTextureSize=4096;
            ti.wrapMode=TextureWrapMode.Clamp;
            Compress(ti);
            ti.SaveAndReimport();
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(ti.assetPath);
            Debug.Log("MAIL TEXTURE "+tex.width+" "+tex.format);
            var entry=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var boot=new GameObject("Start").AddComponent<Launch>();
            var first=boot.gameObject.AddComponent<Camera>();
            first.clearFlags=CameraClearFlags.SolidColor;
            first.backgroundColor=new Color(1,.75f,.84f);
            EditorSceneManager.SaveScene(entry,Boot);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var cam=new GameObject("Main Camera").AddComponent<Camera>();
            cam.gameObject.tag="MainCamera";
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.99f,.755f,.843f);
            cam.allowHDR=false;cam.allowMSAA=true;
            cam.fieldOfView=27f;cam.nearClipPlane=.17f;cam.farClipPlane=62;
            Kitten.Place(cam,46,-12,V.up*.20f,24.1f);
            cam.gameObject.AddComponent<AudioListener>();
            var sun=new GameObject("Sunset").AddComponent<Light>();
            sun.transform.rotation=Quaternion.Euler(51,-36,0);
            sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;
            sun.shadowBias=.024f;sun.shadowNormalBias=.12f;sun.shadowStrength=.90f;
            sun.shadowCustomResolution=2048;
            QualitySettings.shadowDistance=50;
            QualitySettings.antiAliasing=4;
            var game=new GameObject("Sakura Mail").AddComponent<Kitten>();
            game.lens=cam;
            Island.Stage(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Garden.png"));
            Figures.Cat(game);
            Figures.Mail(game);
            game.wind=new GameObject("Orchard").AddComponent<BlossomWind>();
            for(int i=0;i<180;i++)
            {
                var item=Clay.Ball(game.wind.transform,i%2==0?"FF649D":"FFC6CC",V.zero,new V(.083f,.024f,.146f));
                item.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
            game.wind.Move(0);
            EnableInstances();
            EditorSceneManager.SaveScene(scene,Stage);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Boot,true),new EditorBuildSettingsScene(Stage,true)};
            PlayerSettings.companyName="Pavlova";PlayerSettings.productName="Sakura Garden 3D";
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.defaultIsNativeResolution=false;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D12,GraphicsDeviceType.Direct3D11});
            AssetDatabase.SaveAssets();
            Debug.Log("MAIL SCENE READY");
        }
        public static void BuildFirst()
        {
            Generate();
            Windows();
        }
        [MenuItem("Почта/Открыть сад")]
        public static void Open()
        {
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Stage);
        }
        [MenuItem("Почта/Собрать для Windows")]
        public static void Windows()
        {
            Directory.CreateDirectory("Build");
            // Обе сборки выпускаются без подключения отладчика.
            EditorUserBuildSettings.development=false;
            PlayerSettings.SetManagedStrippingLevel(
                UnityEditor.Build.NamedBuildTarget.Standalone,
                ManagedStrippingLevel.Medium);
            var info=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]{Boot,Stage},target=BuildTarget.StandaloneWindows64,
                locationPathName="Build/SakuraMail.exe",
                options=BuildOptions.CompressWithLz4HC
            });
            Debug.Log("BUILD "+info.summary.result+" | errors "+info.summary.totalErrors+" | warnings "+info.summary.totalWarnings);
            if(info.summary.result!=BuildResult.Succeeded)throw new IOException("Standalone failed");
        }
    }
}
