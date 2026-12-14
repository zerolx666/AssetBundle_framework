using System;
using UnityEngine;
using Object = UnityEngine.Object;


namespace AssetBundleFrameWork.Core.Bundle
{
    //internal的访问级别
    internal  class BundleManager
    {
        /// <summary>
        /// 单例
        /// </summary>
        public readonly static BundleManager instance = new BundleManager();
        /// <summary>
        /// 加载bundle开始的偏移
        /// </summary>
        internal ulong offset { get; private set; }
        
        /// <summary>
        /// 获取资源真实路径回调
        /// </summary>
        private Func<string, string> m_GetFileCallback;
        /// <summary>
        /// bundle依赖管理信息
        /// </summary>
        private AssetBundleManifest m_AssetBundleManifest;
        
        /// <summary>
        /// 初始化
        /// </summary>
        /// <param name="platform">平台</param>
        /// <param name="getFileCallback">获取资源真实路径回调</param>
        /// <param name="offset">加载bundle偏移</param>
        internal void Initialize(string platform, Func<string, string> getFileCallback, ulong offset)
        {
            m_GetFileCallback = getFileCallback;
            this.offset = offset;
            
            //通过回调获取完整路径
            string assetBundleManifestFile = getFileCallback.Invoke(platform);
            //加载平台对应的AB包
            AssetBundle manifestAssetBundle = AssetBundle.LoadFromFile(assetBundleManifestFile);
             
            // 读取包内所有资源
            Object[] objs = manifestAssetBundle.LoadAllAssets();

            if (objs.Length == 0)
            {
                throw new Exception($"{nameof(BundleManager)}.{nameof(Initialize)}() AssetBundleManifest load fail.");
            }
            //保存AB包的依赖信息 
            m_AssetBundleManifest = objs[0] as AssetBundleManifest;
            

        }
    }
}