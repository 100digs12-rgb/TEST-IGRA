using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Abyss.Editor
{
    public static partial class Delivery
    {
        static readonly string[] SceneNames={"Boot","Tavern","Factory","Shaft"};
        static string ScenePath(string key)=>"Assets/Scenes/"+key+".unity";
        static void Configure()
        {
            var icons=new[]{Get<Texture2D>(Art+"Insignia.png")};
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown,icons,IconKind.Any);
            int count=PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone,IconKind.Any).Length;
            if(count>0) PlayerSettings.SetIcons(NamedBuildTarget.Standalone,Enumerable.Repeat(icons[0],count).ToArray(),IconKind.Any);
            PlayerSettings.companyName="Seeker Workshop";
            PlayerSettings.productName="ТЕСТ-ИГРА";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.seekerworkshop.testgame");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone,ManagedStrippingLevel.Disabled);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
            PlayerSettings.defaultScreenWidth=1280;
            PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.runInBackground=true;
            PlayerSettings.forceSingleInstance=false;
            PlayerSettings.SplashScreen.show=false;
            PlayerSettings.SplashScreen.showUnityLogo=false;
            PlayerSettings.bundleVersion="1.1.0";
            PlayerSettings.visibleInBackground=true;
            foreach(string key in SceneNames)
            {
                if(File.Exists(ScenePath(key)))continue;
                Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                if(key=="Boot") new GameObject("Первая вылазка",typeof(GameApp));
                else new GameObject(key+" • окружение");
                EditorSceneManager.SaveScene(scene,ScenePath(key));
            }
            EditorBuildSettings.scenes=SceneNames.Select(s=>new EditorBuildSettingsScene(ScenePath(s),true)).ToArray();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Первая вылазка/Подготовить ресурсы")]
        public static void Prepare()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Work);
            BuildArt();
            Configure();
            Inspect();
            EditorSceneManager.OpenScene(ScenePath("Boot"));
            Debug.Log("ABYSS Prepared");
        }

        [MenuItem("Первая вылазка/Собрать Windows x64")]
        public static void Build()
        {
            if(!File.Exists(CatalogPath)) Prepare();
            Configure();
            foreach(var path in Directory.GetFiles("Assets/Resources/Sound","*.wav"))
                if(AssetImporter.GetAtPath(path.Replace('\\','/')) is AudioImporter audio && AssetRules.SetPCM(audio))
                    audio.SaveAndReimport();
            string tag=Arg("-releaseTag","Test-1.1");
            if(!System.Text.RegularExpressions.Regex.IsMatch(tag, @"^[\w][\w.-]{0,35}$"))
                throw new ArgumentException("Некорректное имя сборки");
            if(tag.Equals("Test-1.0",StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Сборка 1.0 хранится отдельно. Укажите новую папку.");
            bool qa=!tag.Equals("Test-1.1",StringComparison.OrdinalIgnoreCase) &&
                !tag.Equals("Test-1.1-Preview",StringComparison.OrdinalIgnoreCase);
            string folder=Path.Combine(Root,"Builds/Windows",tag);
            Directory.CreateDirectory(folder);
            var build=new BuildPlayerOptions {
                target=BuildTarget.StandaloneWindows64,
                scenes=SceneNames.Select(ScenePath).ToArray(),
                locationPathName=Path.Combine(folder,"TestGame.exe"),
                options=BuildOptions.CompressWithLz4,
                extraScriptingDefines=qa?new[]{"ABYSS_QA"}:Array.Empty<string>()
            };
            BuildReport report=BuildPipeline.BuildPlayer(build);
            var totals=report.summary;
            Debug.Log($"ABYSS {tag}: {totals.result}, {totals.totalSize} bytes, {totals.totalTime}, {totals.totalErrors} errors, {totals.totalWarnings} warnings");
            if(totals.result!=BuildResult.Succeeded)throw new Exception("Сборка не завершена");
        }
    }
}
