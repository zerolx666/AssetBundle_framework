using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using AssetBundleFrameWork.Editor;
using UnityEditor;
using UnityEngine;

public static class Builder
{

    public  static readonly Vector2 collectRuleFileProgress = new Vector2(0,0.2f);
    
    private static readonly Profiler ms_BuildProfiler = new Profiler(nameof(Builder));
    private static readonly Profiler ms_LoadBuildSettingProfiler = ms_BuildProfiler.CreateChild(nameof(LoadSetting));
    private static readonly Profiler ms_SwitchPlatformSettingProfiler = ms_BuildProfiler.CreateChild(nameof(SwitchPlatform));
    private static readonly Profiler ms_CollectProfiler = ms_BuildProfiler.CreateChild(nameof(Collect));
    private static readonly Profiler ms_CollectBuildSettingProfiler = ms_BuildProfiler.CreateChild("CollectBuildSettingFile");
    
    
    
    
    #if UNITY_IOS
        private const string PLATFORM ="IOS";
    #elif UNITY_ANDROID
        private const string PLATFORM ="ANDROID";
    #else
        private const string PLATFORM ="WINDOWS";
    #endif
    /// <summary>
    /// 打包设置
    /// </summary>
    public static BuildSetting buildSetting { get;private set; }
    
    /// <summary>
    /// 打包配置
    /// </summary>
    public readonly static string BuildSettingPath = Path.GetFullPath("BuildSetting.xml").Replace("\\", "/");
    
    /// <summary>
    /// 打包目录
    /// </summary>
    public static string buildPath { get; set; }
    
    #region Build MenuItem
    //在unity的编辑器上面产生了tools的选项
    [MenuItem("Tools/ResBuild/Windows")]
    public static void BuildWindows()
    { 
        Debug.Log("Buildwindow!");
        Build();
    }
    
    //选择打包的平台，win\ios\android
    public static void SwitchPlatform()
    {
        string platform = PLATFORM;
        switch (platform)
        {
            case "WINDOWS":
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone,
                    BuildTarget.StandaloneWindows64);
                break;
            case "ANDROID":
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,
                    BuildTarget.Android);
                break;
            case "IOS":
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS,
                    BuildTarget.iOS);
                break;
        }
    }
    
    //加载配置
    public static BuildSetting LoadSetting(string settingpath)
    {
        buildSetting =XmlUtility.Read<BuildSetting>(settingpath);
        
        //读失败
        if (buildSetting == null)
        {
            throw new Exception($"load setting failed,settingpath:{settingpath}");
        }
        
        //初始化
        (buildSetting as ISupportInitialize)?.EndInit();

        buildPath = Path.GetFullPath(buildSetting.buildRoot).Replace("\\","/");
        if (buildPath.Length > 0 && buildPath[buildPath.Length - 1] != '/')
        {
            buildPath += "/";
        }

        buildPath += $"{PLATFORM}/";
        
        return buildSetting;
        
    }

    private static void Build()
    {
        ms_BuildProfiler.Start();
        
        ms_SwitchPlatformSettingProfiler.Start();
        SwitchPlatform();
        ms_SwitchPlatformSettingProfiler.Stop();
        
        ms_LoadBuildSettingProfiler.Start();
        LoadSetting(BuildSettingPath);
        ms_LoadBuildSettingProfiler.Stop();
        
        //搜集bundle信息
        ms_CollectProfiler.Start();
        Dictionary<string, List<string>> bundleDic = Collect();
        ms_CollectProfiler.Stop();
        
        ms_BuildProfiler.Stop();
        
        Debug.Log("Build Complete");
    }
    /// <summary>
    /// 收集打包bundle的信息
    /// </summary>
    /// <returns></returns>
    private static Dictionary<string, List<string>> Collect()
    {
        //获取所有在打包设置的文件列表
        ms_CollectBuildSettingProfiler.Start();
        HashSet<string> files = buildSetting.Collect();
        ms_CollectBuildSettingProfiler.Stop();
        //TODO
    }

    
    /// <summary>
    /// 获取指定路径的文件
    /// </summary>
    /// <param name="path"></param>
    /// <param name="prefix"></param>
    /// <param name="xuffixes"></param>
    /// <returns></returns>
    public static List<string> GetFiles(string path, string prefix,params string[] xuffixes)
    {
        //TODO
        List<string> result =new List<string>();
        return result;
    }
    
    #endregion
}
