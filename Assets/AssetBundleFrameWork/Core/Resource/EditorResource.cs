using System;

namespace AssetBundleFrameWork.Core.Resource
{
    internal class EditorResource : AResource
    {
        public override bool keepWaiting => !done;
        
        /// <summary>
        /// 加载资源
        /// </summary>
        internal override void Load()
        {
            if (string.IsNullOrEmpty(url))
                throw new ArgumentException($"{nameof(EditorResource)}.{nameof(Load)}() {nameof(url)} is null.");

            LoadAsset();
        }
    }
}