using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
using System;

public static class WildBuild {
    [MenuItem("伪鹿/Build Windows x64")]
    public static void Windows(){
        string scene="Assets/Wildveil.unity";
        if(!File.Exists(scene)){
            var fresh=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            if(!EditorSceneManager.SaveScene(fresh,scene))throw new Exception("Cannot save boot scene");
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scene,true)};
        foreach(var name in new[]{"Canopy","Glimmer","Sky","Footing","Twilight","Beacon","Pelage"}){
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/"+name+".shader");
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Shader failed to import: "+name);
        }
        PlayerSettings.productName="伪鹿";
        PlayerSettings.companyName="Pinewatch";
        string version=File.ReadAllText("VERSION").Trim();
        PlayerSettings.bundleVersion=version;
        PlayerSettings.runInBackground=true;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1600;
        PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.colorSpace=ColorSpace.Gamma;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Standalone,ManagedStrippingLevel.Disabled);
        AssetDatabase.SaveAssets();
        var root=Environment.GetEnvironmentVariable("WILDVEIL_BUILD")??Path.GetFullPath("../Weilu-"+version);
        Directory.CreateDirectory(root);
        var report=BuildPipeline.BuildPlayer(new[]{scene},Path.Combine(root,"伪鹿.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Windows build failed "+report.summary.totalErrors);
        var data=Path.Combine(root,"伪鹿_Data","StreamingAssets");
        foreach(string asset in Directory.GetFiles(Application.streamingAssetsPath,"*",SearchOption.AllDirectories)){
            if(asset.EndsWith(".meta"))continue;
            var relative=asset.Substring(Application.streamingAssetsPath.Length+1);
            var playerFile=new FileInfo(Path.Combine(data,relative));
            if(!playerFile.Exists||playerFile.Length!=new FileInfo(asset).Length)
                throw new IOException("Incomplete StreamingAssets in player: "+relative);
        }
        File.Copy("README.md",Path.Combine(root,"README.md"),true);
        File.Copy("VERSION",Path.Combine(root,"VERSION"),true);
        var command=new System.Diagnostics.ProcessStartInfo(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
            @"/nologo /utf8output /target:exe /codepage:65001 /optimize+ /resource:Tools\release.pub.xml,release.pub.xml /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:"""+Path.Combine(root,"Weilu.Update.exe")+@""" Tools\Updater.cs"){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true
        };
        using(var compiler=System.Diagnostics.Process.Start(command)){
            var output=compiler.StandardOutput.ReadToEnd();compiler.WaitForExit();
            if(compiler.ExitCode!=0)throw new Exception("Updater build failed: "+output);
        }
        Debug.Log("WILDVEIL BUILD COMPLETE");
    }
}
