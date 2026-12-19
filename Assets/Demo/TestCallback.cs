using System.Collections;
using System.Collections.Generic;
using System.IO;
using AssetBundleFrameWork.Core.Resource;
using UnityEngine;

public class NewBehaviourScript : MonoBehaviour
{
    
    private string PrefixPath { get; set; }
    private string Platform { get; set; }
    
    
    // Start is called before the first frame update
    void Start()
    {
        //获取当前运行的平台
        Platform = GetPlatform();
        //Application.dataPath=UNITY封装好的路径
        //获取AB包所在的目录
        PrefixPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../AssetBundle")).Replace("\\", "/");
        PrefixPath += $"/{Platform}";
        ResourceManager.instance.Initialize(GetPlatform(), GetFileUrl, false, 0);

        Initialize();
    }
    
    private void Initialize()
    {
        ResourceManager.instance.LoadWithCallback("Assets/AssetBundle/UI/UIRoot.prefab", true, uiRootResource =>
        {
            uiRootResource.Instantiate();

            Transform uiParent = GameObject.Find("Canvas").transform;

            ResourceManager.instance.LoadWithCallback("Assets/AssetBundle/UI/TestUI.prefab", true, testUIResource =>
            {
                testUIResource.Instantiate(uiParent, false);
            });
        });
    }
    
    
    private string GetFileUrl(string assetUrl)
    {
        return $"{PrefixPath}/{assetUrl}";
    }

    // Update is called once per frame
    void Update()
    {
        ResourceManager.instance.Update();
    }
    
    private string GetPlatform()
    {
        switch (Application.platform)
        {
            case RuntimePlatform.WindowsEditor:
            case RuntimePlatform.WindowsPlayer:
                return "Windows";
            case RuntimePlatform.Android:
                return "Android";
            case RuntimePlatform.IPhonePlayer:
                return "iOS";
            default:
                throw new System.Exception($"未支持的平台:{Application.platform}");
        }
    }
    


}
