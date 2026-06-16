# 第二篇：注意点

## 2.1 自动重连（⚠️ 必须实现）

WebSocket连接可能因插件重启等原因断开，**必须实现自动重连**：

```csharp
// C# 自动重连
private void AttemptReconnect()
{
    if (_isRunning)
    {
        Thread.Sleep(_reconnectDelay); // 默认5秒
        Connect();
    }
}
```

```javascript
// JavaScript 自动重连
socket.addEventListener('close', (event) => {
    setTimeout(initWebSocket, mReconnectInterval); // 默认5秒
});
```

**关键点：**
- 重连间隔建议5秒
- 重连成功后必须重新 `AddDish()` 同步菜品
- 重连期间不应阻塞收银主流程

---

## 2.2 临时菜处理（⚠️ 核心逻辑）

收到 cmd=200 识别结果时，**必须区分临时菜和普通菜**：

| 类型 | 判断条件 | 价格来源 | 处理 |
|------|----------|----------|------|
| 临时菜 | `code === "临时菜code"` | 插件的price | 用插件价格加入购物车 |
| 普通菜 | 其他code | 收银软件自己的price | 用自己价格加入购物车 |

**临时菜code是什么？**
- 在插件菜品管理中，将价格为0的菜品"设置为临时菜"
- 插件会记住这个code，识别到临时菜时推送此code
- 收银软件需要知道这个code，用于判断

---

## 2.3 插件显隐时机

```
收银流程：
  显示插件 → 收银员放菜品 → AI识别 → 点击确认 → 加入购物车
  → 支付时隐藏插件 → 支付完成 → 显示插件 → 循环
```

**为什么支付时要隐藏？**
- 避免识别结果干扰支付流程
- 支付完成后需要重新显示，继续下一单

```csharp
// 支付时
webSocketClient.setPluginVisible(false);

// 支付完成后
webSocketClient.setPluginVisible(true);
```

---

## 2.4 菜品同步最佳实践

### 何时同步菜品？

| 时机 | 说明 |
|------|------|
| WebSocket连接成功后 | **必须**立即同步 |
| 重连成功后 | **必须**重新同步 |
| 菜品数据变更时 | 增量或全量同步 |
| 收到 cmd=101 时 | 插件主动请求同步 |

### 全量 vs 增量

cmd=100 是**全量覆盖**，每次调用会替换插件中的所有菜品数据。

```csharp
// 全量同步示例
List<Dish> allDishes = GetAllDishesFromDB();
webSocketClient.AddDish(allDishes);
```

**建议：** 菜品数据量不大时，每次变更都全量同步；数据量大时，可结合 cmd=110/120 做增量操作。

---

## 2.5 插件位置设置（cmd=302）

```csharp
// 设置一次即可，插件会记住位置
webSocketClient.setPluginGeometry(100, 100, 800, 600);
```

**注意：**
- 只需设置一次，插件会记住位置
- x, y 是屏幕坐标（左上角）
- w, h 是窗口宽高
- 建议在首次显示插件时设置

---

## 2.6 子窗口嵌入注意事项

### 获取窗口句柄

```csharp
// 发送 cmd=1 获取窗口句柄
// 响应中 data.CashierDialog 是十进制的窗口句柄（字符串）
```

**注意：** 句柄是十进制字符串，不同语言可能以16进制使用，需要转换。

### SetParent嵌入

```csharp
// C# 嵌入示例
IntPtr pluginHandle = new IntPtr(long.Parse(handleString));
SetParent(pluginHandle, myWindowHandle);
```

### 退出时清理

收银软件退出时，**必须发送 cmd=2 让插件退出**：

```csharp
// 收银软件退出时
webSocketClient.Send("{\"cmd\":2}");
```

---

## 2.7 场景模型切换

插件支持多种场景模型，通过 cmd=12 切换：

```csharp
// 切换到烘焙模型
setParam(new { modelType = "bread" });

// 切换到小碗菜模型
setParam(new { modelType = "bowl" });
```

**可用模型类型：**
- `bowl` — 小碗菜（默认）
- `breakfast` — 早餐
- `dividedPlate` — 分格餐盘
- `bread` — 烘焙

先通过 cmd=11 查询 `avaliableModelTypes` 确认当前授权支持哪些模型。

---

## 2.8 识别状态控制（cmd=230）

可以暂停/恢复插件的识别功能：

```javascript
// 暂停识别
shifang_ws_client.setRecognizeState({ state: 0 });

// 恢复识别
shifang_ws_client.setRecognizeState({ state: 1 });
```

**使用场景：** 支付时暂停识别，避免干扰。

---

## 2.9 高级接口 — 视频流推送

通过 cmd=12 开启视频流推送：

```javascript
shifang_ws_client.setParam({
    pushCameraStreamEnable: true,      // 推送视频流
    pushRecognizationResultEnable: true, // 推送识别结果
    modelType: "bowl"                   // 场景模型
});
```

开启后，插件会通过WebSocket推送视频帧（Blob数据）和识别结果明细（cmd=201）。

---

## 2.10 Win7 兼容性

C# Demo 使用 `WebSocket4Net` 而非原生 `System.Net.WebSockets`，因为原生WebSocket不支持Win7：

```csharp
// 使用 WebSocket4Net（支持Win7）
using WebSocket4Net;
webSocket4Net = new WebSocket(_serverUri);
```

如果有更好的WebSocket库，也可以替换。

---

## 2.11 插件设置中必须勾选对应选项

| 对接模式 | 插件设置路径 |
|----------|-------------|
| 悬浮模式 | 设置 → 收银软件已对接 → 勾选"窗口" |
| 子窗口嵌入 | 设置 → 子窗口方式对接 → 勾选"设置为收银软件的子窗口" |

**设置后需要重启插件才能生效！**
