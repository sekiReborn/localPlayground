using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HawkBrain.Core.Abstractions.Events.Application;
using HawkBrain.Core.Abstractions.Events.Module;
using HawkBrain.Core.Abstractions.Events.User;
using HawkBrain.Core.Abstractions.Interfaces.Development;
using HawkBrain.Core.Abstractions.Interfaces.Session;
using HawkBrain.Core.Infrastructure.Wpf.Services.NotificationService;
using Prism.Events;
using Prism.Navigation;
using Prism.Regions;
using Prism.Services.Dialogs;

namespace HawkBrain.Modules.CustomRBAC.Pages.Dashboard
{
    /// <summary>
    /// 仪表盘 ViewModel - 演示 HawkBrain 核心功能
    /// 
    /// 展示内容：
    /// - INavigationAware 页面导航
    /// - IEventAggregator 事件发布/订阅
    /// - IDialogService 对话框调用
    /// - INotificationService 通知服务
    /// - IUserSession 用户会话
    /// - IDevModeService 开发模式
    /// - 分页查询模式
    /// - CommunityToolkit.Mvvm 特性使用
    /// </summary>
    public partial class DashboardViewModel : ObservableObject, INavigationAware, IDestructible
    {
        #region 服务依赖

        private readonly IDialogService _dialogService;
        private readonly INotificationService _notificationService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IUserSession _userSession;
        private readonly IDevModeService _devModeService;

        // 事件订阅令牌（用于在 Destroy 时取消订阅）
        private SubscriptionToken? _userLoggedInToken;
        private SubscriptionToken? _moduleLifecycleToken;
        private SubscriptionToken? _applicationStartedToken;

        #endregion

        #region 页面基础属性

        /// <summary>
        /// 页面标题
        /// </summary>
        [ObservableProperty]
        private string _title = "我的模块";

        /// <summary>
        /// 状态文本
        /// </summary>
        [ObservableProperty]
        private string _statusText = "就绪";

        /// <summary>
        /// 是否正在加载
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StatusText))]
        private bool _isLoading;

        /// <summary>
        /// 是否为开发模式
        /// </summary>
        public bool IsDevMode => _devModeService?.IsDevModeEnabled ?? false;

        #endregion

        #region 筛选条件

        /// <summary>
        /// 搜索关键字
        /// </summary>
        [ObservableProperty]
        private string? _searchKeyword;

        /// <summary>
        /// 开始日期
        /// </summary>
        [ObservableProperty]
        private DateTime? _startDate;

        /// <summary>
        /// 结束日期
        /// </summary>
        [ObservableProperty]
        private DateTime? _endDate;

        /// <summary>
        /// 选中的状态
        /// </summary>
        [ObservableProperty]
        private int? _selectedStatus;

        /// <summary>
        /// 状态选项列表
        /// </summary>
        public ObservableCollection<StatusOption> StatusOptions { get; } = new()
        {
            new StatusOption { Value = null, DisplayName = "全部" },
            new StatusOption { Value = 0, DisplayName = "待处理" },
            new StatusOption { Value = 1, DisplayName = "处理中" },
            new StatusOption { Value = 2, DisplayName = "已完成" },
            new StatusOption { Value = 3, DisplayName = "已取消" }
        };

        #endregion

        #region 数据集合

        /// <summary>
        /// 示例数据列表
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasData))]
        private ObservableCollection<SampleItem> _sampleItems = new();

        /// <summary>
        /// 选中的数据项
        /// </summary>
        [ObservableProperty]
        private SampleItem? _selectedItem;

        /// <summary>
        /// 是否有数据
        /// </summary>
        public bool HasData => SampleItems.Count > 0;

        #endregion

        #region 分页属性

        /// <summary>
        /// 当前页码
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(FirstPageCommand))]
        [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand))]
        [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
        [NotifyCanExecuteChangedFor(nameof(LastPageCommand))]
        private int _pageIndex = 1;

        /// <summary>
        /// 每页大小
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TotalPages))]
        private int _pageSize = 10;

        /// <summary>
        /// 总记录数
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TotalPages))]
        private int _totalCount;

        /// <summary>
        /// 总页数
        /// </summary>
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;

        #endregion

        #region 事件演示属性

        /// <summary>
        /// 事件日志列表
        /// </summary>
        public ObservableCollection<EventLogItem> EventLogs { get; } = new();

        /// <summary>
        /// 自定义事件消息
        /// </summary>
        [ObservableProperty]
        private string? _customEventMessage;

        #endregion

        #region UI 组件演示属性

        /// <summary>
        /// Converter 演示标志
        /// </summary>
        [ObservableProperty]
        private bool _converterDemoFlag = true;

        /// <summary>
        /// 图标名称（用于 StringToPackIconConverter 演示）
        /// </summary>
        [ObservableProperty]
        private string _iconName = "Home";

        #endregion

        #region 构造函数

        public DashboardViewModel(
            IDialogService dialogService,
            INotificationService notificationService,
            IEventAggregator eventAggregator,
            IUserSession userSession,
            IDevModeService devModeService)
        {
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _eventAggregator = eventAggregator ?? throw new ArgumentNullException(nameof(eventAggregator));
            _userSession = userSession ?? throw new ArgumentNullException(nameof(userSession));
            _devModeService = devModeService ?? throw new ArgumentNullException(nameof(devModeService));

            // 订阅事件（演示 EventAggregator 用法）
            SubscribeEvents();
        }

        #endregion

        #region 事件订阅

        /// <summary>
        /// 订阅事件
        /// </summary>
        private void SubscribeEvents()
        {
            // 订阅用户登录事件
            _userLoggedInToken = _eventAggregator.GetEvent<UserLoggedInEvent>()
                .Subscribe(OnUserLoggedIn, ThreadOption.UIThread);

            // 订阅模块生命周期事件
            _moduleLifecycleToken = _eventAggregator.GetEvent<ModuleLifecycleEvent>()
                .Subscribe(OnModuleLifecycle, ThreadOption.UIThread);

            // 订阅应用启动事件
            _applicationStartedToken = _eventAggregator.GetEvent<ApplicationStartedEvent>()
                .Subscribe(OnApplicationStarted, ThreadOption.UIThread);
        }

        /// <summary>
        /// 处理用户登录事件
        /// </summary>
        private void OnUserLoggedIn(UserLoggedInEventArgs args)
        {
            AddEventLog("INFO", $"用户登录: {args.UserName} ({args.DisplayName})");
        }

        /// <summary>
        /// 处理模块生命周期事件
        /// </summary>
        private void OnModuleLifecycle(ModuleLifecycleEventArgs args)
        {
            AddEventLog("MODULE", $"模块 [{args.ModuleId}] 状态变更: {args.State}");
        }

        /// <summary>
        /// 处理应用启动事件
        /// </summary>
        private void OnApplicationStarted(ApplicationStartedEventArgs args)
        {
            AddEventLog("APP", $"应用启动完成，版本: {args.AppVersion}，耗时: {args.StartupDurationMs}ms");
        }

        /// <summary>
        /// 添加事件日志
        /// </summary>
        private void AddEventLog(string level, string message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                EventLogs.Add(new EventLogItem
                {
                    Timestamp = DateTime.Now,
                    Level = level,
                    Message = message
                });
            });
        }

        #endregion

        #region 数据查询命令

        /// <summary>
        /// 刷新/查询命令
        /// </summary>
        [RelayCommand]
        private async Task RefreshAsync()
        {
            IsLoading = true;
            StatusText = "加载中...";

            try
            {
                // 模拟 API 调用延迟
                await Task.Delay(500);

                // 生成模拟数据
                var items = Enumerable.Range(1, 50)
                    .Select(i => new SampleItem
                    {
                        Id = i,
                        Name = $"示例项目 {i}",
                        Status = i % 4,
                        StatusText = GetStatusText(i % 4),
                        CreatedAt = DateTime.Now.AddDays(-i),
                        Description = $"这是第 {i} 条记录的描述信息"
                    })
                    .ToList();

                // 应用筛选条件
                if (!string.IsNullOrWhiteSpace(SearchKeyword))
                {
                    items = items.Where(x => x.Name.Contains(SearchKeyword)).ToList();
                }

                if (SelectedStatus.HasValue)
                {
                    items = items.Where(x => x.Status == SelectedStatus.Value).ToList();
                }

                if (StartDate.HasValue)
                {
                    items = items.Where(x => x.CreatedAt >= StartDate.Value).ToList();
                }

                if (EndDate.HasValue)
                {
                    items = items.Where(x => x.CreatedAt <= EndDate.Value.AddDays(1)).ToList();
                }

                // 更新总数和分页数据
                TotalCount = items.Count;
                var pagedItems = items
                    .Skip((PageIndex - 1) * PageSize)
                    .Take(PageSize)
                    .ToList();

                SampleItems = new ObservableCollection<SampleItem>(pagedItems);
                StatusText = $"已加载 {SampleItems.Count}/{TotalCount} 条";
            }
            catch (Exception ex)
            {
                _notificationService.ShowError($"加载数据失败：{ex.Message}", "错误");
                StatusText = "加载失败";
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 重置筛选条件
        /// </summary>
        [RelayCommand]
        private void ResetFilter()
        {
            SearchKeyword = null;
            StartDate = null;
            EndDate = null;
            SelectedStatus = null;
            PageIndex = 1;
        }

        private static string GetStatusText(int status) => status switch
        {
            0 => "待处理",
            1 => "处理中",
            2 => "已完成",
            3 => "已取消",
            _ => "未知"
        };

        #endregion

        #region 分页命令

        [RelayCommand(CanExecute = nameof(CanGoPreviousPage))]
        private async Task FirstPageAsync()
        {
            PageIndex = 1;
            await RefreshAsync();
        }

        [RelayCommand(CanExecute = nameof(CanGoPreviousPage))]
        private async Task PreviousPageAsync()
        {
            if (PageIndex > 1)
            {
                PageIndex--;
                await RefreshAsync();
            }
        }

        [RelayCommand(CanExecute = nameof(CanGoNextPage))]
        private async Task NextPageAsync()
        {
            if (PageIndex < TotalPages)
            {
                PageIndex++;
                await RefreshAsync();
            }
        }

        [RelayCommand(CanExecute = nameof(CanGoNextPage))]
        private async Task LastPageAsync()
        {
            PageIndex = TotalPages;
            await RefreshAsync();
        }

        [RelayCommand]
        private async Task JumpToPageAsync(int targetPage)
        {
            if (targetPage >= 1 && targetPage <= TotalPages)
            {
                PageIndex = targetPage;
                await RefreshAsync();
            }
        }

        private bool CanGoPreviousPage() => PageIndex > 1;
        private bool CanGoNextPage() => PageIndex < TotalPages;

        #endregion

        #region 数据操作命令

        /// <summary>
        /// 编辑数据项
        /// </summary>
        [RelayCommand]
        private void EditItem(SampleItem? item)
        {
            if (item == null) return;

            // 使用 Custom 对话框样式编辑
            var parameters = new DialogParameters
            {
                { "ItemId", item.Id },
                { "ItemName", item.Name }
            };

            _dialogService.ShowDialog("SampleDialog", parameters, result =>
            {
                if (result.Result == ButtonResult.OK)
                {
                    _notificationService.ShowSuccess($"已保存项目: {item.Name}", "成功");
                    _ = RefreshAsync();
                }
            });
        }

        /// <summary>
        /// 删除数据项
        /// </summary>
        [RelayCommand]
        private async Task DeleteItemAsync(SampleItem? item)
        {
            if (item == null) return;

            var confirmed = await _notificationService.ShowConfirmation(
                $"确定要删除 \"{item.Name}\" 吗？此操作不可撤销。",
                "确认删除");

            if (confirmed)
            {
                // 模拟删除
                SampleItems.Remove(item);
                TotalCount--;
                _notificationService.ShowSuccess($"已删除: {item.Name}", "删除成功");
            }
        }

        #endregion

        #region 对话框命令

        /// <summary>
        /// 打开 Custom 对话框（带标题栏、可拖拽、可调整大小）
        /// </summary>
        [RelayCommand]
        private void OpenCustomDialog()
        {
            // 注册对话框时使用 CustomDialogWindow 作为宿主
            // containerRegistry.RegisterDialogWindow<CustomDialogWindow>();

            var parameters = new DialogParameters
            {
                { "Message", "这是一个 Custom 对话框示例，具有完整的标题栏和调整大小功能。" }
            };

            _dialogService.ShowDialog("SampleDialogView", parameters, result =>
            {
                if (result.Result == ButtonResult.OK)
                {
                    var inputText = result.Parameters.GetValue<string>("InputText");
                    _notificationService.ShowSuccess($"输入内容: {inputText}", "Custom Dialog");
                    AddEventLog("DIALOG", $"Custom 对话框确认，输入: {inputText}");
                }
                else
                {
                    AddEventLog("DIALOG", "Custom 对话框取消");
                }
            });
        }

        /// <summary>
        /// 打开 Chromeless 对话框（无边框、轻量级）
        /// </summary>
        [RelayCommand]
        private void OpenChromelessDialog()
        {
            // Chromeless 对话框适合快速确认、提示等场景
            // 使用 ChromelessDialogWindow 作为宿主

            var parameters = new DialogParameters
            {
                { "Message", "这是一个 Chromeless 对话框示例，无边框、轻量级设计。" }
            };

            _dialogService.ShowDialog("SampleDialogView", parameters, result =>
            {
                if (result.Result == ButtonResult.OK)
                {
                    AddEventLog("DIALOG", "Chromeless 对话框确认");
                }
            }, "ChromelessDialog");
        }

        /// <summary>
        /// 打开输入对话框（使用 InputDialogView）
        /// </summary>
        [RelayCommand]
        private void OpenInputDialog()
        {
            var parameters = new DialogParameters
            {
                { "PromptText", "请输入项目名称：" },
                { "Placeholder", "例如：新功能模块" },
                { "IconKind", "TextBoxEdit" }
            };

            _dialogService.ShowDialog("InputDialogView", parameters, result =>
            {
                if (result.Result == ButtonResult.OK)
                {
                    var inputValue = result.Parameters.GetValue<string>("InputValue");
                    _notificationService.ShowSuccess($"输入内容: {inputValue}", "输入对话框");
                    AddEventLog("DIALOG", $"输入对话框确认，值: {inputValue}");
                }
            });
        }

        #endregion

        #region 事件发布命令

        /// <summary>
        /// 发布用户登录事件
        /// </summary>
        [RelayCommand]
        private void PublishUserLoginEvent()
        {
            _eventAggregator.GetEvent<UserLoggedInEvent>().Publish(new UserLoggedInEventArgs
            {
                UserId = Guid.NewGuid(),
                UserName = "demo_user",
                DisplayName = "演示用户",
                LoginTime = DateTime.Now,
                RoleCodes = new[] { "admin", "user" },
                PermissionCodes = new[] { "read", "write", "delete" }
            });

            AddEventLog("PUBLISH", "已发布 UserLoggedInEvent");
        }

        /// <summary>
        /// 发布模块生命周期事件
        /// </summary>
        [RelayCommand]
        private void PublishModuleLifecycleEvent()
        {
            _eventAggregator.GetEvent<ModuleLifecycleEvent>().Publish(new ModuleLifecycleEventArgs
            {
                ModuleId = "MyModule1",
                State = Core.Abstractions.Events.Module.ModuleState.Loaded,
                Message = "模块加载完成"
            });

            AddEventLog("PUBLISH", "已发布 ModuleLifecycleEvent");
        }

        /// <summary>
        /// 发布应用启动事件
        /// </summary>
        [RelayCommand]
        private void PublishApplicationEvent()
        {
            _eventAggregator.GetEvent<ApplicationStartedEvent>().Publish(new ApplicationStartedEventArgs
            {
                AppVersion = "2.0.0",
                StartupDurationMs = 1234
            });

            AddEventLog("PUBLISH", "已发布 ApplicationStartedEvent");
        }

        /// <summary>
        /// 发布自定义事件
        /// </summary>
        [RelayCommand]
        private void PublishCustomEvent()
        {
            if (string.IsNullOrWhiteSpace(CustomEventMessage))
            {
                _notificationService.ShowWarning("请输入消息内容", "提示");
                return;
            }

            AddEventLog("CUSTOM", CustomEventMessage);
            _notificationService.ShowInfo($"自定义事件已发布: {CustomEventMessage}", "事件");
            CustomEventMessage = string.Empty;
        }

        /// <summary>
        /// 清空事件日志
        /// </summary>
        [RelayCommand]
        private void ClearEventLogs()
        {
            EventLogs.Clear();
        }

        #endregion

        #region 通知服务命令

        [RelayCommand]
        private void ShowInfoNotification()
        {
            _notificationService.ShowInfo("这是一条信息通知", "提示");
        }

        [RelayCommand]
        private void ShowSuccessNotification()
        {
            _notificationService.ShowSuccess("操作成功完成！", "成功");
        }

        [RelayCommand]
        private void ShowWarningNotification()
        {
            _notificationService.ShowWarning("请注意检查输入内容", "警告");
        }

        [RelayCommand]
        private void ShowErrorNotification()
        {
            _notificationService.ShowError("发生了一个错误，请重试", "错误");
        }

        #endregion

        #region INavigationAware

        public void OnNavigatedTo(NavigationContext navigationContext)
        {
            AddEventLog("NAV", "导航到 Dashboard 页面");
            _ = RefreshAsync();
        }

        public bool IsNavigationTarget(NavigationContext navigationContext)
        {
            return true; // 复用同一实例
        }

        public void OnNavigatedFrom(NavigationContext navigationContext)
        {
            AddEventLog("NAV", "离开 Dashboard 页面");
        }

        #endregion

        #region IDestructible

        public void Destroy()
        {
            // 取消事件订阅，防止内存泄漏
            _userLoggedInToken?.Dispose();
            _moduleLifecycleToken?.Dispose();
            _applicationStartedToken?.Dispose();
        }

        #endregion
    }

    #region 辅助类

    /// <summary>
    /// 状态选项
    /// </summary>
    public class StatusOption
    {
        public int? Value { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    /// <summary>
    /// 示例数据项
    /// </summary>
    public class SampleItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusText { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>
    /// 事件日志项
    /// </summary>
    public class EventLogItem
    {
        public DateTime Timestamp { get; set; }
        public string Level { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    #endregion
}
