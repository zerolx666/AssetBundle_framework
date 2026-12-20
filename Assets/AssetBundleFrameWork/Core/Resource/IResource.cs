using UnityEngine;

namespace AssetBundleFrameWork.Core.Resource
{
    public interface IResource
    {
        string url { get; }
        Object GetAsset();
        T GetAsset<T>() where T : Object;

        GameObject Instantiate();
        
        GameObject Instantiate(Transform parent, bool instantiateInWorldSpace);
       
    }
}