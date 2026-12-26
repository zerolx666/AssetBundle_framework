using System;
using AssetBundleFrameWork.Core.Bundle;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AssetBundleFrameWork.Core.Resource
{
    internal class Resource : AResource
    {
        public override bool keepWaiting => !done;
        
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
            
            //通过 ResourceBunldeDic 找到对应 Bundle 路径、同步加载 Bundle
            if (!ResourceManager.instance.ResourceBunldeDic.TryGetValue(url, out bundleUrl))
                throw new Exception($"{nameof(Resource)}.{nameof(Load)}() {nameof(bundleUrl)} is null.");
            //同步资源加载入口
            bundle = BundleManager.instance.Load(bundleUrl);
            LoadAsset();
        }
        
        /// <summary>
        /// 卸载资源
        /// </summary>
        internal override void UnLoad()
        {
            if (bundle == null)
                throw new Exception($"{ nameof(Resource)}.{nameof(UnLoad)}() {nameof(bundle)} is null.");

            if (asset != null && !(asset is GameObject))
            {
                Resources.UnloadAsset(asset);
                asset = null;
            }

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
                throw new Exception($"{nameof(Resource)}.{nameof(LoadAsset)}() {nameof(bundle)} is null.");
            
            //正在异步加载的资源要变成同步
            FreshAsyncAsset();
            
            if (!bundle.isStreamedSceneAssetBundle)
                asset = bundle.LoadAsset(url, typeof(Object));
            //重复？    
            asset = bundle.LoadAsset(url, typeof(Object));
            
            //这里设置的是AResource.done
            done = true;
            
            //执行资源加载完成回调
            if (finishedCallback != null)
            {
                //临时保存
                Action<AResource> tempCallback = finishedCallback;
                //清空
                finishedCallback = null;
                //为什么不直接Invoke后清空？
                //假设执行回调期间，外部又为当前对象注册一个新回调，最后的清空会把刚注册的新回调清除
                tempCallback.Invoke(this);
            }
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
    }
    
    

}