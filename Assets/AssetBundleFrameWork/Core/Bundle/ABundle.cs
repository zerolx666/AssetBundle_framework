using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AssetBundleFramework
{
    internal abstract class ABundle
    {
        
        /// <summary>
        /// 保存unity实际加载出来的AB包
        /// </summary>
        internal AssetBundle assetBundle { get; set; }
        
        /// <summary>
        /// 保存AB包名称
        /// </summary>
        internal string url { get; set; }

        /// <summary>
        /// 引用计数器,当前 Bundle 的引用计数
        /// </summary>
        internal int reference { get; set; }

        //bundle是否加载完成
        internal bool done { get; set; }
        
        /// <summary>
        /// 当前 Bundle 直接依赖的其他 Bundle
        /// </summary>
        internal ABundle[] dependencies { get; set; }
        /// <summary>
        /// 当前 AB 包是否为场景包
        /// </summary>
        internal bool isStreamedSceneAssetBundle { get; set; }
        
        
        /// <summary>
        /// 卸载bundle
        /// </summary>
        internal abstract void UnLoad();
        
        /// <summary>
        /// 异步加载资源
        /// </summary>
        /// <param name="name">资源名称</param>
        /// <param name="type">资源Type</param>
        /// <returns>AssetBundleRequest</returns>
        internal abstract AssetBundleRequest LoadAssetAsync(string name, Type type);
        
        /// <summary>
        /// 增加引用
        /// </summary>
        internal void AddReference()
        {
            //自己引用+1
            ++reference;
        }
        
        /// <summary>
        /// 减少引用
        /// </summary>
        internal void ReduceReference()
        {
            //自己引用-1
            --reference;

            if (reference < 0)
            {
                throw new Exception($"{GetType()}.{nameof(ReduceReference)}() less than 0,{nameof(url)}:{url}.");
            }
        }
        
        /// <summary>
        /// 加载bundle
        /// </summary>
        internal abstract void Load();
        
        /// <summary>
        /// 加载资源
        /// </summary>
        /// <param name="name">资源名称</param>
        /// <param name="type">资源Type</param>
        /// <returns>指定名字的资源</returns>
        internal abstract Object LoadAsset(string name, Type type);
    }
}