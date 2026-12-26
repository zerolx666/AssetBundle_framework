using System;
using AssetBundleFramework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AssetBundleFrameWork.Core.Resource
{
    internal abstract class AResource : CustomYieldInstruction, IResource
    {
        /// <summary>
        /// 加载完成的资源 
        /// </summary>
        public virtual Object asset { get; protected set; }
        /// <summary>
        /// awaiter
        /// </summary>
        internal ResourceAwaiter awaiter { get; set; }
        /// <summary>
        /// 依赖资源
        /// </summary>
        internal AResource[] dependencies { get; set; }
        
        /// <summary>
        /// Asset对应的Url
        /// </summary>
        public string url { get; set; }
            
        /// <summary>
        /// 引用的Bundle
        /// </summary>
        internal ABundle bundle { get; set; }
        
        /// <summary>
        /// 从已经获得的Bundle加载资源
        /// </summary>
        internal abstract void LoadAsset();
        
        /// <summary>
        /// 加载完成回调
        /// </summary>
        internal Action<AResource> finishedCallback { get; set; }
          
        //是否加载完成
        internal bool done { get; set; }

        
        /// <summary>
        /// 引用计数器
        /// </summary>
        internal int reference { get; set; }
        
        public Object GetAsset()
        {
            return asset;
        }
        
        public abstract T GetAsset<T>() where T : Object;

      
        /// <summary>
        /// 增加引用
        /// </summary>
        internal void AddReference()
        {
            ++reference;
        }
        
        /// <summary>
        ///启动整个资源加载流程，例如查找所属 Bundle
        /// </summary>
        internal abstract void Load();
        
        /// <summary>
        /// 卸载资源
        /// </summary>
        internal abstract void UnLoad();
 
        /// <summary>
        /// 减少引用
        /// </summary>
        internal void ReduceReference()
        {
            --reference;

            if (reference < 0)
            {
                throw new Exception($"{GetType()}.{nameof(ReduceReference)}() less than 0,{nameof(url)}:{url}.");
            }
        }
        
        //安全实例化
        public GameObject Instantiate()
        {
            Object obj = asset;

            if (!obj)
                return null;

            if (!(obj is GameObject))
                return null;

            return Object.Instantiate(obj) as GameObject;
        }
        
        /// <summary>
        /// 刷新异步资源（当同步资源的依赖包含异步时，需要立即刷新返回）
        /// </summary>
        internal void FreshAsyncAsset()
        {
            if (done)
                return;

            if (dependencies != null)
            {
                for (int i = 0; i < dependencies.Length; i++)
                {
                    AResource resource = dependencies[i];
                    //递归遍历依赖，先处理最底层，下面的this就是resource
                    resource.FreshAsyncAsset();
                }
            }
            //如果依赖是异步处理的，立刻进行加载
            if (this is AResourceAsync)
            {
                //调用的是Resource下的LoadAsset
                LoadAsset();
            }
        }
        
        
        
        public GameObject Instantiate(Transform parent, bool instantiateInWorldSpace)
        {
            Object obj = asset;

            if (!obj)
                return null;

            if (!(obj is GameObject))
                return null;

            return Object.Instantiate(obj, parent, instantiateInWorldSpace) as GameObject;
        }
    }
}