# HawkBrain 模块开发指南

## ?? 目录

- [1. 概述](#1-概述)
- [2. 模块生命周期](#2-模块生命周期)
- [3. 快速开始](#3-快速开始)
- [4. 模块结构](#4-模块结构)
- [5. 生命周期钩子详解](#5-生命周期钩子详解)
- [6. 常见场景](#6-常见场景)
- [7. 最佳实践](#7-最佳实践)
- [8. 故障排查](#8-故障排查)

---

## 1. 概述

HawkBrain Shell 基于 **Prism 框架**构建，采用**模块化架构**。每个模块都是一个独立的程序集（DLL），通过实现 `IBusinessModule` 接口集成到主程序中。

### 核心概念

```
┌─────────────────────────────────────────────────────────┐
│                  HawkBrain Shell                        │
│  ┌───────────────────────────────────────────────────┐  │
│  │         Prism ModuleManager                       │  │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐        │  │
│  │  │ Module A │  │ Module B │  │ Module C │  ...   │  │
│  │  └──────────┘  └──────────┘  └──────────┘        │  │
│  └───────────────────────────────────────────────────┘  │
│                                                         │
│  共享服务: DI 容器、事件总线、导航、菜单管理等          │
└─────────────────────────────────────────────────────────┘
```

### 关键接口

| 接口/类 | 来源 | 用途 |
|--------|------|------|
| `IModule` | Prism | Prism 框架的基础模块接口 |
| `IBusinessModule` | HawkBrain | 扩展的业务模块接口 |
| `ModuleBase` | HawkBrain | 模块基类（推荐继承） |

---

## 2. 模块生命周期

### 完整生命周期流程

```
应用启动
    ↓
┌───────────────────────────────────────────────────────────┐
│ 1?? 模块发现阶段 (RuntimeModuleManager)                   │
├───────────────────────────────────────────────────────────┤
│ ? 扫描 Modules/ 目录                                      │
│ ? 读取 module.json 清单                                   │
│ ? 验证许可证和特性需求                                     │
│ ? 添加到 ModuleCatalog                                    │
└───────────────────────────────────────────────────────────┘
    ↓
┌───────────────────────────────────────────────────────────┐
│ 2?? 类型注册阶段 (RegisterTypes)                          │
├───────────────────────────────────────────────────────────┤
│ ? Prism 创建模块实例                                      │
│ ? 调用 RegisterTypes(IContainerRegistry)                  │
│ ? ? 注册视图、ViewModel、服务到 DI 容器                  │
│ ? ?? 此时容器尚未完全构建，不能 Resolve 其他服务          │
└───────────────────────────────────────────────────────────┘
    ↓
┌───────────────────────────────────────────────────────────┐
│ 3?? 模块初始化阶段 (OnInitialized)                        │
├───────────────────────────────────────────────────────────┤
│ ? 调用 OnInitialized(IContainerProvider)                  │
│ ? ? 可以 Resolve 容器中的服务                            │
│ ? ? 订阅事件、初始化后台任务、预加载数据                 │
│ ? 发布菜单注册事件                                        │
└───────────────────────────────────────────────────────────┘
    ↓
┌───────────────────────────────────────────────────────────┐
│ 4?? 运行阶段                                              │
├───────────────────────────────────────────────────────────┤
│ ? 用户与模块交互                                          │
│ ? 导航到视图、执行业务逻辑                                │
└───────────────────────────────────────────────────────────┘
    ↓
┌───────────────────────────────────────────────────────────┐
│ 5?? 卸载阶段 (OnUnload) - 可选                            │
├───────────────────────────────────────────────────────────┤
│ ? 应用关闭或模块被卸载时调用                              │
│ ? ? 取消事件订阅、释放资源、停止后台任务                 │
└───────────────────────────────────────────────────────────┘
```

---

## 3. 快速开始

### 3.1 创建模块项目

1. **创建 WPF 类库项目**

```xml
<!-- MyModule.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net6.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>

  <ItemGroup>
    <!-- 引用核心库 -->
    <ProjectReference Include="..\..\Core\HawkBrain.Core.Abstractions\HawkBrain.Core.Abstractions.csproj" />
    <ProjectReference Include="..\..\Core\HawkBrain.Core.Infrastructure.Wpf\HawkBrain.Core.Infrastructure.Wpf.csproj" />
  </ItemGroup>
</Project>
```

2. **创建模块主类**

```csharp
using HawkBrain.Core.Abstractions;
using HawkBrain.Core.Infrastructure.Wpf.ModuleBases;
using Prism.Ioc;
using Prism.Regions;

namespace MyCompany.Modules.MyModule
{
    /// <summary>
    /// 我的模块 - 示例模块
    /// </summary>
    public class MyModule : ModuleBase
    {
        public override string ModuleId => "MyModule";
        public override string DisplayName => "我的模块";
        public override int Priority => 100;

        /// <summary>
        /// 1?? 注册类型到 DI 容器
        /// </summary>
        protected override void OnRegisterTypes(IContainerRegistry containerRegistry)
        {
            // 注册视图和 ViewModel
            containerRegistry.RegisterForNavigation<MyView, MyViewModel>();
            
            // 注册服务（可选）
            containerRegistry.RegisterSingleton<IMyService, MyService>();
        }

        /// <summary>
        /// 2?? 模块初始化（可以使用容器中的服务）
        /// </summary>
        protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
        {
            // 在这里执行初始化逻辑
            var myService = containerProvider.Resolve<IMyService>();
            myService.Initialize();
        }

        /// <summary>
        /// 3?? 获取模块菜单项
        /// </summary>
        public override IEnumerable<ModuleMenuItem> GetMenuItems()
        {
            return new[]
            {
                new ModuleMenuItem
                {
                    Name = "我的功能",
                    NavigationKey = "MyView",
                    Icon = "Home",
                    Group = "功能模块",
                    Order = 10
                }
            };
        }

        /// <summary>
        /// 4?? 模块卸载（可选）
        /// </summary>
        protected override void OnUnloadModule()
        {
            // 清理资源
        }
    }
}
```

3. **创建 module.json 清单**

```json
{
  "moduleId": "MyModule",
  "displayName": "我的模块",
  "entryType": "MyCompany.Modules.MyModule.MyModule",
  "version": "1.0.0",
  "description": "这是一个示例模块",
  "author": "我的公司",
  "minShellVersion": "2.0.0",
  "dependencies": [],
  "requiredLicenseTypes": ["Enterprise", "Premium"],
  "loadMode": "Auto",
  "priority": 100
}
```

4. **部署模块**

将编译后的文件复制到：
```
bin/Modules/MyModule/
├── MyModule.dll
├── module.json
└── (其他依赖文件)
```

---

## 4. 模块结构

### 推荐的项目结构

```
MyModule/
├── MyModule.cs                     # 模块入口类
├── module.json                     # 模块清单
├── Pages/                          # 页面视图
│   ├── MyView.xaml
│   └── MyViewModel.cs
├── Dialogs/                        # 对话框
│   ├── MyDialog.xaml
│   └── MyDialogViewModel.cs
├── Services/                       # 模块服务
│   ├── IMyService.cs
│   └── MyService.cs
└── Models/                         # 数据模型
    └── MyModel.cs
```

---

## 4.1 module.json 配置详解

### 完整配置示例

```json
{
  // ========== 必填字段 ==========
  "moduleId": "MyModule",
  "displayName": "我的模块",
  "entryType": "MyCompany.Modules.MyModule.MyModule",
  "version": "1.0.0",

  // ========== 推荐填写 ==========
  "description": "这是一个示例模块，提供 XXX 功能",
  "author": "我的公司 / 开发者名称",
  "minShellVersion": "2.0.0",

  // ========== 可选字段 - 依赖管理 ==========
  "dependencies": ["SystemManagement", "Dashboard"],

  // ========== 可选字段 - 许可证控制 ==========
  "requiredLicenseTypes": ["Enterprise", "Premium"],

  // ========== 可选字段 - 特性需求 ==========
  "requiredFeaturesAny": ["DA", "EM"],        // OR 逻辑
  "requiredFeaturesAll": ["PM"],              // AND 逻辑

  // ========== 可选字段 - 加载行为 ==========
  "loadMode": "Auto",                         // "Auto" | "OnDemand"
  "priority": 100,                            // 数字越小优先级越高

  // ========== 可选字段 - 权限声明 ==========
  "permissionsDeclared": [
    "MyModule.View",
    "MyModule.Edit",
    "MyModule.Delete"
  ],

  // ========== 预留字段（当前版本未使用）==========
  "isolation": "Shared",                      // "Shared" | "AssemblyLoadContext"
  "hash": "SHA256:...",
  "signature": "..."
}
```

---

### 字段详细说明

#### ? 必填字段

| 字段 | 类型 | 说明 | 示例 | 验证规则 |
|------|------|------|------|---------|
| `moduleId` | `string` | **模块唯一标识符**<br>? 全局唯一，不能与其他模块重复<br>? 用于模块依赖、卸载等操作 | `"SystemManagement"` | ? 不能为空<br>? 推荐使用 PascalCase |
| `displayName` | `string` | **模块显示名称**<br>? 在 UI 中显示的名称 | `"系统管理"` | ? 不能为空 |
| `entryType` | `string` | **模块入口类的完全限定名称**<br>? 格式：`命名空间.类名`<br>? 必须实现 `IBusinessModule` 接口 | `"HawkBrain.Modules.SystemManagement.SystemManagementModule"` | ? 不能为空<br>? 必须能找到对应的类型 |
| `version` | `string` | **模块版本号**<br>? 遵循语义化版本规范 (SemVer) | `"1.0.0"` | ? 必须是有效的版本格式<br>? 格式：`主版本.次版本.修订号` |

---

#### ?? 推荐填写字段

| 字段 | 类型 | 说明 | 示例 | 默认值 |
|------|------|------|------|--------|
| `description` | `string` | **模块功能描述**<br>? 帮助用户理解模块用途 | `"提供用户、角色、权限管理功能"` | `""` |
| `author` | `string` | **模块作者/开发商**<br>? 便于识别模块来源 | `"杰睿思科技"` | `""` |
| `minShellVersion` | `string` | **最低 Shell 版本要求**<br>? 确保兼容性 | `"2.0.0"` | `""` (无限制) |

---

#### ?? 可选字段 - 依赖管理

| 字段 | 类型 | 说明 | 示例 | 默认值 |
|------|------|------|------|--------|
| `dependencies` | `string[]` | **模块依赖列表**<br>? 指定当前模块依赖的其他模块<br>? Shell 会确保依赖模块先加载<br>? ?? 注意：循环依赖会导致加载失败 | `["SystemManagement", "Dashboard"]` | `[]` (无依赖) |

**示例：依赖关系**
```json
// 报表模块依赖系统管理模块
{
  "moduleId": "Reports",
  "dependencies": ["SystemManagement"]
}
```

---

#### ?? 可选字段 - 许可证控制

| 字段 | 类型 | 说明 | 示例 | 默认值 |
|------|------|------|------|--------|
| `requiredLicenseTypes` | `string[]` | **所需许可证类型**<br>? 模块只在满足许可证要求时加载<br>? 可选值：`"Enterprise"`, `"Premium"`, `"Standard"` | `["Enterprise", "Premium"]` | `[]` (无限制) |

**?? 注意**：
- 如果同时在 `module.json` 和 `[ModuleLicenseRequirement]` 特性中声明，**优先使用特性值**（防止篡改）
- 空数组表示任何许可证都可以加载该模块

---

#### ?? 可选字段 - 特性需求

| 字段 | 类型 | 说明 | 示例 | 默认值 |
|------|------|------|------|--------|
| `requiredFeaturesAny` | `string[]` | **OR 逻辑特性需求**<br>? 满足其中**任意一个**特性即可加载 | `["DA", "EM"]` | `[]` |
| `requiredFeaturesAll` | `string[]` | **AND 逻辑特性需求**<br>? 必须**同时满足**所有特性才能加载 | `["PM"]` | `[]` |

**特性代码对照表**：

| 特性代码 | 特性名称 | 说明 |
|---------|---------|------|
| `DA` | Data Analysis | 数据分析 |
| `EM` | Equipment Management | 设备管理 |
| `LM` | Line Management | 产线管理 |
| `PM` | Production Management | 生产管理 |
| `AM` | Alarm Management | 报警管理 |

**示例：特性组合**
```json
// 场景 1：需要数据分析或设备管理特性（二选一）
{
  "requiredFeaturesAny": ["DA", "EM"]
}

// 场景 2：必须同时拥有生产管理和产线管理特性
{
  "requiredFeaturesAll": ["PM", "LM"]
}

// 场景 3：组合使用（必须有 PM，且至少有 DA 或 EM）
{
  "requiredFeaturesAll": ["PM"],
  "requiredFeaturesAny": ["DA", "EM"]
}
```

---

#### ?? 可选字段 - 加载行为

| 字段 | 类型 | 说明 | 示例 | 默认值 |
|------|------|------|------|--------|
| `loadMode` | `string` | **加载模式**<br>? `"Auto"`: 应用启动时自动加载<br>? `"OnDemand"`: 首次使用时加载 | `"OnDemand"` | `"Auto"` |
| `priority` | `int` | **加载优先级**<br>? 数字越小，优先级越高<br>? 影响模块初始化顺序 | `100` | `100` |

**推荐优先级设置**：
- `0-50`：核心基础模块（如系统管理）
- `50-100`：业务模块（如生产管理、设备管理）
- `100+`：辅助模块（如报表、看板）

---

#### ?? 可选字段 - 权限声明

| 字段 | 类型 | 说明 | 示例 | 默认值 |
|------|------|------|------|--------|
| `permissionsDeclared` | `string[]` | **模块声明的权限列表**<br>? 用于 Shell 注册到权限系统<br>? 格式：`模块名.功能.操作` | `["System.User.View", "System.User.Edit"]` | `[]` |

**权限命名规范**：
```
格式：{ModuleId}.{Feature}.{Action}

示例：
- "SystemManagement.User.View"      // 查看用户
- "SystemManagement.User.Edit"      // 编辑用户
- "SystemManagement.User.Delete"    // 删除用户
- "SystemManagement.Role.Assign"    // 分配角色
```

---

#### ?? 预留字段（当前版本未使用）

| 字段 | 类型 | 说明 | 未来用途 |
|------|------|------|---------|
| `isolation` | `string` | 程序集隔离模式 | 支持 AssemblyLoadContext 隔离 |
| `hash` | `string` | 模块文件哈希值 | 完整性校验 |
| `signature` | `string` | 数字签名 | 身份验证 |
| `defaultConfig` | `object` | 模块默认配置 | 配置管理 |

---

### 配置示例

#### 示例 1：基础模块（最小配置）

```json
{
  "moduleId": "MyModule",
  "displayName": "我的模块",
  "entryType": "MyCompany.Modules.MyModule.MyModule",
  "version": "1.0.0"
}
```

#### 示例 2：企业模块（完整配置）

```json
{
  "moduleId": "AdvancedAnalytics",
  "displayName": "高级数据分析",
  "entryType": "MyCompany.Modules.AdvancedAnalytics.AdvancedAnalyticsModule",
  "version": "2.1.3",
  "description": "提供高级统计分析和数据挖掘功能",
  "author": "我的公司数据团队",
  "minShellVersion": "2.0.0",
  "dependencies": ["SystemManagement", "Dashboard"],
  "requiredLicenseTypes": ["Enterprise"],
  "requiredFeaturesAll": ["DA", "PM"],
  "loadMode": "OnDemand",
  "priority": 80,
  "permissionsDeclared": [
    "AdvancedAnalytics.Report.View",
    "AdvancedAnalytics.Report.Export",
    "AdvancedAnalytics.DataMining.Execute"
  ]
}
```

#### 示例 3：开发中模块

```json
{
  "moduleId": "BetaFeature",
  "displayName": "Beta 功能模块",
  "entryType": "MyCompany.Modules.BetaFeature.BetaFeatureModule",
  "version": "0.1.0-beta",
  "description": "实验性功能，仅供开发测试",
  "author": "开发团队",
  "loadMode": "OnDemand"
}
```

**配套代码**：
```csharp
[ModuleDevelopmentMode]  // ? 标记为开发中模块
public class BetaFeatureModule : ModuleBase
{
    // ...
}
```

---

### 配置验证

Shell 在加载模块时会验证 `module.json`，以下是验证规则：

#### ? 通过验证

```json
{
  "moduleId": "MyModule",
  "displayName": "我的模块",
  "entryType": "MyCompany.Modules.MyModule.MyModule",
  "version": "1.0.0"
}
```

#### ? 验证失败示例

```json
// 错误 1：缺少必填字段
{
  "displayName": "我的模块",
  "entryType": "MyCompany.Modules.MyModule.MyModule"
  // ? 缺少 moduleId 和 version
}

// 错误 2：版本格式错误
{
  "moduleId": "MyModule",
  "displayName": "我的模块",
  "entryType": "MyCompany.Modules.MyModule.MyModule",
  "version": "1.0"  // ? 应为 "1.0.0"
}

// 错误 3：entryType 无法找到
{
  "moduleId": "MyModule",
  "displayName": "我的模块",
  "entryType": "WrongNamespace.MyModule",  // ? 类型不存在
  "version": "1.0.0"
}
```

**查看验证日志**：
```
[RuntimeModuleManager] 模块清单验证失败 (MyModule): ModuleId 不能为空, Version 格式无效: 1.0
```

---

### 常见问题

#### Q1: `module.json` 必须放在哪里？

**A**: 必须与模块 DLL 在同一目录

```
bin/Modules/MyModule/
├── MyModule.dll           ← 模块程序集
├── module.json            ← 必须在这里
└── (其他依赖文件)
```

#### Q2: 如果 `module.json` 验证失败会怎样？

**A**: 模块将无法加载，Shell 会：
1. 在日志中记录详细错误
2. 跳过该模块
3. 继续加载其他模块

#### Q3: 可以在运行时修改 `module.json` 吗？

**A**: 
- ? 可以修改（文件格式允许）
- ?? 需要重启应用才能生效
- ?? 许可证字段可能被 `[ModuleLicenseRequirement]` 特性覆盖

#### Q4: `moduleId` 和模块类名必须一致吗？

**A**: 
- ? 不必须一致
- ? 但推荐保持一致，便于维护

```json
// ? 推荐（一致）
{
  "moduleId": "SystemManagement",
  "entryType": "HawkBrain.Modules.SystemManagement.SystemManagementModule"
}

// ?? 允许但不推荐（不一致）
{
  "moduleId": "SysAdmin",
  "entryType": "HawkBrain.Modules.SystemManagement.SystemManagementModule"
}
```

#### Q5: 如何查看模块是否成功加载？

**A**: 查看启动日志

```
[RuntimeModuleManager] 模块 MyModule 已加入 ModuleCatalog (State=NotStarted)
[App] ? 模块 MyModule 初始化成功
```

---

### 配置模板

#### 复制使用的标准模板

```json
{
  "moduleId": "TODO_YourModuleId",
  "displayName": "TODO_显示名称",
  "entryType": "TODO_命名空间.TODO_类名",
  "version": "1.0.0",
  "description": "TODO_模块功能描述",
  "author": "TODO_作者/公司",
  "minShellVersion": "2.0.0",
  "dependencies": [],
  "requiredLicenseTypes": [],
  "requiredFeaturesAny": [],
  "requiredFeaturesAll": [],
  "loadMode": "Auto",
  "priority": 100,
  "permissionsDeclared": []
}
```

**使用步骤**：
1. 复制上述模板
2. 替换所有 `TODO_` 开头的占位符
3. 删除不需要的可选字段
4. 保存为 `module.json`

---

## 5. 生命周期钩子详解

### 5.1 RegisterTypes() - 注册类型

**调用时机**：模块首次加载时，在容器构建阶段

**用途**：向 DI 容器注册类型

**?? 限制**：
- ? **不能** Resolve 其他服务（容器尚未完全构建）
- ? **不能** 访问数据库或执行耗时操作
- ? **只能** 注册类型

**示例**：

```csharp
protected override void OnRegisterTypes(IContainerRegistry containerRegistry)
{
    // ? 正确：注册视图
    containerRegistry.RegisterForNavigation<UserManagementView, UserManagementViewModel>();
    
    // ? 正确：注册服务
    containerRegistry.RegisterSingleton<IUserService, UserService>();
    
    // ? 正确：注册对话框
    containerRegistry.RegisterDialog<UserEditDialog, UserEditDialogViewModel>();
    
    // ? 错误：不要在这里 Resolve
    // var service = containerRegistry.Resolve<IUserService>(); // 会抛异常！
}
```

---

### 5.2 OnInitialized() - 模块初始化

**调用时机**：所有模块的 `RegisterTypes` 完成后

**用途**：执行模块初始化逻辑

**? 可以做的事**：
- 从容器 Resolve 服务
- 订阅事件
- 启动后台任务
- 预加载数据
- 注册全局快捷键

**?? 注意事项**：
- 避免长时间阻塞（会延迟应用启动）
- 耗时操作请使用异步或后台线程

**示例**：

```csharp
protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    // ? 示例 1：订阅事件
    var eventAggregator = containerProvider.Resolve<IEventAggregator>();
    eventAggregator.GetEvent<UserLoggedInEvent>().Subscribe(OnUserLoggedIn);

    // ? 示例 2：启动后台服务
    var myService = containerProvider.Resolve<IMyBackgroundService>();
    Task.Run(() => myService.StartAsync());

    // ? 示例 3：注册全局热键
    var hotkeyManager = containerProvider.Resolve<IHotkeyManager>();
    hotkeyManager.Register("Ctrl+Shift+M", () => regionManager.RequestNavigate("MainRegion", "MyView"));

    // ? 示例 4：预加载缓存数据（异步）
    Task.Run(async () =>
    {
        var dataService = containerProvider.Resolve<IDataService>();
        await dataService.PreloadCacheAsync();
    });
}
```

---

### 5.3 GetMenuItems() - 获取菜单项

**调用时机**：模块初始化后，由 Shell 调用

**用途**：声明模块提供的菜单项

**示例**：

```csharp
public override IEnumerable<ModuleMenuItem> GetMenuItems()
{
    return new[]
    {
        new ModuleMenuItem
        {
            Name = "用户管理",
            NavigationKey = "UserManagementView",
            Icon = "AccountMultiple",         // MaterialDesign 图标名称
            Group = "系统管理",                // 菜单分组
            Order = 10,                       // 排序（数字越小越靠前）
            Description = "管理系统用户",
            SuggestedPermissionCode = "System.User.View"
        },
        new ModuleMenuItem
        {
            Name = "角色管理",
            NavigationKey = "RoleManagementView",
            Icon = "ShieldAccount",
            Group = "系统管理",
            Order = 20
        }
    };
}
```

---

### 5.4 OnUnload() - 模块卸载（可选）

**调用时机**：应用关闭或模块被动态卸载时

**用途**：清理资源

**?? 注意**：
- 异常不会阻止应用关闭
- 应快速执行，避免延迟关闭

**示例**：

```csharp
protected override void OnUnloadModule()
{
    // ? 取消事件订阅
    _eventAggregator?.GetEvent<UserLoggedInEvent>().Unsubscribe(_eventHandler);

    // ? 停止后台任务
    _cancellationTokenSource?.Cancel();
    _backgroundTask?.Wait(TimeSpan.FromSeconds(2));

    // ? 释放非托管资源
    _nativeHandle?.Dispose();

    // ? 清理缓存
    _cache?.Clear();
}
```

---

## 6. 常见场景

### 6.1 模块加载时立即执行初始化逻辑

**需求**：模块加载后立即连接硬件设备

```csharp
protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    var deviceManager = containerProvider.Resolve<IDeviceManager>();
    
    // 同步初始化（快速完成的操作）
    deviceManager.Initialize();

    // 异步初始化（耗时操作）
    Task.Run(async () =>
    {
        await deviceManager.ConnectDevicesAsync();
    });
}
```

---

### 6.2 订阅全局事件

**需求**：监听用户登录事件

```csharp
private IEventAggregator? _eventAggregator;
private SubscriptionToken? _loginEventToken;

protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    _eventAggregator = containerProvider.Resolve<IEventAggregator>();
    
    // 订阅事件
    _loginEventToken = _eventAggregator
        .GetEvent<UserLoggedInEvent>()
        .Subscribe(OnUserLoggedIn, ThreadOption.UIThread);
}

private void OnUserLoggedIn(UserLoggedInEventArgs args)
{
    // 处理登录事件
    Debug.WriteLine($"用户 {args.UserName} 已登录");
}

protected override void OnUnloadModule()
{
    // 取消订阅
    _loginEventToken?.Dispose();
}
```

---

### 6.3 启动后台服务

**需求**：启动数据同步服务

```csharp
private CancellationTokenSource? _cts;

protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    _cts = new CancellationTokenSource();
    var syncService = containerProvider.Resolve<IDataSyncService>();

    // 启动后台任务
    Task.Run(async () =>
    {
        while (!_cts.Token.IsCancellationRequested)
        {
            await syncService.SyncAsync(_cts.Token);
            await Task.Delay(TimeSpan.FromMinutes(5), _cts.Token);
        }
    }, _cts.Token);
}

protected override void OnUnloadModule()
{
    _cts?.Cancel();
    _cts?.Dispose();
}
```

---

### 6.4 预加载数据

**需求**：模块加载时预加载字典数据

```csharp
protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    var dictionaryService = containerProvider.Resolve<IDictionaryService>();

    // 异步预加载（不阻塞主线程）
    Task.Run(async () =>
    {
        try
        {
            await dictionaryService.PreloadAsync();
            _logger.Info("字典数据预加载完成");
        }
        catch (Exception ex)
        {
            _logger.Error("字典数据预加载失败", ex);
        }
    });
}
```

---

### 6.5 使用依赖注入

**需求**：模块需要使用主程序的共享服务

```csharp
public class MyModule : ModuleBase
{
    private readonly ILog _logger;
    private readonly IConfigService _configService;

    // ? 通过构造函数注入（Prism 会自动解析）
    public MyModule(ILog logger, IConfigService configService)
    {
        _logger = logger;
        _configService = configService;
    }

    protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
    {
        _logger.Info($"模块 {ModuleId} 初始化，API 地址: {_configService.Settings.ApiUrl}");
    }
}
```

---

### 6.6 注册 API 服务

**需求**：模块需要调用后端 API

```csharp
protected override void OnRegisterTypes(IContainerRegistry containerRegistry)
{
    // 注册 API 服务（自动处理 HttpClient 配置）
    containerRegistry.RegisterApiService<IUserApiService, UserApiService>();
    containerRegistry.RegisterApiService<IRoleApiService, RoleApiService>();
}
```

---

## 7. 最佳实践

### 7.1 ? 推荐做法

#### 1. 使用 ModuleBase 基类

```csharp
// ? 推荐
public class MyModule : ModuleBase { }

// ? 不推荐（需要手动实现大量代码）
public class MyModule : IBusinessModule { }
```

#### 2. 使用 module.json 管理元数据

```csharp
// ? 推荐：在 module.json 中定义
// ModuleBase 会自动读取

// ? 不推荐：硬编码
public override string ModuleId => "MyModule";
```

#### 3. 异步初始化耗时操作

```csharp
// ? 推荐
Task.Run(async () => await InitializeAsync());

// ? 不推荐（阻塞主线程）
InitializeAsync().Wait();
```

#### 4. 正确处理资源释放

```csharp
// ? 推荐
protected override void OnUnloadModule()
{
    _subscription?.Dispose();
    _cancellationTokenSource?.Cancel();
}

// ? 不推荐（未释放资源，导致内存泄漏）
```

---

### 7.2 ? 常见错误

#### 错误 1：在 RegisterTypes 中 Resolve 服务

```csharp
// ? 错误
protected override void OnRegisterTypes(IContainerRegistry containerRegistry)
{
    var logger = containerRegistry.Resolve<ILog>(); // 抛异常！
}

// ? 正确
protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    var logger = containerProvider.Resolve<ILog>();
}
```

#### 错误 2：阻塞 OnInitializeModule

```csharp
// ? 错误（延迟应用启动）
protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    Thread.Sleep(5000); // 阻塞 5 秒
}

// ? 正确
protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    Task.Run(() => Thread.Sleep(5000)); // 后台执行
}
```

#### 错误 3：未取消事件订阅

```csharp
// ? 错误（内存泄漏）
protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    _eventAggregator.GetEvent<MyEvent>().Subscribe(OnMyEvent);
    // 未保存 token，无法取消订阅
}

// ? 正确
private SubscriptionToken? _token;

protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    _token = _eventAggregator.GetEvent<MyEvent>().Subscribe(OnMyEvent);
}

protected override void OnUnloadModule()
{
    _token?.Dispose();
}
```

---

### 7.3 性能优化

#### 1. 延迟加载视图

```csharp
// 将 LoadMode 设置为 "OnDemand"
// module.json
{
  "loadMode": "OnDemand"
}
```

#### 2. 分批预加载数据

```csharp
protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    var dataService = containerProvider.Resolve<IDataService>();

    // 分批加载，避免一次性占用过多资源
    Task.Run(async () =>
    {
        await dataService.LoadCriticalDataAsync();  // 优先加载关键数据
        await Task.Delay(1000);
        await dataService.LoadSecondaryDataAsync(); // 延迟加载次要数据
    });
}
```

---

## 8. 故障排查

### 8.1 模块未加载

**症状**：模块菜单不显示，模块未初始化

**排查步骤**：

1. **检查 module.json 是否存在**
   ```
   bin/Modules/MyModule/module.json
   ```

2. **检查 module.json 格式是否正确**
   ```json
   {
     "moduleId": "MyModule",
     "entryType": "MyCompany.Modules.MyModule.MyModule"
   }
   ```

3. **检查许可证是否满足**
   ```json
   {
     "requiredLicenseTypes": ["Enterprise", "Premium"]
   }
   ```

4. **查看日志**
   ```
   [RuntimeModuleManager] 模块 MyModule 因许可证不满足被跳过
   ```

---

### 8.2 导航失败

**症状**：点击菜单无反应，日志显示 `NullReferenceException`

**原因**：视图未注册到容器

**解决方案**：

```csharp
protected override void OnRegisterTypes(IContainerRegistry containerRegistry)
{
    // ? 确保注册了视图
    containerRegistry.RegisterForNavigation<MyView, MyViewModel>("MyView");
}

public override IEnumerable<ModuleMenuItem> GetMenuItems()
{
    return new[]
    {
        new ModuleMenuItem
        {
            NavigationKey = "MyView" // ? 与注册名称一致
        }
    };
}
```

---

### 8.3 服务无法解析

**症状**：`DryIocException: Unable to resolve XXX`

**原因**：服务未注册

**解决方案**：

```csharp
protected override void OnRegisterTypes(IContainerRegistry containerRegistry)
{
    // ? 确保注册了服务
    containerRegistry.RegisterSingleton<IMyService, MyService>();
}
```

---

### 8.4 模块初始化失败

**症状**：日志显示 `模块 XXX 初始化失败`

**排查步骤**：

1. 查看详细错误日志
2. 检查 `OnInitializeModule` 中是否有未处理的异常
3. 使用 try-catch 包裹可能失败的代码

```csharp
protected override void OnInitializeModule(IContainerProvider containerProvider, IRegionManager regionManager)
{
    try
    {
        // 可能失败的初始化逻辑
        var service = containerProvider.Resolve<IMyService>();
        service.Initialize();
    }
    catch (Exception ex)
    {
        _logger.Error("模块初始化失败", ex);
        // 不要重新抛出异常，允许应用继续运行
    }
}
```

---

## 9. 附录

### 9.1 相关接口定义

#### IModule (Prism)

```csharp
public interface IModule
{
    void RegisterTypes(IContainerRegistry containerRegistry);
    void OnInitialized(IContainerProvider containerProvider);
}
```

#### IBusinessModule (HawkBrain)

```csharp
public interface IBusinessModule : IModule
{
    string ModuleId { get; }
    string DisplayName { get; }
    int Priority { get; }
    IEnumerable<string> Dependencies { get; }
    IEnumerable<ModuleMenuItem> GetMenuItems();
    void OnUnload();
}
```

---

### 9.2 事件列表

| 事件名称 | 说明 | 参数 |
|---------|------|------|
| `ModuleLifecycleEvent` | 模块生命周期事件 | `ModuleLifecycleEventArgs` |
| `ModuleMenusRegisteredEvent` | 模块菜单注册事件 | `ModuleMenusRegisteredEventArgs` |
| `LicenseChangedEvent` | 许可证变更事件 | `LicenseChangedEventArgs` |

---

### 9.3 开发模式

#### 标记模块为开发中

```csharp
[ModuleDevelopmentMode]
public class MyModule : ModuleBase
{
    // ...
}
```

#### 启用开发模式

```sh
# 方式 1：命令行参数
HawkBrain.Shell.exe --dev-mode

# 方式 2：环境变量
set HAWKBRAIN_DEV_MODE=true
HawkBrain.Shell.exe
```

**效果**：
- 开发模式下，仅加载标记为 `[ModuleDevelopmentMode]` 的模块菜单
- 生产模式下，依赖后端菜单系统

---

### 9.4 完整示例模块

参考项目中的示例模块：
- `HawkBrain.Modules.SystemManagement` - 系统管理模块
- `HawkBrain.Modules.Demo` - 演示模块

---

## 10. 系统菜单扩展 ??

从 HawkBrain 2.0 开始，第三方模块可以向主程序的系统菜单（顶部右侧 `...` 按钮）添加自定义菜单项。

### 10.1 快速开始

在模块初始化时注册菜单项：

```csharp
using HawkBrain.Core.Infrastructure.Wpf.ModuleBases;
using HawkBrain.Core.Abstractions.Models.SystemMenu;
using Prism.Commands;

public class MyModule : ModuleBase
{
    protected override void OnInitializeModule(
        IContainerProvider containerProvider, 
        IRegionManager regionManager)
    {
        // 注册单个菜单项
        this.RegisterSystemMenuItem(containerProvider, new SystemMenuItem
        {
            Id = "MyModule.CustomAction",
            Header = "我的自定义功能",
            Icon = "Star",
            Command = new DelegateCommand(OnCustomAction),
            Group = "Custom",
            Order = 100
        });
    }

    private void OnCustomAction()
    {
        // 菜单项点击后的逻辑
        MessageBox.Show("自定义功能被触发！");
    }
}
```

### 10.2 SystemMenuItem 属性说明

| 属性 | 类型 | 必填 | 说明 |
|------|------|------|------|
| **Id** | `string` | ? | 唯一标识符（用于移除菜单项） |
| **Header** | `string` | ? | 显示文本 |
| **Icon** | `string` | ? | Material Design 图标名（如 "Star", "Settings"） |
| **Command** | `ICommand` | ? | 绑定命令 |
| **Group** | `string` | ? | 分组标识（用于分隔线） |
| **Order** | `int` | ? | 同组内排序权重（升序） |
| **InputGestureText** | `string` | ? | 快捷键提示（如 "Ctrl+Alt+M"） |
| **IsVisible** | `bool` | ? | 可见性（默认 true） |
| **IsEnabled** | `bool` | ? | 启用状态（默认 true） |
| **Foreground** | `string` | ? | 前景色（如 "#FF0000" 或 "Red"） |
| **Children** | `ObservableCollection` | ? | 子菜单项集合 |
| **IsSeparator** | `bool` | ? | 是否为分隔线 |

### 10.3 高级功能

#### 子菜单

```csharp
this.RegisterSystemMenuItem(containerProvider, new SystemMenuItem
{
    Id = "MyModule.ParentMenu",
    Header = "高级功能",
    Icon = "Cog",
    Children = new ObservableCollection<SystemMenuItem>
    {
        new SystemMenuItem
        {
            Id = "MyModule.Child1",
            Header = "子功能 1",
            Command = new DelegateCommand(() => { /* ... */ })
        },
        new SystemMenuItem
        {
            Id = "MyModule.Child2",
            Header = "子功能 2",
            Command = new DelegateCommand(() => { /* ... */ })
        }
    }
});
```

#### 分隔线

```csharp
this.RegisterSystemMenuItem(containerProvider, new SystemMenuItem
{
    Id = "MyModule.Separator",
    IsSeparator = true,
    Group = "Custom",
    Order = 999
});
```

#### 批量注册

```csharp
this.RegisterSystemMenuItems(containerProvider, new[]
{
    new SystemMenuItem { /* ... */ },
    new SystemMenuItem { /* ... */ },
    // ...
});
```

### 10.4 分组规则

系统内置分组（推荐遵循）：

| Group | 描述 | 内置菜单项示例 |
|-------|------|----------------|
| **User** | 用户操作 | 退出登录 |
| **Module** | 模块管理 | 模块管理 |
| **Tool** | 系统工具 | 打开日志、日志查看器 |
| **View** | 视图控制 | 全屏、屏幕录制 |
| **Help** | 帮助与关于 | 检查更新、许可证管理、关于 |
| **Custom** | 自定义扩展 | 第三方模块菜单（默认） |

> **提示**：使用 `Order` 属性控制同组内菜单项的顺序（升序排列）。

### 10.5 异常处理

系统自动隔离第三方菜单的异常，确保不会影响内置菜单：

- 命令执行异常：捕获后显示通知，记录日志
- 注册失败：触发 `MenuLoadFailed` 事件，显示错误提示
- 模块卸载：自动清理该模块注册的所有菜单项

### 10.6 Material Design 图标

支持的图标名称参考：[Material Design Icons](https://materialdesignicons.com/)

常用图标示例：
- `Star`、`Settings`、`Cog`、`Database`、`ChartLine`
- `FileDocument`、`Package`、`Download`、`Upload`
- `InformationOutline`、`HelpCircleOutline`、`AlertCircleOutline`

### 10.7 完整示例

```csharp
public class MyModule : ModuleBase
{
    protected override void OnInitializeModule(
        IContainerProvider containerProvider, 
        IRegionManager regionManager)
    {
        // 注册多个菜单项
        this.RegisterSystemMenuItems(containerProvider, new[]
        {
            // 主功能
            new SystemMenuItem
            {
                Id = "MyModule.MainFeature",
                Header = "我的主要功能",
                Icon = "Star",
                Command = new DelegateCommand(OnMainFeature),
                Group = "Custom",
                Order = 10,
                InputGestureText = "Ctrl+Alt+M"
            },

            // 设置页面
            new SystemMenuItem
            {
                Id = "MyModule.Settings",
                Header = "模块设置",
                Icon = "Cog",
                Command = new DelegateCommand(OpenSettings),
                Group = "Custom",
                Order = 20
            },

            // 分隔线
            new SystemMenuItem
            {
                Id = "MyModule.Sep",
                IsSeparator = true,
                Group = "Custom",
                Order = 99
            },

            // 危险操作（红色前景）
            new SystemMenuItem
            {
                Id = "MyModule.ResetData",
                Header = "重置数据",
                Icon = "DatabaseRemove",
                Command = new DelegateCommand(ResetData),
                Group = "Custom",
                Order = 100,
                Foreground = "#F44336"
            }
        });
    }

    // 模块卸载时自动清理菜单项（由框架自动处理）
    protected override void OnUnloadModule()
    {
        // 无需手动清理菜单，框架会自动调用 UnregisterSystemMenuItems
    }
}
```

### 10.8 最佳实践

1. **唯一 ID**：使用模块名作为前缀，避免冲突（如 `MyModule.Action`）
2. **适度使用**：不要添加过多菜单项，避免菜单臃肿
3. **清晰命名**：使用简洁明确的 Header 文本
4. **异常处理**：在 Command 中妥善处理异常
5. **权限控制**：根据用户权限动态设置 `IsVisible` 和 `IsEnabled`
6. **国际化**：Header 文本支持多语言时，使用资源文件

### 10.9 故障排查

**菜单未显示？**
1. 检查 `Id` 是否唯一
2. 检查 `IsVisible` 是否为 `true`
3. 查看日志文件中的 `[SystemMenuService]` 相关错误
4. 确认模块已正确初始化

**命令不执行？**
1. 检查 `Command` 的 `CanExecute` 返回值
2. 检查 `IsEnabled` 是否为 `true`
3. 查看日志中是否有命令执行异常

---

## 11. 联系与支持

遇到问题？

1. 查看日志：`Logs/` 目录
2. 参考源码：`src/Core/HawkBrain.Core.Infrastructure.Wpf/ModuleBases/ModuleBase.cs`
3. 联系团队：JRS

---

**文档版本**：v1.1.0  
**最后更新**：2026-01-28
**适用 Shell 版本**：>= 2.0.0
