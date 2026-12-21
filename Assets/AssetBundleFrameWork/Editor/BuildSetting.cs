using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Xml.Serialization;
using AssetBundleFrameWork.Editor;
using UnityEditor;


public class BuildSetting :ISupportInitialize
{
    [DisplayName("项目名称")]
    [XmlAttribute("ProjectName")]
    public string projectName { get; set; }

    [DisplayName("后缀列表")]
    [XmlAttribute("SuffixList")]
    public List<string> suffixList { get; set; } = new List<string>();
    
    [DisplayName("打包文件的目录文件夹")]
    [XmlAttribute("BuildRoot")]
    public string buildRoot { get; set; }
    
    [DisplayName("打包选项")]
    [XmlElement("BuildItem")]
    public List<BuildItem> items { get; set; } =new List<BuildItem>();
    
    [XmlIgnore] 
    public Dictionary<string, BuildItem> itemDic = new Dictionary<string, BuildItem>();
    
    public void BeginInit()
    {
        
    }

    public void EndInit()
    {
        buildRoot = Path.GetFullPath(buildRoot).Replace("\\", "/");
        itemDic.Clear();

        for (int i = 0; i < items.Count; i++)
        {
            BuildItem builditem = items[i];

            if (builditem.bundleType == EBundleType.All || builditem.bundleType == EBundleType.Directory)
            {
                if (!Directory.Exists(builditem.assetPath))
                {
                    throw new Exception($"不存在资源路径：{builditem.assetPath}");
                }
            }
            //处理后缀
            string[] prefixes = builditem.suffix.Split('|');

            for (int ii = 0; ii < prefixes.Length; ii++)
            {
                string prefix = prefixes[ii].Trim();
                if(!string.IsNullOrEmpty(prefix))
                    builditem.suffixes.Add(prefix);
            }

            if (itemDic.ContainsKey(builditem.assetPath))
            {
                throw new Exception($"重复的资源路径:{builditem.assetPath}");
            }
            itemDic.Add(builditem.assetPath,builditem);


        }
    }

    /// <summary>
    /// 获取所有在打包位置的文件列表
    /// </summary>
    /// <returns></returns>
    public HashSet<string> Collect()
    {
        float min = Builder.collectRuleFileProgress.x;
        float max = Builder.collectRuleFileProgress.y;
        EditorUtility.DisplayProgressBar($"{nameof(Collect)}","搜集打包规则资源",min);
        
        //处理每个规则忽略的目录，如路径A/B/C,需要忽略A/B
        for (int i = 0; i < items.Count; i++)
        {
            BuildItem buildItem_i =items[i];
            
            //只处理此路径读到的文件
            if (buildItem_i.resourceType != EResourceType.Direct)
                continue;
            
            //如果是direct,清除旧的忽略列表
            buildItem_i.ignorePaths.Clear();
            
            //添加忽略列表
            for (int j = 0; j< items.Count; j++)
            {
                BuildItem buildItem_j = items[j];
                //i！=j 是防止一条打包规则把自己的目录加入自己的忽略列表
                if (i != j && buildItem_j.resourceType == EResourceType.Direct)
                {
                    if (buildItem_j.assetPath.StartsWith(buildItem_i.assetPath, StringComparison.InvariantCulture))
                    {
                        buildItem_i.ignorePaths.Add(buildItem_j.assetPath);
                    }
                }
            }
        }
        //存储被规则分析到的所有文件
        HashSet<string> files = new HashSet<string>();

        for (int i=0; i<items.Count; i++)
        {
             BuildItem buildItem =items[i];
             
                EditorUtility.DisplayProgressBar($"{nameof(Collect)}", "搜集打包规则资源", min + (max - min) * ((float)i / (items.Count - 1)));

             if (buildItem.resourceType != EResourceType.Direct)
                 continue;
            
             List<string> tempFiles = Builder.GetFiles(buildItem.assetPath,null,buildItem.suffixes.ToArray());
             
             for (int j = 0; j < tempFiles.Count; j++)
             {
                 string file = tempFiles[j];
                 //过滤被忽略的，然后添加到files
                 if (IsIgnore(buildItem.ignorePaths, file))
                     continue;
                 files.Add(file);
             }
             EditorUtility.DisplayProgressBar($"{nameof(Collect)}","搜集打包设置资源",(float)(i+1)/items.Count);
        }

       return files;
    }
    /// <summary>
    /// 文件是否在忽略列表里面
    /// </summary>
    /// <param name="ignoreList"></param>
    /// <param name="file"></param>
    /// <returns></returns>
    public bool IsIgnore(List<string> ignoreList,string file)
    {
        for (int i = 0; i < ignoreList.Count; i++)
        {
            string ignorePath = ignoreList[i];
            if (string.IsNullOrEmpty(ignorePath)) 
                continue;

            if (file.StartsWith(ignorePath, StringComparison.InvariantCulture))
                return true;
        }
        return false;
    }
    
    /// <summary>
    /// 通过资源获取打包选项
    /// </summary>
    /// <param name="assetUrl">资源路径</param>
    /// <returns>打包选项</returns>
    public BuildItem GetBuildItem(string assetUrl)
    {
        BuildItem item = null;
        for (int i = 0; i < items.Count; ++i)
        {
            BuildItem tempItem = items[i];
            //前面是否匹配
            if (assetUrl.StartsWith(tempItem.assetPath, StringComparison.InvariantCulture))
            {
                //找到优先级最高的Rule,路径越长说明优先级越高
                if (item == null || item.assetPath.Length < tempItem.assetPath.Length)
                {
                    item = tempItem;
                }
            }
        }

        return item;
    }
    
    /// <summary>
    /// 获取bundleName
    /// </summary>
    /// <param name="assetUrl"></param>
    /// <param name="resourceType"></param>
    /// <returns></returns>
    public string GetBundleName(string assetUrl,EResourceType resourceType)
    {
        //获得资源的打包信息
        BuildItem buildItem =GetBuildItem(assetUrl);

        if (buildItem == null)
        {
            return null;
        }
        //如果这是依赖资源，就检查它的文件后缀是否允许打包
        if (buildItem.resourceType == EResourceType.Dependency)
        {
            string extension =Path.GetExtension(assetUrl).ToLower();
            bool exist = false;
            
            for (int i = 0; i < buildItem.suffixes.Count; i++)
            {
                if (buildItem.suffixes[i] == extension)
                {
                    exist = true;
                }
            }
                                                    
            if (!exist)
            {
                return null;
            }
            
        }
        
        string name;
            
        switch (buildItem.bundleType)
        {
            //整个规则目录使用一个 Bundle
            case EBundleType.All:
                name = buildItem.assetPath;
                if (buildItem.assetPath[buildItem.assetPath.Length - 1] == '/')
                    name = buildItem.assetPath.Substring(0, buildItem.assetPath.Length - 1);
                name = $"{name}{Builder.BUNDLE_SUFFIX}".ToLowerInvariant();
                break;
            
             //按目录打包，它会截取资源所在的目录。，也就是给每个子文件夹打包  
            case EBundleType.Directory:
                name = $"{assetUrl.Substring(0, assetUrl.LastIndexOf('/'))}{Builder.BUNDLE_SUFFIX}".ToLowerInvariant();
                break;
            
                //逐文件打包
            case EBundleType.File:
                name = $"{assetUrl}{Builder.BUNDLE_SUFFIX}".ToLowerInvariant();
                break;
                
            default:
                throw new Exception($"无法获取{assetUrl}的BundleName");
        }
        
        buildItem.Count += 1;

        return name;
    }
}
