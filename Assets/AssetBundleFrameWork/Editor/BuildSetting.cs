using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Xml.Serialization;
using AssetBundleFrameWork.Editor;


public class BuildSetting :ISupportInitialize
{
    [DisplayName("打包文件的目录文件夹")]
    [XmlAttribute("BuildRoot")]
    public string buildRoot { get; set; }
    
    [DisplayName("打包选项")]
    [XmlAttribute("BuildItem")]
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
        }
    }
    
}
