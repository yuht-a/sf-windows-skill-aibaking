# 食方AI社餐/烘焙插件 SDK

[![C#](https://img.shields.io/badge/C%23-WebSocket-brightgreen)](demos/csharp/SFWebSocketClient.cs)
[![JavaScript](https://img.shields.io/badge/JavaScript-WebSocket-yellow)](demos/javascript/shifang_ws_client.js)

食方AI社餐/烘焙插件 SDK —— 帮助收银软件快速接入AI菜品识别。

## 快速开始

```csharp
var client = new SFWebSocketClient("ws://127.0.0.1:6588");

client.OnConnected += () => {
    client.AddDish(allDishes);  // 连接成功后立即同步菜品
};

client.OnMessageReceived += (msg) => {
    var resp = JsonConvert.DeserializeObject<WSResponse>(msg);
    if (resp.cmd == 200) {
        // 处理识别结果：临时菜用插件price，普通菜用自己price
    }
};

client.Start();
```

## 文档

| 文档 | 链接 |
|------|------|
| 主文档 | [SKILL.md](SKILL.md) |
| 原理篇 | [guides/getting-started.md](guides/getting-started.md) |
| 注意点 | [guides/important-notes.md](guides/important-notes.md) |
| API参考 | [references/api-reference.md](references/api-reference.md) |
| 检查清单 | [guides/checklist.md](guides/checklist.md) |
| FAQ | [references/faq.md](references/faq.md) |

## Demo 代码

| 语言 | 文件 |
|------|------|
| C# | [demos/csharp/SFWebSocketClient.cs](demos/csharp/SFWebSocketClient.cs) |
| JavaScript | [demos/javascript/shifang_ws_client.js](demos/javascript/shifang_ws_client.js) |

## 通信方式

| 方式 | 地址 | 说明 |
|------|------|------|
| WebSocket（推荐） | `ws://127.0.0.1:6588` | 支持识别结果推送 |
| HTTP | `http://127.0.0.1:6567` | 仅测试/简单对接 |
