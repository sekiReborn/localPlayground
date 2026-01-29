using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace HawkBrain.Modules.CustomRBAC.Extensions.TitleBar
{
    /// <summary>
    /// 标题栏状态指示器 ViewModel（自定义控件示例）
    /// </summary>
    /// <remarks>
    /// 演示场景：
    /// - 显示模块运行状态（运行中/暂停/错误）
    /// - 显示运行时长
    /// - 颜色随状态变化
    /// 
    /// 实际应用：
    /// - 可替换为实时设备状态
    /// - 可替换为订单进度
    /// - 可替换为任何需要实时更新的状态信息
    /// </remarks>
    public partial class StatusIndicatorViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _statusText = "就绪";

        [ObservableProperty]
        private string _statusColor = "#4CAF50"; // 绿色

        [ObservableProperty]
        private string _iconKind = "CheckCircle";

        [ObservableProperty]
        private TimeSpan _runningTime = TimeSpan.Zero;

        public StatusIndicatorViewModel()
        {
        }

        public StatusIndicatorViewModel(string statusText, string statusColor = "#4CAF50")
        {
            _statusText = statusText;
            _statusColor = statusColor;
        }

        /// <summary>
        /// 更新为运行状态
        /// </summary>
        public void SetRunning()
        {
            StatusText = "运行中";
            StatusColor = "#4CAF50"; // 绿色
            IconKind = "PlayCircle";
        }

        /// <summary>
        /// 更新为暂停状态
        /// </summary>
        public void SetPaused()
        {
            StatusText = "暂停";
            StatusColor = "#FF9800"; // 橙色
            IconKind = "PauseCircle";
        }

        /// <summary>
        /// 更新为错误状态
        /// </summary>
        public void SetError(string message)
        {
            StatusText = $"错误: {message}";
            StatusColor = "#F44336"; // 红色
            IconKind = "AlertCircle";
        }

        /// <summary>
        /// 更新运行时长
        /// </summary>
        public void UpdateRunningTime(TimeSpan time)
        {
            RunningTime = time;
        }
    }
}
