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
    public  static readonly Vector2 ms_GetDependencyProgress = new Vector2(0,0.4f);
    
    
    private static readonly Profiler ms_BuildProfiler = new Profiler(nameof(Builder));
    private static readonly Profiler ms_LoadBuildSettingProfiler = ms_BuildProfiler.CreateChild(nameof(LoadSetting));
    private static readonly Profiler ms_SwitchPlatformSettingProfiler = ms_BuildProfiler.CreateChild(nameof(SwitchPlatform));
    private static readonly Profiler ms_CollectProfiler = ms_BuildProfiler.CreateChild(nameof(Collect));
    private static readonly Profiler ms_CollectBuildSettingProfiler = ms_BuildProfiler.CreateChild("CollectBuildSettingFile");
    private static readonly Profiler ms_CollectDependencyProfiler = ms_BuildProfiler.CreateChild(nameof(CollectDependency));
    
    
    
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
        
        //搜集所有文件的依赖关系
        ms_CollectDependencyProfiler.Start();
        Dictionary<string,List<string>> dependencyDic =CollectDependency(files);
        ms_CollectDependencyProfiler.Stop();
    }
    
    
    /// <summary>
    /// 收集指定文件集合的所依赖信息
    /// </summary>
    /// <returns></returns>
    private static Dictionary<string,List<string>> CollectDependency(ICollection<string> files)
    {
        float min = ms_GetDependencyProgress.x;
        float max = ms_GetDependencyProgress.y;

        Dictionary<string, List<string>> dependencyDic = new Dictionary<string,List<string>>();
        
        //声明fileList后，不需要递归了
        List<string> fileList = new List<string>(files);

        for (int i = 0; i < fileList.Count; i++)
        {
            string assetUrl = fileList[i];
            if (dependencyDic.ContainsKey(assetUrl))
                continue;

            if (i % 10 == 0)
            {
                //只能大概模拟进度
                float progress = min + (max - min) * ((float)i / (files.Count * 3));
                EditorUtility.DisplayProgressBar($"{nameof(CollectDependency)}","搜集依赖信息",progress);
                
            }

            string[] dependencies = AssetDatabase.GetDependencies(assetUrl, false);
            List<string> dependencylist = new List<string>(dependencies.Length);
            
            //过滤不符合要求的asset
            for (int ii =0;ii<dependencies.Length;ii++)
            {
                string tempAssetUrl = dependencies[ii];
                string extension = Path.GetExtension(tempAssetUrl).ToLower();

                if (string.IsNullOrEmpty(extension) || extension == ".cs" || extension == ".dll")
                    continue;
                dependencylist.Add(tempAssetUrl);
                
                if (!fileList.Contains(tempAssetUrl))
                {
                    fileList.Add(tempAssetUrl);
                }
                

            }
            dependencyDic.Add(assetUrl,dependencylist);
        }

        return dependencyDic;
    }
    
    
    /// <summary>
    /// 获取指定路径的文件
    /// </summary>
    /// <param name="path"></param>
    /// <param name="prefix"></param>
    /// <param name="xuffixes"></param>
    /// <returns></returns>
    public static List<string> GetFiles(string path, string prefix,params string[] suffixes)
    {
        string[] files = Directory.GetFiles(path, $"*.*", SearchOption.AllDirectories);
        List<string> result =new List<string>(files.Length);

        for (int i=0;i<files.Length;i++)
        {
            string file = files[i].Replace('\\', '/');

            if (prefix != null && file.StartsWith(prefix,StringComparison.InvariantCulture))
            {
                continue;
            }

            if (suffixes != null && suffixes.Length > 0)
            {
                bool exist = false;

                for (int ii=0;ii<suffixes.Length;ii++)
                {
                    string suffix = suffixes[ii];
                    if (file.EndsWith(suffix, StringComparison.InvariantCulture))
                    {
                        exist = true;
                        break;
                    }
                }

                if (!exist)
                    continue;
            }
            result.Add(file);

        }
        return result;
    }
    
    #endregion
}
