using AssetBundleFramework;

namespace AssetBundleFrameWork.Core.Bundle
{
    internal abstract class ABundleAsync : ABundle
    {
        //供后续检查异步请求状态,框架自己定义的抽象方法，
        //不是继承 MonoBehaviour 后由 Unity 自动调用的update方法。
        internal abstract bool Update();
    }
}