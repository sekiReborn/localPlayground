using System;
using CommunityToolkit.Mvvm.Input;
using HawkBrain.Core.Abstractions.Events.Module;
using HawkBrain.Core.Infrastructure.Wpf.Extensions;
using HawkBrain.Core.Infrastructure.Wpf.Services.NotificationService;
using HawkBrain.Core.Infrastructure.Wpf.ViewModels.StatusBar;
using HawkBrain.Core.Infrastructure.Wpf.ViewModels.TitleBar;
using HawkBrain.Modules.CustomRBAC.Extensions.StatusBar;
using HawkBrain.Modules.CustomRBAC.Extensions.TitleBar;
using Prism.Events;
using Prism.Ioc;

namespace HawkBrain.Modules.CustomRBAC.Extensions
{
    /// <summary>
    /// 自定义RBAC模块的扩展提供者
    /// 
    /// 功能演示：
    /// - 状态栏扩展（文本、图标、图标+文本）
    /// - 系统菜单扩展（用户菜单、工具菜单）
    /// - 标题栏扩展（图标+文本、按钮、自定义控件）
    /// - 服务集成（INotificationService、IEventAggregator）
    /// 
    /// 设计说明：
    /// - 使用极简 API（AddText、AddIcon、AddIconText、AddMenu、AddTitleBarXxx）
    /// - 无需传递 IContainerProvider（自动管理）
    /// - ModuleId 自动推断为 "CustomRBAC"
    /// - 自动清理已注册的扩展
    /// 
    /// ⚠️ 重要：不要添加构造函数参数！ExtensionProviderBase 必须有无参构造函数
    /// </summary>
    public class CustomRBACExtensionProvider : ExtensionProviderBase
    {
        #region 字段

        public override int Priority => 50;

        private StatusBarIconViewModel? _statusIcon;
        private StatusBarIconWithTextViewModel? _moduleInfo;
        private StatusIndicatorViewModel? _statusIndicator;
        private System.Timers.Timer? _updateTimer;
        private DateTime _startTime;
        private INotificationService? _notificationService;
        private IEventAggregator? _eventAggregator;

        #endregion

        /// <summary>
        /// 注册扩展
        /// </summary>
        protected override void OnRegisterExtensions(IContainerProvider containerProvider)
        {
            // ⚠️ 重要：在方法中解析服务，而不是构造函数
            _notificationService = containerProvider.Resolve<INotificationService>();
            _eventAggregator = containerProvider.Resolve<IEventAggregator>();

            RegisterStatusBarExtensions();
            RegisterSystemMenuExtensions();
            RegisterTitleBarExtensions();

            // 发布模块加载事件
            _eventAggregator?.GetEvent<ModuleLifecycleEvent>().Publish(new ModuleLifecycleEventArgs
            {
                ModuleId = ModuleId,
                State = ModuleState.Loaded,
                Message = "自定义RBAC 扩展注册完成"
            });
        }

        /// <summary>
        /// 注册状态栏扩展（使用极简 API）
        /// </summary>
        private void RegisterStatusBarExtensions()
        {
            // 1. 静态文本：一行代码
            AddText("Version", "自定义RBAC v1.0");

            // 2. 动态图标：保存引用以便后续更新
            _statusIcon = AddIcon("Status", "CheckCircle", "模块状态正常");

            // 3. 图标+文本：保存引用以便动态更新
            _moduleInfo = AddIconText("Info", "Information", "就绪");

            // 示例：模拟状态变化（实际项目中应从服务获取数据）
            // _statusIcon.Icon = "AlertCircle";
            // _statusIcon.Foreground = "#FF9800";
            // _moduleInfo.Text = "运行中";
        }

        /// <summary>
        /// 注册系统菜单扩展（使用极简 API）
        /// </summary>
        private void RegisterSystemMenuExtensions()
        {
            // 用户菜单：一行代码，可选图标和排序
            AddMenu("Settings", "自定义RBAC设置", OnSettingsClick, icon: "Cog", order: 10);

            // 工具菜单：一行代码
            AddMenu("Tools", "自定义RBAC工具", OnToolsClick, icon: "Toolbox", order: 20);
        }

        private void OnSettingsClick()
        {
            _notificationService?.ShowInfo("打开设置对话框（示例）\n\n您可以在这里跳转到设置页面或打开对话框。", "自定义RBAC");
        }

        private void OnToolsClick()
        {
            _notificationService?.ShowInfo("打开工具窗口（示例）\n\n您可以在这里打开工具窗口或执行工具操作。", "自定义RBAC");
        }

        /// <summary>
        /// 注册标题栏扩展（使用极简 API）
        /// </summary>
        private void RegisterTitleBarExtensions()
        {
            // 1. 图标+文字：显示模块版本
            AddTitleBarIconWithText(
                id: "ModuleVersion",
                icon: "InformationOutline",
                text: "自定义RBAC v1.0",
                tooltip: "模块版本信息");

            // 2. 按钮：快捷操作
            AddTitleBarButton(
                id: "QuickAction",
                icon: "Lightning",
                command: new RelayCommand(OnQuickActionClick),
                tooltip: "快捷操作（示例）");

            // 3. 自定义控件：状态指示器（演示动态更新）
            _statusIndicator = new StatusIndicatorViewModel("就绪", "#4CAF50");
            AddTitleBarCustomControl<StatusIndicatorView, StatusIndicatorViewModel>(
                id: "StatusIndicator",
                viewModel: _statusIndicator,
                tooltip: "自定义RBAC 运行状态",
                inLeftRegion: true);

            // 启动定时器模拟状态更新
            StartStatusUpdateTimer();
        }

        private void OnQuickActionClick()
        {
            _notificationService?.ShowSuccess("快捷操作执行成功！\n\n您可以在这里执行任何快捷操作。", "自定义RBAC");
        }

        /// <summary>
        /// 启动状态更新定时器（演示动态更新）
        /// </summary>
        private void StartStatusUpdateTimer()
        {
            _startTime = DateTime.Now;
            _statusIndicator?.SetRunning();

            _updateTimer = new System.Timers.Timer(1000); // 每秒更新
            _updateTimer.Elapsed += (s, e) =>
            {
                System.Windows.Application.Current?.Dispatcher?.Invoke(() =>
                {
                    // 更新运行时长
                    var elapsed = DateTime.Now - _startTime;
                    _statusIndicator?.UpdateRunningTime(elapsed);

                    // 模拟状态变化（实际项目中应从服务获取）
                    // 每 10 秒切换一次状态
                    var totalSeconds = (int)elapsed.TotalSeconds;
                    if (totalSeconds % 20 == 0 && totalSeconds > 0)
                    {
                        _statusIndicator?.SetError("模拟错误");
                    }
                    else if (totalSeconds % 10 == 0 && totalSeconds > 0)
                    {
                        _statusIndicator?.SetPaused();
                    }
                    else if (totalSeconds % 5 == 0)
                    {
                        _statusIndicator?.SetRunning();
                    }
                });
            };
            _updateTimer.Start();
        }

        /// <summary>
        /// 清理扩展资源
        /// </summary>
        protected override void OnUnregisterExtensions(IContainerProvider containerProvider)
        {
            // 停止定时器
            if (_updateTimer != null)
            {
                _updateTimer.Stop();
                _updateTimer.Dispose();
                _updateTimer = null;
            }

            // 发布模块卸载事件
            _eventAggregator?.GetEvent<ModuleLifecycleEvent>().Publish(new ModuleLifecycleEventArgs
            {
                ModuleId = ModuleId,
                State = ModuleState.Unloaded,
                Message = "自定义RBAC 扩展已卸载"
            });
        }
    }
}
