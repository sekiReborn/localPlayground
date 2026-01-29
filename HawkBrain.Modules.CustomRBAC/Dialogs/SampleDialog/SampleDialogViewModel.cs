using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HawkBrain.Core.Infrastructure.Wpf.Services.NotificationService;
using Prism.Services.Dialogs;

namespace HawkBrain.Modules.CustomRBAC.Dialogs.SampleDialog
{
    /// <summary>
    /// 示例对话框 ViewModel - 演示 Prism IDialogAware 标准用法
    /// 
    /// 展示内容：
    /// - IDialogAware 接口实现
    /// - 参数传递和返回
    /// - 表单验证
    /// - 异步保存操作
    /// - 取消和确认逻辑
    /// </summary>
    public partial class SampleDialogViewModel : ObservableObject, IDialogAware
    {
        #region 服务依赖

        private readonly INotificationService _notificationService;

        #endregion

        #region IDialogAware 实现

        public string Title { get; private set; } = "示例对话框";

        public event Action<IDialogResult>? RequestClose;

        public bool CanCloseDialog() => !IsSaving;

        public void OnDialogClosed()
        {
            // 对话框关闭时的清理逻辑
        }

        public void OnDialogOpened(IDialogParameters parameters)
        {
            // 从参数获取数据
            if (parameters.TryGetValue("ItemId", out int itemId))
            {
                _itemId = itemId;
                Title = "编辑项目";
                _ = LoadItemAsync(itemId);
            }
            else
            {
                Title = "新增项目";
            }

            if (parameters.TryGetValue("ItemName", out string itemName))
            {
                ItemName = itemName;
            }

            if (parameters.TryGetValue("Message", out string message))
            {
                Message = message;
            }

            OnPropertyChanged(nameof(Title));
        }

        #endregion

        #region 基础属性

        private int? _itemId;

        /// <summary>
        /// 对话框图标
        /// </summary>
        public string DialogIcon => _itemId.HasValue ? "Pencil" : "Plus";

        /// <summary>
        /// 提示消息
        /// </summary>
        [ObservableProperty]
        private string _message = "请填写以下表单信息，带 * 号为必填项。";

        /// <summary>
        /// 是否正在加载
        /// </summary>
        [ObservableProperty]
        private bool _isLoading;

        /// <summary>
        /// 是否正在保存
        /// </summary>
        [ObservableProperty]
        private bool _isSaving;

        #endregion

        #region 表单属性

        /// <summary>
        /// 项目名称
        /// </summary>
        [ObservableProperty]
        private string? _itemName;

        /// <summary>
        /// 项目编码
        /// </summary>
        [ObservableProperty]
        private string? _itemCode;

        /// <summary>
        /// 选中状态
        /// </summary>
        [ObservableProperty]
        private int _selectedStatus;

        /// <summary>
        /// 状态选项
        /// </summary>
        public ObservableCollection<StatusOption> StatusOptions { get; } = new()
        {
            new StatusOption { Value = 0, DisplayName = "待处理" },
            new StatusOption { Value = 1, DisplayName = "处理中" },
            new StatusOption { Value = 2, DisplayName = "已完成" },
            new StatusOption { Value = 3, DisplayName = "已取消" }
        };

        /// <summary>
        /// 优先级
        /// </summary>
        [ObservableProperty]
        private int _priority = 50;

        /// <summary>
        /// 是否启用
        /// </summary>
        [ObservableProperty]
        private bool _isEnabled = true;

        /// <summary>
        /// 描述
        /// </summary>
        [ObservableProperty]
        private string? _description;

        #endregion

        #region 验证属性

        /// <summary>
        /// 验证错误信息
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasValidationError))]
        private string? _validationError;

        /// <summary>
        /// 是否有验证错误
        /// </summary>
        public bool HasValidationError => !string.IsNullOrEmpty(ValidationError);

        #endregion

        #region 构造函数

        public SampleDialogViewModel(INotificationService notificationService)
        {
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        }

        #endregion

        #region 命令

        /// <summary>
        /// 确认命令
        /// </summary>
        [RelayCommand]
        private async Task ConfirmAsync()
        {
            // 清除之前的验证错误
            ValidationError = null;

            // 验证表单
            if (!ValidateForm())
            {
                return;
            }

            IsSaving = true;

            try
            {
                // 模拟保存操作
                await Task.Delay(800);

                // 构建返回参数
                var result = new DialogParameters
                {
                    { "InputText", ItemName },
                    { "ItemCode", ItemCode },
                    { "Status", SelectedStatus },
                    { "Priority", Priority },
                    { "IsEnabled", IsEnabled },
                    { "Description", Description }
                };

                if (_itemId.HasValue)
                {
                    result.Add("ItemId", _itemId.Value);
                }

                RequestClose?.Invoke(new DialogResult(ButtonResult.OK, result));
            }
            catch (Exception ex)
            {
                ValidationError = $"保存失败：{ex.Message}";
                _notificationService.ShowError(ValidationError, "错误");
            }
            finally
            {
                IsSaving = false;
            }
        }

        /// <summary>
        /// 取消命令
        /// </summary>
        [RelayCommand]
        private void Cancel()
        {
            RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel));
        }

        /// <summary>
        /// 重置命令
        /// </summary>
        [RelayCommand]
        private void Reset()
        {
            ItemName = null;
            ItemCode = null;
            SelectedStatus = 0;
            Priority = 50;
            IsEnabled = true;
            Description = null;
            ValidationError = null;
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 加载项目数据（编辑模式）
        /// </summary>
        private async Task LoadItemAsync(int itemId)
        {
            IsLoading = true;

            try
            {
                // 模拟 API 调用
                await Task.Delay(500);

                // 模拟加载数据
                ItemName = $"项目 {itemId}";
                ItemCode = $"ITEM-{itemId:D4}";
                SelectedStatus = itemId % 4;
                Priority = itemId * 10 % 100;
                IsEnabled = itemId % 2 == 0;
                Description = $"这是项目 {itemId} 的描述信息";
            }
            catch (Exception ex)
            {
                _notificationService.ShowError($"加载数据失败：{ex.Message}", "错误");
                RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel));
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 验证表单
        /// </summary>
        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(ItemName))
            {
                ValidationError = "请输入项目名称";
                return false;
            }

            if (ItemName.Length < 2)
            {
                ValidationError = "项目名称至少需要 2 个字符";
                return false;
            }

            if (ItemName.Length > 50)
            {
                ValidationError = "项目名称不能超过 50 个字符";
                return false;
            }

            return true;
        }

        #endregion
    }

    /// <summary>
    /// 状态选项
    /// </summary>
    public class StatusOption
    {
        public int Value { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }
}
