using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using AssetBundleFrameWork.Editor;
using UnityEditor;
using UnityEngine;

public static class Builder
{

    public  static readonly Vector2 collectRuleFileProgress = new Vector2(0,0.2f);
    public  static readonly Vector2 ms_GetDependencyProgress = new Vector2(0,0.4f);
    public  static readonly Vector2 ms_CollectBundleInfoProgress = new Vector2(0.4f,0.5f);
    public  static readonly Vector2 ms_GenerateManifestProgress = new Vector2(0.5f,0.6f);
    public  static readonly Vector2 ms_BuildBundleProgress = new Vector2(0.6f,0.7f);
    private static readonly Vector2 ms_ClearBundleProgress = new Vector2(0.7f, 0.9f);
    private static readonly Vector2 ms_BuildManifestProgress = new Vector2(0.9f, 1f);
    
    private static readonly Profiler ms_BuildProfiler = new Profiler(nameof(Builder));
    private static readonly Profiler ms_LoadBuildSettingProfiler = ms_BuildProfiler.CreateChild(nameof(LoadSetting));
    private static readonly Profiler ms_SwitchPlatformSettingProfiler = ms_BuildProfiler.CreateChild(nameof(SwitchPlatform));
    private static readonly Profiler ms_CollectProfiler = ms_BuildProfiler.CreateChild(nameof(Collect));
    private static readonly Profiler ms_CollectBuildSettingProfiler = ms_CollectProfiler.CreateChild("CollectBuildSettingFile");
    private static readonly Profiler ms_CollectDependencyProfiler = ms_CollectProfiler.CreateChild(nameof(CollectDependency));
    private static readonly Profiler ms_CollectBundleProfiler = ms_CollectProfiler.CreateChild(nameof(CollectBundle));
    private static readonly Profiler ms_GenerateManifestProfiler = ms_CollectProfiler.CreateChild(nameof(GenerateManifest));
    private static readonly Profiler ms_BuildBundleProfiler = ms_BuildProfiler.CreateChild(nameof(BuildBundle));
    private static readonly Profiler ms_ClearBundleProfiler = ms_BuildProfiler.CreateChild(nameof(ClearAssetBundle));
    private static readonly Profiler ms_BuildManifestBundleProfiler = ms_BuildProfiler.CreateChild(nameof(BuildManifest));


    #if UNITY_IOS
        private const string PLATFORM ="IOS";
    #elif UNITY_ANDROID
        private const string PLATFORM ="ANDROID";
    #else
        private const string PLATFORM ="WINDOWS";
    #endif
    
    //bundle后缀
    public const string BUNDLE_SUFFIX = ".ab";
    public const string BUNDLE_MANIFEST_SUFFIX = ".manifest";
    
    //bundle描述文件名称
    public const string MANIFEST = "manifest";
    public static readonly ParallelOptions ParallelOptions = new ParallelOptions()
    {
        MaxDegreeOfParallelism = Environment.ProcessorCount * 2
    };
    
    //bundle打包Options
    //注意具体的压缩方式会考察
    public readonly static BuildAssetBundleOptions BuildAssetBundleOptions = 
        BuildAssetBundleOptions.ChunkBasedCompression | 
        BuildAssetBundleOptions.DeterministicAssetBundle | 
        BuildAssetBundleOptions.StrictMode |
        BuildAssetBundleOptions.DisableLoadAssetByFileName | 
        BuildAssetBundleOptions.DisableLoadAssetByFileNameWithExtension;
    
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
    
    /// <summary>
    /// 临时目录，临时生成的文件都统一放在该目录
    /// </summary>
    public readonly static string TempPath =Path.GetFullPath(Path.Combine(Application.dataPath, "Temp")).Replace("\\","/");

    /// <summary>
    /// 资源描述--文本
    /// </summary>
    public readonly static string ResourcePath_Text = $"{TempPath}/Resource.txt";
    
    /// <summary>
    /// 资源描述--二进制
    /// </summary>
    public readonly static string ResourcePath_Binary = $"{TempPath}/Resource.bytes";
    
    /// <summary>
    /// Bundle描述--文本
    /// </summary>
    public readonly static string BundlePath_Text = $"{TempPath}/Bundle.txt";
    
    /// <summary>
    /// Bundle描述--二进制
    /// </summary>
    public readonly static string BundlePath_Binary = $"{TempPath}/Bundle.bytes";
    
    /// <summary>
    /// 资源依赖描述--文本
    /// </summary>
    public readonly static string DependencyPath_Text = $"{TempPath}/Dependency.txt";
    
    /// <summary>
    /// 资源依赖描述--二进制
    /// </summary>
    public readonly static string DependencyPath_Binary = $"{TempPath}/Dependency.bytes";
    
    /// <summary>
    /// 临时目录,临时文件的ab包都放在该文件夹，打包完成后会移除
    /// </summary>
    public readonly static string TempBuildPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../TempBuild")).Replace("\\", "/");
    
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
        
        //搜集bundle信息，
        //bundleDic：bundle名称->资源路径列表，记录一个包包含哪些资源
        ms_CollectProfiler.Start();
        Dictionary<string, List<string>> bundleDic = Collect();
        ms_CollectProfiler.Stop();
        
        //打包assetbundle
        ms_BuildBundleProfiler.Start();
        BuildBundle(bundleDic);
        ms_BuildBundleProfiler.Stop();
        
        //清空多余文件
        ms_ClearBundleProfiler.Start();
        ClearAssetBundle(buildPath, bundleDic);
        ms_ClearBundleProfiler.Stop();

        //把描述文件打包bundle
        ms_BuildManifestBundleProfiler.Start();
        BuildManifest();
        ms_BuildManifestBundleProfiler.Stop();
        
        EditorUtility.ClearProgressBar();

        ms_BuildProfiler.Stop();

        Debug.Log($"打包完成{ms_BuildProfiler}");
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
        //dependencyDic:KEY:资源路径，value:依赖资源路径列表，记录一个资源引用哪些资源
        Dictionary<string,List<string>> dependencyDic = CollectDependency(files);
        ms_CollectDependencyProfiler.Stop();
        
        //标记所有资源的信息
        //assetDic=KEY资源路径 → VALUE资源类型,记录资源的来源类型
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
        //该bundleDic字段保存的是bundle对应的资源
        //k=包名，v= 资源路径列表
        ms_CollectBundleProfiler.Start();
        Dictionary<string,List<string>> bundleDic = CollectBundle(buildSetting,assetDic,dependencyDic);
        ms_CollectBundleProfiler.Stop();
        
        //生成manifest文件
        ms_GenerateManifestProfiler.Start();
        GenerateManifest(assetDic,bundleDic,dependencyDic);
        ms_GenerateManifestProfiler.Stop();
        
        return bundleDic;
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
            //避免重复处理
            if (dependencyDic.ContainsKey(assetUrl))
                continue;
            
            if (i % 10 == 0)
            {
                //只能大概模拟进度
                float progress = min + (max - min) * ((float)i / (files.Count * 3));
                EditorUtility.DisplayProgressBar($"{nameof(CollectDependency)}","搜集依赖信息",progress);
                
            }
            
            //查询当前资源的直接依赖
            string[] dependencies = AssetDatabase.GetDependencies(assetUrl, false);
            List<string> dependencylist = new List<string>(dependencies.Length);
            
            //过滤不符合要求的asset
            for (int ii =0;ii<dependencies.Length;ii++)
            {
                string tempAssetUrl = dependencies[ii];
                
                //取得资源路径的扩展名，并把它转换成小写，保存到 extension 变量中
                string extension = Path.GetExtension(tempAssetUrl).ToLower();
                //排除代码文件
                if (string.IsNullOrEmpty(extension) || extension == ".cs" || extension == ".dll")
                    continue;
                
                dependencylist.Add(tempAssetUrl);
                
                //如果它还不在待检查列表中，就加入列表，之后继续检查它自身的依赖。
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
    /// 它逐个检查资源应该属于哪个 AssetBundle，然后按 Bundle 名称把资源归类
    /// 最后返回“Bundle 名称 → 资源列表”的字典
    /// </summary>
    /// <param name="buildSetting"></param>
    /// <param name="assetDic"></param>
    /// <param name="dependencyDic"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    private static Dictionary<string,List<string>> CollectBundle
        (BuildSetting buildSetting,Dictionary<string,EResourceType> assetDic,Dictionary<string,List<string>> dependencyDic)
    {
        //进度条
        float min = ms_CollectBundleInfoProgress.x;
        float max = ms_CollectBundleInfoProgress.y;
        EditorUtility.DisplayProgressBar($"{nameof(CollectBundle)}","搜集bundle信息",min);
        
        
        //最终结果，Bundle 名称 -> 资源路径列表
        Dictionary<string, List<string>> bundleDic = new Dictionary<string, List<string>>();
        //暂存那些没有得到 Bundle 名称的资源
        List<string> notInRuleList = new List<string>();

        int index = 0;
        foreach (KeyValuePair<string, EResourceType> pair in assetDic)
        {
            index++;
            string assetUrl = pair.Key;
            
            //// 根据资源路径和资源类型，计算它所属的 Bundle
            string bundleName = buildSetting.GetBundleName(assetUrl, pair.Value);

            //没有bundlename的资源会把它记录到未匹配列表
            if (bundleName == null)
            {
                notInRuleList.Add(assetUrl);
                continue;
            }
            
            //按bundle名称分组
            List<string> list;
            // 第一次遇到这个 Bundle 时，创建资源列表
            if (!bundleDic.TryGetValue(bundleName, out list))
            {
                list = new List<string>();
                bundleDic.Add(bundleName, list);
            }
            //把当前资源路径加入该 Bundle 的资源列表
            list.Add(assetUrl);

            EditorUtility.DisplayProgressBar($"{nameof(CollectBundle)}", "搜集bundle信息",
                min + (max - min) * ((float)index / assetDic.Count));
        }
        //检查是否有资源没有匹配规则
        if (notInRuleList.Count > 0)
        {
            string message = string.Empty;
            //拼凑错误信息
            for (int i = 0; i < notInRuleList.Count; i++)
            {
                message += "\n" + notInRuleList[i];
            }
            EditorUtility.ClearProgressBar();
            //报错
            throw new Exception($"资源不在打包规则，或者后缀不匹配！！！{message}");
            
        }
        // 把每个 Bundle 内部的资源路径按字母顺序排列
        foreach (List<string> list in bundleDic.Values)
        {
            list.Sort();
        }
        
        return bundleDic;
    }

    
    /// <summary>
    /// 生成资源描述文件
    /// </summary>
    /// <param name="assetDic"></param>
    /// <param name="bundleDic"></param>
    /// <param name="dependencyDic记录一个资源引用哪些资源"></param>
    private static void GenerateManifest(Dictionary<string, EResourceType> assetDic,
        Dictionary<string,List<string>> bundleDic,Dictionary<string,List<string>> dependencyDic)
    {
        float min = ms_GenerateManifestProgress.x;
        float max = ms_GenerateManifestProgress.y;
        EditorUtility.DisplayProgressBar($"{nameof(GenerateManifest)}","生成打包信息",min);
        
        
        //生成临时存放文件的目录
        if(!Directory.Exists(TempPath))
            Directory.CreateDirectory(TempPath);
        
        //assetIdDic,资源映射ID
        //k资源路径 → v资源 ID
        Dictionary<string,ushort> assetIdDic = new Dictionary<string, ushort>();

        #region 生成资源描述信息
        {
            //删除旧资源描述文本文件
            if (File.Exists(ResourcePath_Text))
                File.Delete(ResourcePath_Text);
            
            //删除资源描述二进制文件
            if (File.Exists(ResourcePath_Binary))
                File.Delete(ResourcePath_Binary);
            
            //写入资源列表
            StringBuilder resourceSb = new StringBuilder();
            MemoryStream resourceMs = new MemoryStream();
            BinaryWriter resourceBw = new BinaryWriter(resourceMs);
            
            if (assetDic.Count > ushort.MaxValue)
            {
                EditorUtility.ClearProgressBar();
                throw new Exception($"资源个数超出{ushort.MaxValue}");
            }
            
            //写入个数
            resourceBw.Write((ushort)assetDic.Count);
            //取出所有的资源路径并排序
            List<string> keys = new List<string>(assetDic.Keys);
            keys.Sort();

            for (ushort i = 0; i < keys.Count; i++)
            {
                string assetUrl = keys[i];
                //建立路径->ID的映射
                assetIdDic.Add(assetUrl, i);
                //文本记录ID和路径
                resourceSb.AppendLine($"{i}\t{assetUrl}");
                //二进制中按顺序记录路径
                resourceBw.Write(assetUrl);
            }
            
            //Flush=刷新缓存区,resourceMs是MemoryStream
            resourceMs.Flush();
            //获得二进制数据的底层数组
            byte[] buffer = resourceMs.GetBuffer();
            //关闭二进制写入器
            resourceBw.Close();
            
            //写入资源描述文本文件
            File.WriteAllText(ResourcePath_Text, resourceSb.ToString(), Encoding.UTF8);
            File.WriteAllBytes(ResourcePath_Binary, buffer);
            
        }
        #endregion
        
        EditorUtility.DisplayProgressBar($"{nameof(GenerateManifest)}","生成打包信息",min+(max-min)*0.3f);

        #region 生成bundle描述信息
        {
            //删除bundle描述文本文件
            if (File.Exists(BundlePath_Text))
                File.Delete(BundlePath_Text);
            
            //删除资源描述二进制文件
            if (File.Exists(BundlePath_Binary))
                File.Delete(BundlePath_Binary);
            
            //写入bundle信息
            StringBuilder bundleSb = new StringBuilder();
            MemoryStream bundleMs = new MemoryStream();
            BinaryWriter bundleBw = new BinaryWriter(bundleMs);

            
            //写入bundle个数
            bundleBw.Write((ushort)bundleDic.Count);
            List<string> keys = new List<string>(assetDic.Keys);
            keys.Sort();


            foreach (var kv in bundleDic)
            {
                string bundleName = kv.Key;//包名
                List<string> assets = kv.Value;//包内资源
                
                //写入bundle名称
                bundleSb.AppendLine(bundleName);
                bundleBw.Write(bundleName);
                
                //写入这个包中资源的个数
                bundleBw.Write((ushort)assets.Count);

                for (int i = 0; i < assets.Count; i++)
                {
                    string assetUrl = assets[i];
                    ushort assetId = assetIdDic[assetUrl];
                    
                    //文本保留路径，便于查看
                    bundleSb.AppendLine($"\t{assetUrl}");
                    //二进制保存资源ID
                    bundleBw.Write(assetId);
                }
               
            }
            bundleBw.Flush();
            byte[] buffer =bundleMs.GetBuffer();
            bundleBw.Close();
            //写入bundle文本文件
            File.WriteAllText(BundlePath_Text, bundleSb.ToString(), Encoding.UTF8);
            File.WriteAllBytes(BundlePath_Binary, buffer);
        }
                

        #endregion
        
        EditorUtility.DisplayProgressBar($"{nameof(GenerateManifest)}","生成打包信息",min+(max-min)*0.8f);

        #region 生成资源依赖描述信息
        {
            
            //删除旧资源依赖文本文件
            if (File.Exists(DependencyPath_Text))
                File.Delete(DependencyPath_Text);
            
            //删除资源依赖二进制文件
            if (File.Exists(DependencyPath_Binary))
                File.Delete(DependencyPath_Binary);
            
            //写入资源列表
            StringBuilder dependencySb = new StringBuilder();
            MemoryStream dependencyMs = new MemoryStream();
            BinaryWriter dependencyBw = new BinaryWriter(dependencyMs);
            
            
            //用于保存资源依赖链
            List<List<ushort>> dependencyList =new List<List<ushort>>();
            
            foreach (var kv in dependencyDic)
            {
                List<string> dependencyAssets = kv.Value;//依赖资源
                
                //没有依赖的资源，跳过这一项
                if (dependencyAssets.Count == 0)
                    continue;

                string assetUrl = kv.Key;//资源路径
                List<ushort> ids = new List<ushort>();
                //第一个ID保存当前资源
                ids.Add(assetIdDic[assetUrl]);

                string content = assetUrl;//资源路径
                for (int i = 0; i < dependencyAssets.Count; i++)
                {
                    string dependencyAssetUrl = dependencyAssets[i];//依赖资源
                    content += $"\t{dependencyAssetUrl}";
                    
                    //后面的ID保存当前资源的直接依赖
                    ids.Add(assetIdDic[dependencyAssetUrl]);
                }
                
                dependencySb.AppendLine(content);

                if (ids.Count > byte.MaxValue)
                {
                    EditorUtility.ClearProgressBar();
                    throw new Exception($"资源{assetUrl}的依赖超出一个字节的{byte.MaxValue}");
                }
                
                dependencyList.Add(ids);
            }
            
            //写入依赖链个数
            dependencyBw.Write((ushort)dependencyList.Count);
            for (int i = 0; i < dependencyList.Count; i++)
            {
                //写入资源数
                List<ushort> ids = dependencyList[i];
                dependencyBw.Write((ushort)ids.Count);
                
                for(int ii=0;ii<ids.Count;ii++)
                    dependencyBw.Write(ids[ii]);
            }
            
            dependencyMs.Flush();
            byte[] buffer = dependencyMs.GetBuffer();
            dependencyBw.Close();
            
            //写入资源依赖描述文件
            File.WriteAllText(DependencyPath_Text, dependencySb.ToString(), Encoding.UTF8);
            File.WriteAllBytes(DependencyPath_Binary, buffer);
        }
        #endregion
        
        AssetDatabase.Refresh();
        EditorUtility.DisplayProgressBar($"{nameof(GenerateManifest)}","生成打包信息",max);
        EditorUtility.ClearProgressBar();
    }
    
    /// <summary>
    /// 打包AssetBundle
    /// </summary>
    /// <param name="bundleDic"></param>
    /// <returns></returns>

    public static AssetBundleManifest BuildBundle(Dictionary<string,List<string>> bundleDic)
    {
        float min = ms_BuildBundleProgress.x;
        float max = ms_BuildBundleProgress.y;
        EditorUtility.DisplayProgressBar($"{nameof(BuildBundle)}","打包AssetBundle",min);
         
        //生成临时存放文件的目录
        if(!Directory.Exists(buildPath))
            Directory.CreateDirectory(buildPath);
        
        //启动构建
        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles
            (buildPath, GetBuilds(bundleDic), BuildAssetBundleOptions, EditorUserBuildSettings.activeBuildTarget);
        
        
        EditorUtility.DisplayProgressBar($"{nameof(BuildBundle)}", "打包AssetBundle", max);
        return manifest;
    }
    
    /// <summary>
    /// 获取所有需要打包的AssetBundleBuild,返回一个unity的AssetBundleBuild[]数组
    /// </summary>
    /// <param name="bundleTable">bunlde信息</param>
    /// <returns></returns>
    private static AssetBundleBuild[] GetBuilds(Dictionary<string, List<string>> bundleTable)
    {
        int index = 0;
        AssetBundleBuild[] assetBundleBuilds = new AssetBundleBuild[bundleTable.Count];
        foreach (KeyValuePair<string, List<string>> pair in bundleTable)
        {
            assetBundleBuilds[index++] = new AssetBundleBuild()
            {
                // 将项目字典的键和值映射到 Unity 的字段
                assetBundleName = pair.Key,
                assetNames = pair.Value.ToArray(),
            };
        }

        return assetBundleBuilds;
    }
    
    /// <summary>
    /// 清空多余的assetbundle
    /// </summary>
    /// <param name="path">打包路径</param>
    /// <param name="bundleDic"></param>
    private static void ClearAssetBundle(string path, Dictionary<string, List<string>> bundleDic)
    {
        float min = ms_ClearBundleProgress.x;
        float max = ms_ClearBundleProgress.y;
        // 显示清理阶段开始
        EditorUtility.DisplayProgressBar($"{nameof(ClearAssetBundle)}", "清除多余的AssetBundle文件", min);
        
        // 递归取得目录下的文件，再转换成便于移除保留项的集合
        List<string> fileList = GetFiles(path, null, null);
        HashSet<string> fileSet = new HashSet<string>(fileList);

        foreach (string bundle in bundleDic.Keys)
        {
            fileSet.Remove($"{path}{bundle}");
            fileSet.Remove($"{path}{bundle}{BUNDLE_MANIFEST_SUFFIX}");
        }
        // 保留当前平台的总 Manifest 及其说明文件
        fileSet.Remove($"{path}{PLATFORM}");
        fileSet.Remove($"{path}{PLATFORM}{BUNDLE_MANIFEST_SUFFIX}");
        
        // 集合中剩下的文件会被并行删除
        Parallel.ForEach(fileSet, ParallelOptions, File.Delete);

        EditorUtility.DisplayProgressBar($"{nameof(ClearAssetBundle)}", "清除多余的AssetBundle文件", max);
    }
    
    /// <summary>
    /// 把Resource.bytes、bundle.bytes、Dependency.bytes 打包assetbundle
    /// </summary>
    private static void BuildManifest()
    {
        float min = ms_BuildManifestProgress.x;
        float max = ms_BuildManifestProgress.y;
        EditorUtility.DisplayProgressBar($"{nameof(BuildManifest)}", "将Manifest打包成AssetBundle", min);

        if (!Directory.Exists(TempBuildPath))
            Directory.CreateDirectory(TempBuildPath);
        
        // 获得前缀，后面通过去掉这个前缀，把绝对路径变成工程相对路径
        string prefix = Application.dataPath.Replace("/Assets", "/").Replace("\\", "/");

        AssetBundleBuild manifest = new AssetBundleBuild();
        manifest.assetBundleName = $"{MANIFEST}{BUNDLE_SUFFIX}";
        
        manifest.assetNames = new string[3]
        {
            ResourcePath_Binary.Replace(prefix,""),
            BundlePath_Binary.Replace(prefix,""),
            DependencyPath_Binary.Replace(prefix,""),
        };

        EditorUtility.DisplayProgressBar($"{nameof(BuildManifest)}", "将Manifest打包成AssetBundle", min + (max - min) * 0.5f);

        // 按指定任务，把描述文件包构建到临时输出目录
        AssetBundleManifest assetBundleManifest = BuildPipeline.BuildAssetBundles
                (TempBuildPath, //将构建产物输出到临时目录
                new AssetBundleBuild[] { manifest }, //创建一个只有一条任务的数组，要求构建刚才配置的包
                BuildAssetBundleOptions, //沿用项目之前设置的构建选项
                EditorUserBuildSettings.activeBuildTarget);//使用编辑器当前的目标平台

        //把文件copy到build目录
        if (assetBundleManifest)
        {
            string manifestFile = $"{TempBuildPath}/{MANIFEST}{BUNDLE_SUFFIX}";//例子C:/Game/AB/TempBuild/manifest.ab
            string target = $"{buildPath}/{MANIFEST}{BUNDLE_SUFFIX}";//例子C:/Game/AB/Build/WINDOWS//manifest.ab
            
            if (File.Exists(manifestFile))
            {
                File.Copy(manifestFile, target);
            }
        }

        //删除临时目录
        if (Directory.Exists(TempBuildPath))
            Directory.Delete(TempBuildPath, true);

        EditorUtility.DisplayProgressBar($"{nameof(BuildManifest)}", "将Manifest打包成AssetBundle", max);
    }
 
    /// <summary>
    /// 获取指定路径的文件，
    /// 递归扫描 buildItem.assetPath 指定的目录及其子目录，把符合后缀规则的文件路径存到 tempFiles
    /// </summary>
    /// <param name="path">从哪个路径开始寻找</param>
    /// <param name="prefix">排除路径以这个字符串开头的文件</param>
    /// <param name="xuffixes">只保留路径以这些后缀结尾的文件</param>
    /// <returns></returns>
    public static List<string> GetFiles(string path, string prefix,params string[] suffixes)
    {
        //扫描子目录
        string[] files = Directory.GetFiles(path, $"*.*", SearchOption.AllDirectories);
        List<string> result =new List<string>(files.Length);
        
        for (int i=0;i<files.Length;i++)
        {
            string file = files[i].Replace('\\', '/');
            //排除prefix开头的路径
            if (prefix != null && file.StartsWith(prefix,StringComparison.InvariantCulture))
            {
                continue;
            }
            //如果传了后缀，只保留后缀的路径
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
