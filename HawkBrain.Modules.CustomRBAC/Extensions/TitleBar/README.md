# HawkBrain 模块模板 - TitleBar 扩展示例

## 概述

模板项目现已包含完整的 **TitleBar（标题栏）扩展示例**，展示如何使用极简 API 向主窗口标题栏添加自定义内容。

---

## 包含的示例

### 1. **图标+文字** - 显示模块版本

```csharp
AddTitleBarIconWithText(
    id: "ModuleVersion",
    icon: "InformationOutline",
    text: "鑷畾涔塕BAC v1.0",
    tooltip: "模块版本信息");
```

**特点**：
- 静态显示
- 一行代码完成注册
- 自动应用主题颜色

---

### 2. **按钮** - 快捷操作

```csharp
AddTitleBarButton(
    id: "QuickAction",
    icon: "Lightning",
    command: new RelayCommand(OnQuickActionClick),
    tooltip: "快捷操作（示例）");
```

**特点**：
- 支持命令绑定
- 自动显示 Tooltip
- 点击触发事件处理

---

### 3. **自定义控件** - 状态指示器（动态更新）

```csharp
_statusIndicator = new StatusIndicatorViewModel("就绪", "#4CAF50");
AddTitleBarCustomControl<StatusIndicatorView, StatusIndicatorViewModel>(
    id: "StatusIndicator",
    viewModel: _statusIndicator,
    tooltip: "鑷畾涔塕BAC 运行状态",
    inLeftRegion: true);
```

**特点**：
- 完全自定义 UI
- 支持实时数据更新
- MVVM 架构
- 包含运行时长计时器
- 状态自动变色（运行/暂停/错误）

---

## 文件结构

```
Extensions/
└── TitleBar/
    ├── StatusIndicatorView.xaml        # 自定义控件视图
    ├── StatusIndicatorView.xaml.cs     # 视图代码
    └── StatusIndicatorViewModel.cs     # 视图模型（MVVM）
```

---

## StatusIndicatorViewModel API

### 属性

| 属性 | 类型 | 说明 |
|------|------|------|
| `StatusText` | string | 状态文本 |
| `StatusColor` | string | 状态颜色（Hex） |
| `IconKind` | string | MaterialDesign 图标名称 |
| `RunningTime` | TimeSpan | 运行时长 |

### 方法

| 方法 | 说明 |
|------|------|
| `SetRunning()` | 设置为运行状态（绿色） |
| `SetPaused()` | 设置为暂停状态（橙色） |
| `SetError(message)` | 设置为错误状态（红色） |
| `UpdateRunningTime(time)` | 更新运行时长 |

---

## 使用场景

### 工业场景（MES）
- **设备状态监控** - 实时显示设备运行状态
- **生产进度** - 显示当前订单完成进度
- **在线设备数** - 显示在线/离线设备统计
- **告警通知** - 快捷查看和处理告警

### 通用场景
- **模块版本** - 显示当前模块版本号
- **连接状态** - 显示服务器连接状态
- **任务进度** - 显示后台任务执行进度
- **用户信息** - 显示当前登录用户

---

## 自定义开发

### 创建自己的 TitleBar 控件

**1. 创建 ViewModel**
```csharp
public partial class MyCustomViewModel : ObservableObject
{
    [ObservableProperty]
    private string _myData;
}
```

**2. 创建 View（XAML）**
```xaml
<UserControl>
    <TextBlock Text="{Binding MyData}" />
</UserControl>
```

**3. 注册到 TitleBar**
```csharp
var viewModel = new MyCustomViewModel { MyData = "初始值" };
AddTitleBarCustomControl<MyCustomView, MyCustomViewModel>(
    id: "MyCustom",
    viewModel: viewModel);
```

**4. 动态更新**
```csharp
viewModel.MyData = "新值"; // 自动刷新 UI
```

---

## 条件编译

模板支持通过参数控制是否包含 TitleBar 示例：

```bash
# 创建模块时禁用 TitleBar 示例
dotnet new hawkbrain-module -n MyModule --EnableTitleBarExample false
```

**参数**：
- `EnableTitleBarExample` - 是否包含标题栏示例（默认：true）
- `EnableStatusBarExample` - 是否包含状态栏示例（默认：true）
- `EnableSystemMenuExample` - 是否包含系统菜单示例（默认：true）

---

## 最佳实践

1. **保存 ViewModel 引用** - 用于动态更新
2. **使用 Dispatcher.Invoke** - 跨线程更新 UI
3. **清理资源** - 在 `OnUnregisterExtensions` 中停止定时器
4. **合理使用条件编译** - 根据需要包含/排除示例代码
5. **遵循命名约定** - ID 使用 PascalCase

---

## 完整示例

参考 `SystemManagementExtensionProvider.cs` 查看完整的 MES 工业场景示例，包括：
- 设备状态监控
- 生产统计（产量、良品率）
- 在线设备数
- 实时告警跑马灯

---

## 技术栈

- **MVVM** - CommunityToolkit.Mvvm
- **UI 框架** - MaterialDesignInXaml
- **依赖注入** - Prism.Ioc
- **事件聚合** - Prism.Events

---

## 帮助文档

- [扩展系统开发指南](../../docs/HawkBrain-Extension-System-Developer-Guide.md)
- [MES 集成示例](../../docs/HawkBrain-Extension-MES-Integration-Example.md)

---

**现在您可以快速创建包含完整扩展示例的 HawkBrain 模块！**
