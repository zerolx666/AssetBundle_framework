using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class Builder
{
    private static readonly Profiler ms_BuildProfiler = new Profiler(nameof(Builder));
    private static readonly Profiler ms_LoadBuildSettingProfiler = ms_BuildProfiler.CreateChild(nameof(LoadSetting));
    private static readonly Profiler ms_SwitchPlatformSettingProfiler = ms_BuildProfiler.CreateChild(nameof(SwitchPlatform));
    
    #if UNITY_IOS
        private const string PLATFORM ="IOS";
    #elif UNITY_ANDROID
        private const string PLATFORM ="ANDROID";
    #else
        private const string PLATFORM ="WINDOWS";
    #endif
    /// <summary>
    /// 打包设置
    /// </summary>
    public static BuildSetting buildSetting { get;private set; }

    #region Build MenuItem
    //在unity的编辑器上面产生了tools的选项
    [MenuItem("Tools/ResBuild/Windows")]
    public static void BuildWindows()
    { 
        
    }
    
    //选择打包的平台，win\ios\android
    public static void SwitchPlatform()
    {
        string platform = PLATFORM;
        switch (platform)
        {
            case "WINDOWS":
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone,
                    BuildTarget.StandaloneWindows64);
                break;
            case "ANDROID":
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,
                    BuildTarget.Android);
                break;
            case "IOS":
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS,
                    BuildTarget.iOS);
                break;
        }
    }

    public static BuildSetting LoadSetting(string settingpath)
    {
        //TODO预留
        return buildSetting;
    }

    #endregion
}
