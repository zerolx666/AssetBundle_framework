using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Xml.Serialization;
using AssetBundleFrameWork.Editor;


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
    
}
