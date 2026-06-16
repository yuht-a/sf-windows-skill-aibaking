# 常见问题

### Q: WebSocket连接不上？

1. 确认AI社餐插件已启动
2. 确认端口6588未被其他程序占用
3. 确认插件设置中已勾选"收银软件已对接" → "窗口"
4. 设置后需要重启插件
5. 检查防火墙是否阻止了6588端口

### Q: 识别结果推送不到收银软件？

1. 确认使用WebSocket方式（HTTP方式无法推送）
2. 确认WebSocket连接正常（检查OnConnected回调）
3. 确认已通过cmd=100同步了菜品
4. 确认收银员在插件中点击了确认按钮

### Q: 临时菜怎么处理？

1. 在插件菜品管理中，将价格为0的菜品"设置为临时菜"
2. 识别"未知"菜品时，在插件中创建临时菜并设置价格
3. 收到cmd=200时，临时菜用插件的price，普通菜用收银软件的price
4. 临时菜的code是固定的，收银软件需要记住这个code

### Q: 支付时插件还在识别怎么办？

支付时隐藏插件：
```csharp
webSocketClient.setPluginVisible(false);
```
支付完成后重新显示：
```csharp
webSocketClient.setPluginVisible(true);
```

也可以用cmd=230暂停/恢复识别：
```javascript
shifang_ws_client.setRecognizeState({ state: 0 }); // 暂停
shifang_ws_client.setRecognizeState({ state: 1 }); // 恢复
```

### Q: 插件位置不对？

使用cmd=302设置插件位置和大小：
```csharp
webSocketClient.setPluginGeometry(100, 100, 800, 600);
```
只需设置一次，插件会记住位置。

### Q: 子窗口嵌入后插件不显示？

1. 确认插件设置中勾选了"设置为收银软件的子窗口"
2. 确认通过cmd=1获取了正确的窗口句柄
3. 确认SetParent的参数正确
4. 设置后需要重启插件

### Q: 如何切换场景模型？

```javascript
// 先查询可用模型
shifang_ws_client.getPluginInfo();

// 切换模型
shifang_ws_client.setParam({ modelType: "bread" });
```

可用模型：bowl（小碗菜）、breakfast（早餐）、dividedPlate（分格餐盘）、bread（烘焙）

### Q: 菜品同步后插件中没有菜品？

1. 确认菜品数据格式正确（name和code必填）
2. 确认cmd=100的响应中code为"00000"
3. 确认不是多次调用导致覆盖（cmd=100是全量覆盖）
4. 检查priceUnit是否正确（yuan/jiao/fen）

### Q: 重连后识别不正常？

重连成功后**必须重新同步菜品**：
```csharp
webSocketClient.OnConnected += () => {
    webSocketClient.AddDish(allDishes); // 重新同步
};
```

### Q: Win7下WebSocket连接失败？

C# Demo使用WebSocket4Net库（支持Win7），不要使用System.Net.WebSockets：
```csharp
using WebSocket4Net;
var ws = new WebSocket("ws://127.0.0.1:6588");
```

### Q: 如何开启视频流推送？

```javascript
shifang_ws_client.setParam({
    pushCameraStreamEnable: true,
    pushRecognizationResultEnable: true
});
```

开启后，插件会通过WebSocket推送视频帧（Blob）和识别结果明细（cmd=201）。

### Q: 收银软件退出时需要做什么？

1. 关闭WebSocket连接
2. 子窗口嵌入模式：发送cmd=2让插件退出
3. 悬浮模式：无需特殊处理，插件独立运行
