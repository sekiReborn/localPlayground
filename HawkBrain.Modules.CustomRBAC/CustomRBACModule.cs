using System.Collections.Generic;
using HawkBrain.Core.Abstractions;
using HawkBrain.Core.Abstractions.Modules;
using HawkBrain.Core.Infrastructure.Wpf.ModuleBases;
using Prism.Ioc;
using Prism.Modularity;
using Prism.Regions;

namespace HawkBrain.Modules.CustomRBAC
{
    /// <summary>
    /// 自定义RBAC模块
    /// 
    /// 作者：JRS - 技术中心
    /// 描述：自定义RBAC逻辑与UI
    /// 
    /// 模块功能：
    /// - 示例页面展示（数据表格、分页、事件、日志查看器、UI组件）
    /// - 示例对话框（Custom/Chromeless/InputDialog）
    /// - 状态栏/系统菜单扩展
    /// - EventAggregator 事件发布/订阅演示
    /// - INotificationService 通知服务演示
    /// </summary>
    [ModuleDevelopmentMode] // 开发模式标记，发布时可移除
    public class CustomRBACModule : HawkBrainModule
    {
        public override string ModuleId => "CustomRBAC";

        public override int Priority => 50;

        /// <summary>
        /// 注册模块类型
        /// </summary>
        /// <remarks>
        /// HawkBrainModule 基类会自动扫描并注册：
        /// - Pages 命名空间下的视图（*View + *ViewModel）
        /// - Dialogs 命名空间下的对话框
        /// - ExtensionProvider（状态栏/系统菜单扩展）
        /// 
        /// 如需手动注册特殊类型，可在此方法中添加。
        /// </remarks>
        protected override void RegisterModuleTypes(IContainerRegistry containerRegistry)
        {
            // 页面注册（如果禁用自动注册，手动注册示例）
            // containerRegistry.RegisterForNavigation<Pages.Dashboard.DashboardView, Pages.Dashboard.DashboardViewModel>();

            // 对话框注册（如果禁用自动注册，手动注册示例）
            // containerRegistry.RegisterDialog<Dialogs.SampleDialog.SampleDialogView, Dialogs.SampleDialog.SampleDialogViewModel>("SampleDialog");

            // 注册 API 服务示例（如有）
            // containerRegistry.RegisterApiService<IMyService, MyService>();
        }

        /// <summary>
        /// 模块初始化
        /// </summary>
        protected override void InitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
        {
            Logger.Info("自定义RBAC 模块初始化完成");

            // 在此处添加模块初始化逻辑
            // 例如：初始化数据、订阅事件等
        }

        /// <summary>
        /// 获取模块菜单项
        /// </summary>
        protected override IEnumerable<ModuleMenuItem> GetModuleMenuItems()
        {
            return new[]
            {
                new ModuleMenuItem
                {
                    Name = "自定义RBAC",
                    NavigationKey = "DashboardView",
                    Icon = "ViewDashboard",
                    Group = "自定义RBAC",
                    Order = 10
                }
            };
        }
    }
}
