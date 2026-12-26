using System;
using AssetBundleFrameWork.Core.Bundle;
using UnityEngine;
using Object = UnityEngine.Object;


namespace AssetBundleFrameWork.Core.Resource
{
    internal class ResourceAsync : AResourceAsync
    {
        public override bool keepWaiting => !done;
        
        /// <summary>
        /// 异步加载资源的AssetBundleRequest
        /// </summary>
        private AssetBundleRequest m_AssetBundleRequest;
        
        /// <summary>
        /// 加载资源
        /// </summary>
        internal override void Load()
        {
            if (string.IsNullOrEmpty(url))
                throw new ArgumentException($"{nameof(Resource)}.{nameof(Load)}() {nameof(url)} is null.");

            if (bundle != null)
                throw new Exception($"{nameof(Resource)}.{nameof(Load)}() {nameof(bundle)} not null.");

            string bundleUrl = null;
            //它前半段与同步版本相同：验证 URL 并查找 Bundle 路径；区别是最后调用 LoadAsync()
            if (!ResourceManager.instance.ResourceBunldeDic.TryGetValue(url, out bundleUrl))
                throw new Exception($"{nameof(ResourceAsync)}.{nameof(Load)}() {nameof(bundleUrl)} is null.");

            bundle = BundleManager.instance.LoadAsync(bundleUrl);
        }
        
        
        /// <summary>
        /// 卸载资源
        /// </summary>
        internal override void UnLoad()
        {
            if (bundle == null)
                throw new Exception($"{ nameof(Resource)}.{nameof(UnLoad)}() {nameof(bundle)} is null.");

            if (base.asset != null && !(base.asset is GameObject))
            {
                Resources.UnloadAsset(base.asset);
                asset = null;
            }

            m_AssetBundleRequest = null;
            BundleManager.instance.UnLoad(bundle);
            bundle = null;
            awaiter = null;
            finishedCallback = null;
        }
        
        /// <summary>
        /// 加载资源
        /// </summary>
        internal override void LoadAsset()
        {
            if (bundle == null)
                throw new Exception($"{nameof(ResourceAsync)}.{nameof(LoadAsset)}() {nameof(bundle)} is null.");

            if (!bundle.isStreamedSceneAssetBundle)
            {
                //情况一：已经存在异步资源加载请求
                if (m_AssetBundleRequest != null)
                {
                    asset = m_AssetBundleRequest.asset;
                }
                else
                {
                    //没有异步资源加载请求直接调用 Bundle 的同步资源加载方法
                    asset = bundle.LoadAsset(url, typeof(Object));
                }
            }
            
            done = true;
            
            //执行资源加载完成回调
            if (finishedCallback != null)
            {
                //先清空回调，再执行，避免重复调用
                Action<AResource> tempCallback = finishedCallback;
                finishedCallback = null;
                tempCallback.Invoke(this);
            }
        }
        
        
        /// <summary>
        /// 异步加载资源
        /// </summary>
        internal override void LoadAssetAsync()
        {
            if (bundle == null)
                throw new Exception($"{nameof(ResourceAsync)}.{nameof(LoadAssetAsync)}() {nameof(bundle)} is null.");
            // 从AB包中异步读取指定路径的资源
            m_AssetBundleRequest = bundle.LoadAssetAsync(url, typeof(Object));
        }
        
        public override T GetAsset<T>()
        {
            Object tempAsset = asset;
            Type type = typeof(T);
            if (type == typeof(Sprite))
            {
                if (asset is Sprite)
                {
                    return tempAsset as T;
                }
                else
                {
                    if (tempAsset && !(tempAsset is GameObject))
                    {
                        Resources.UnloadAsset(tempAsset);
                    }

                    asset = bundle.LoadAsset(url, type);
                    return asset as T;
                }
            }
            else
            {
                return tempAsset as T;
            }
        }
        
        
        public override bool Update()
        {
            if (done)
                return true;
            //完成所有的依赖加载
            if (dependencies != null)
            {
                for (int i = 0; i < dependencies.Length; i++)
                {
                    if (!dependencies[i].done)
                        return false;
                }
            }
            // AB包没有加载完成，暂时不能读取包内资源
            if (!bundle.done)
                return false;
            // 没有发起过请求，才创建异步加载请求
            if (m_AssetBundleRequest == null)
            {
                LoadAssetAsync();
            }
            // Unity仍在读取资源，下一帧继续检查
            if (m_AssetBundleRequest != null && !m_AssetBundleRequest.isDone)
                return false;

            LoadAsset();

            return true;
        }

    }
}