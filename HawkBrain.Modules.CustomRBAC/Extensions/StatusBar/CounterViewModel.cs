using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace HawkBrain.Modules.CustomRBAC.Extensions.StatusBar
{
    /// <summary>
    /// 状态栏计数器 ViewModel - 演示自定义状态栏控件
    /// 
    /// 使用 CommunityToolkit.Mvvm 特性：
    /// - [ObservableProperty] 自动生成属性
    /// - [RelayCommand] 自动生成命令
    /// - [NotifyPropertyChangedFor] 联动更新
    /// 
    /// 实现 IDisposable 用于资源清理
    /// </summary>
    public partial class CounterViewModel : ObservableObject, IDisposable
    {
        private bool _disposed;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CountDisplay))]
        private int _count;

        /// <summary>
        /// 计数显示文本
        /// </summary>
        public string CountDisplay => $"计数: {Count}";

        /// <summary>
        /// 增加计数
        /// </summary>
        [RelayCommand]
        private void Increment() => Count++;

        /// <summary>
        /// 减少计数
        /// </summary>
        [RelayCommand]
        private void Decrement()
        {
            if (Count > 0) Count--;
        }

        /// <summary>
        /// 重置计数
        /// </summary>
        [RelayCommand]
        private void Reset() => Count = 0;

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            // 清理订阅、定时器等资源
            // 示例：如果有定时器
            // _timer?.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}
