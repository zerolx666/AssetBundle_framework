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
    public  static readonly Vector2 ms_CollectBundleInfoProgress = new Vector2(0.4f,0.5f);
    
    
    private static readonly Profiler ms_BuildProfiler = new Profiler(nameof(Builder));
    private static readonly Profiler ms_LoadBuildSettingProfiler = ms_BuildProfiler.CreateChild(nameof(LoadSetting));
    private static readonly Profiler ms_SwitchPlatformSettingProfiler = ms_BuildProfiler.CreateChild(nameof(SwitchPlatform));
    private static readonly Profiler ms_CollectProfiler = ms_BuildProfiler.CreateChild(nameof(Collect));
    private static readonly Profiler ms_CollectBuildSettingProfiler = ms_BuildProfiler.CreateChild("CollectBuildSettingFile");
    private static readonly Profiler ms_CollectDependencyProfiler = ms_BuildProfiler.CreateChild(nameof(CollectDependency));
    private static readonly Profiler ms_CollectBundleProfiler = ms_BuildProfiler.CreateChild(nameof(CollectBundle));
    
    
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
        //获取绝对路径，而且把反斜杠 \ 替换为正斜杠 /，因为有些平台不支持反斜杠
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
        
        //标记所有资源的信息
        Dictionary<string,EResourceType> assetDic = new Dictionary<string,EResourceType>();
        
        //被打包配置分析到的直接设置为Direct
        foreach (string url in files)
        {
            assetDic.Add(url,EResourceType.Direct);
        }
        //依赖的资源被标记为dependency，已经存在的说明是direct的资源
        foreach (string url in dependencyDic.Keys)
        {
            if (!assetDic.ContainsKey(url))
            {
                assetDic.Add(url,EResourceType.Dependency);
            }
        }
        //该字段保存的是bundle对应的资源
        ms_CollectBundleProfiler.Start();
        Dictionary<string,List<string>> bundleDic = CollectBundle(buildSetting,assetDic,dependencyDic);
        ms_CollectBundleProfiler.Stop();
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
    private static Dictionary<string,List<string>> CollectBundle
        (BuildSetting buildSetting,Dictionary<string,EResourceType> assetDic,Dictionary<string,List<string>> dependencyDic)
    {
        float min = ms_CollectBundleInfoProgress.x;
        float max = ms_CollectBundleInfoProgress.y;
        
        EditorUtility.DisplayProgressBar($"{nameof(CollectBundle)}","搜集bundle信息",min);
        Dictionary<string, List<string>> bundleDic = new Dictionary<string, List<string>>();
        //外部资源
        List<string> notInRuleList = new List<string>();

        int index = 0;
        foreach (KeyValuePair<string, EResourceType> pair in assetDic)
        {
            index++;
            string assetUrl = pair.Key;
            string bundleName = buildSetting.GetBundleName(assetUrl,pair.Value);
            
            //没有bundlename的资源作为外部资源
            if (bundleName == null)
            {
                notInRuleList.Add(assetUrl);
            }

            List<string> list;  
            if (bundleDic.TryGetValue(bundleName, out list))
            {
                list =new List<string>();
                bundleDic.Add(bundleName, list);
            }
            
            list.Add(assetUrl);
            
            EditorUtility.DisplayProgressBar($"{nameof(CollectBundle)}","搜集bundle信息",min+(max-min)*((float)index/assetDic.Count));

            if (notInRuleList.Count > 0)
            {
                string message = string.Empty;
                for (int i = 0; i < notInRuleList.Count; i++)
                {
                    message += "\n" + notInRuleList[i];
                }
                EditorUtility.ClearProgressBar();
                throw new Exception($"资源不在打包规则，或者后缀不匹配！！！{message}");
                
            }

            foreach (List<string> lsit in bundleDic.Values)
            {
                list.Sort();
            }
            
            return bundleDic;
        }
     
        
    }
    
    
    /// <summary>
    /// 获取指定路径的文件，
    /// 递归扫描 buildItem.assetPath 指定的目录及其子目录，把符合后缀规则的文件路径存到 tempFiles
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

                for (int ii=0; ii < suffixes.Length; ii++)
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
