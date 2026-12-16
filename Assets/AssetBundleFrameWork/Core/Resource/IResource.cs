using UnityEngine;

namespace AssetBundleFrameWork.Core.Resource
{
    public interface IResource
    {
        string url { get; }

        GameObject Instantiate();
        
        GameObject Instantiate(Transform parent, bool instantiateInWorldSpace);
       
    }
}