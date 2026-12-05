namespace WifiStationTool;

/// <summary>
/// 可实现该接口的页面：当用户切走时释放它占用的大块内存（表格结果、提取结果、临时文本等）。
/// 页面控件本身保留，避免下次切回时重建导致的闪烁。
/// </summary>
public interface IReleasablePage
{
    /// <summary>页面是否正在执行耗时任务（扫描/提取），忙碌时不应回收内存。</summary>
    bool IsBusy { get; }

    /// <summary>释放页面内的大块数据，保留界面与用户输入。</summary>
    void ReleaseResources();
}
