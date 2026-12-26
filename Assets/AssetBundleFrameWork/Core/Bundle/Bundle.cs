using System;
using System.IO;
using AssetBundleFramework;
using UnityEngine; 
using Object= UnityEngine.Object;


namespace AssetBundleFrameWork.Core.Bundle
{
    internal class Bundle : ABundle
    {
        
        /// <summary>
        /// 加载AssetBundle
        /// </summary>
        internal override void Load()
        {
            //防止被重复加载
            if (assetBundle)
            {
                throw new Exception($"{nameof(Bundle)}.{nameof(Load)}() {nameof(assetBundle)} not null , Url:{url}.");
            }

            string file = BundleManager.instance.GetFileUrl(url);
        #if UNITY_EDITOR || UNITY_STANDALONE
            if (!File.Exists(file))
            {
                throw new FileNotFoundException($"{nameof(Bundle)}.{nameof(Load)}() {nameof(file)} not exist, file:{file}.");
            }
        #endif

            assetBundle = AssetBundle.LoadFromFile(file, 0, BundleManager.instance.offset);
            //加载成功后，首先记录当前包是否为场景包
            isStreamedSceneAssetBundle = assetBundle.isStreamedSceneAssetBundle;
            
            done = true;
        }
        
        
        /// <summary>
        /// 加载资源
        /// </summary>
        /// <param name="name">资源名称</param>
        /// <param name="type">资源Type</param>
        /// <returns>指定名字的资源</returns>
        internal override Object LoadAsset(string name, Type type)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException($"{nameof(Bundle)}.{nameof(LoadAsset)}() name is null.");

            if (assetBundle == null)
                throw new NullReferenceException($"{nameof(Bundle)}.{nameof(LoadAsset)}() Bundle is null.");

            return assetBundle.LoadAsset(name, type);
        }
        
        /// <summary>
        /// 异步加载资源
        /// </summary>
        /// <param name="name">资源名称</param>
        /// <param name="type">资源Type</param>
        /// <returns>AssetBundleRequest</returns>
        internal override AssetBundleRequest LoadAssetAsync(string name, Type type)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException($"{nameof(Bundle)}.{nameof(LoadAssetAsync)}() name is null.");

            if (assetBundle == null)
                throw new NullReferenceException($"{nameof(Bundle)}.{nameof(LoadAssetAsync)}() Bundle is null.");
            // 使用Unity提供的异步API读取包内资源
            return assetBundle.LoadAssetAsync(name, type);
        }
        
        /// <summary>
        /// 卸载bundle
        /// </summary>
        internal override void UnLoad()
        {
            if (assetBundle)
                assetBundle.Unload(true);

            assetBundle = null;
            done = false;
            reference = 0;
            isStreamedSceneAssetBundle = false;
        }

    }
}