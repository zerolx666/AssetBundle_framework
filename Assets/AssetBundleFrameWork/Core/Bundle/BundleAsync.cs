using System;
using System.IO;
using UnityEngine;
using Object= UnityEngine.Object;


namespace AssetBundleFrameWork.Core.Bundle
{
    /// <summary>
    /// 异步加载的bundle
    /// </summary>
    internal class BundleAsync : ABundleAsync
    {
        /// <summary>
        /// 异步bundle的AssetBundleCreateRequest
        /// </summary>
        private AssetBundleCreateRequest m_AssetBundleCreateRequest;
        
        
        /// <summary>
        /// 加载AssetBundle
        /// </summary>
        internal override void Load()
        {
            if (m_AssetBundleCreateRequest != null)
            {
                throw new Exception($"{nameof(BundleAsync)}.{nameof(Load)}() {nameof(m_AssetBundleCreateRequest)} not null, {this}.");
            }
        
            string file = BundleManager.instance.GetFileUrl(url);
        
        #if UNITY_EDITOR || UNITY_STANDALONE
            if (!File.Exists(file))
            {
                throw new FileNotFoundException($"{nameof(BundleAsync)}.{nameof(Load)}() {nameof(file)} not exist, file:{file}.");
            }
        #endif
            //发起异步加载请求，并保存返回的请求对象
            m_AssetBundleCreateRequest = AssetBundle.LoadFromFileAsync(file, 0, BundleManager.instance.offset);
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
                throw new ArgumentException($"{nameof(BundleAsync)}.{nameof(LoadAsset)}() name is null.");

            if (m_AssetBundleCreateRequest == null)
                throw new NullReferenceException($"{nameof(BundleAsync)}.{nameof(LoadAsset)}() m_AssetBundleCreateRequest is null.");
            
            //情况二：虽然发起了异步加载，但是尚未执行 Update() 的完成处理。
            //此时尝试直接从异步请求中获取 AssetBundle 对象。
            //为什么这里不需要判断isdone?
            if (assetBundle == null)
                assetBundle = m_AssetBundleCreateRequest.assetBundle;
            //情况一：已经执行过 Update() 的完成处理。此时直接使用已经保存的 assetBundle。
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
                throw new ArgumentException($"{nameof(BundleAsync)}.{nameof(LoadAssetAsync)}() name is null.");

            if (m_AssetBundleCreateRequest == null)
                throw new NullReferenceException($"{nameof(BundleAsync)}.{nameof(LoadAssetAsync)}() m_AssetBundleCreateRequest is null.");

            if (assetBundle == null)
                assetBundle = m_AssetBundleCreateRequest.assetBundle;
            
            //返回的是AssetBundleRequest，也就是异步加载包内具体资源
            //容易混淆的是AssetBundleCreateRequest，这是异步加载整个AB包
            return assetBundle.LoadAssetAsync(name, type);
        }

        /// <summary>
        /// 卸载bundle
        /// </summary>
        internal override void UnLoad()
        {
            if (assetBundle)
            {
                assetBundle.Unload(true);
            }
            else
            {
                //正在异步加载的资源也要切到主线程进行释放
                if (m_AssetBundleCreateRequest != null)
                {
                    assetBundle = m_AssetBundleCreateRequest.assetBundle;
                }

                if (assetBundle)
                {
                    assetBundle.Unload(true);
                }
            }
        }


        internal override bool Update()
        {
            if (done)
                return true;

            //检查所有依赖 Bundle 是否加载完成
            if (dependencies != null)
            {
                for (int i = 0; i < dependencies.Length; i++)
                {
                    if (!dependencies[i].done)
                        return false;
                }
            }
            //isDone=当前 AB 文件的异步加载请求是否已经结束
            if (!m_AssetBundleCreateRequest.isDone)
                return false;

            done = true;
            
            //保存加载结果及场景标识
            assetBundle = m_AssetBundleCreateRequest.assetBundle;
            isStreamedSceneAssetBundle = assetBundle.isStreamedSceneAssetBundle;
            
            //检查加载期间引用计数是否归零
            //如果没有这个判断，就可能出现资源已经不再需要，但是异步请求结束后仍然保留在内存中的情况
            if (reference == 0)
            {
                UnLoad();
            }

            return true;
        }
        
    }
}