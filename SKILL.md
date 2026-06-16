---
name: "sf-ai-baking-plugin-sdk"
description: "食方AI社餐/烘焙插件SDK对接技能。当收银软件开发者需要接入食方AI社餐插件（含烘焙场景）、了解WebSocket/HTTP API接口、同步菜品数据、接收识别结果、处理临时菜、管理插件显隐与位置、子窗口嵌入、场景模型切换、视频流推送时调用此技能。覆盖C#和JavaScript两种对接方式的完整Demo。"
---

# 食方AI社餐/烘焙插件 SDK 对接指南

> **快速导航：** [原理篇](guides/getting-started.md) | [注意点](guides/important-notes.md) | [API参考](references/api-reference.md) | [C# Demo](demos/csharp/SFWebSocketClient.cs) | [JS Demo](demos/javascript/shifang_ws_client.js) | [检查清单](guides/checklist.md) | [FAQ](references/faq.md)

## 概述

食方AI社餐/烘焙插件通过AI摄像头自动识别菜品（含烘焙、小碗菜、早餐、分格餐盘、餐具识别等场景），收银员点击确认后，插件将识别结果推送给收银软件。收银软件通过 **WebSocket（推荐）** 或 HTTP 与插件通信。

## 快速开始（3分钟）

```
1. 连接 ws://127.0.0.1:6588
2. 启动时 AddDish(全部菜品) → cmd=100 → 插件就能识别了
3. 监听 cmd=200 → 处理临时菜(用插件price)/普通菜(用自己price)加到购物车
4. 支付时 setPluginVisible(false) / 支付完 setPluginVisible(true) → 循环
```

## 两种对接方式

| | WebSocket（推荐） | HTTP |
|---|---|---|
| **地址** | `ws://127.0.0.1:6588` | `http://127.0.0.1:6567` |
| **接收识别结果** | ✅ cmd=200 主动推送 | ❌ 需主动请求 |
| **菜品同步** | ✅ cmd=100 | ✅ POST /api/v1/products |
| **插件显隐** | ✅ cmd=300/302 | ✅ /api/v1/ui/show|hide |
| **适用场景** | 正式使用 | 仅测试/简单对接 |

## 两种嵌入效果

| | 悬浮模式 | 子窗口嵌入模式 |
|---|---|---|
| **原理** | 插件独立窗口悬浮 | setParent嵌入收银软件 |
| **插件设置** | 勾选"窗口" | 勾选"设置为收银软件的子窗口" |
| **所需cmd** | 100, 200, 300, 302 | 1, 2, 100, 200 |
| **适用场景** | 快速对接 | 深度集成 |

## 命令一览

| cmd | 功能 | 方向 | 模式 |
|-----|------|------|------|
| 1 | 获取插件窗口句柄 | → 插件 | 子窗口嵌入 |
| 2 | 控制插件退出 | → 插件 | 子窗口嵌入 |
| 11 | 查询插件信息/参数 | → 插件 | 高级 |
| 12 | 设置插件参数 | → 插件 | 高级 |
| 100 | 全量覆盖更新菜品 | → 插件 | 通用 |
| 101 | 插件请求同步菜品 | ← 插件 | 通用 |
| 110 | 查询单个菜品 | → 插件 | 通用 |
| 111 | 查询所有菜品 | → 插件 | 通用 |
| 120 | 删除单个菜品 | → 插件 | 通用 |
| 121 | 删除所有菜品 | → 插件 | 通用 |
| 200 | **识别结果推送** | ← 插件 | 通用 |
| 201 | 识别结果明细推送 | ← 插件 | 高级 |
| 202 | 重新识别 | → 插件 | 通用 |
| 210 | 学习单个菜 | → 插件 | 高级 |
| 211 | 强化学习/反馈 | → 插件 | 高级 |
| 220 | 识别碗内菜品个数 | → 插件 | 高级 |
| 230 | 控制识别状态 | → 插件 | 高级 |
| 300 | 显示/隐藏插件 | → 插件 | 通用 |
| 301 | 显示子窗口(设置/菜品管理) | → 插件 | 高级 |
| 302 | 设置插件位置和大小 | → 插件 | 通用 |

## 错误码

| code | 含义 |
|------|------|
| `"00000"` | 成功 |
| `"00001"` | 失败 |
| `"00400"` | 未找到 |

## 对接检查清单（核心）

- [ ] WebSocket连接 `ws://127.0.0.1:6588` 成功
- [ ] OnConnected 后立即 AddDish(全部菜品)
- [ ] cmd=200 中正确区分临时菜（用插件price）vs 普通菜（用自己price）
- [ ] 实现了自动重连（断线后5秒重连）
- [ ] 重连成功后重新 AddDish()
- [ ] 支付时 setPluginVisible(false) / 支付完 setPluginVisible(true)
- [ ] 插件设置中勾选了"收银软件已对接" → "窗口"

## 详细文档

| 文档 | 内容 |
|------|------|
| [原理篇](guides/getting-started.md) | 两种嵌入效果、完整流程图、临时菜方案 |
| [注意点](guides/important-notes.md) | 自动重连、临时菜、显隐时机、同步最佳实践、场景模型 |
| [API参考](references/api-reference.md) | 全部20个cmd的请求/响应格式 |
| [检查清单](guides/checklist.md) | 30+项逐条检查 |
| [FAQ](references/faq.md) | 常见问题及解答 |

## Demo 代码

| 语言 | 文件 | 特点 |
|------|------|------|
| C# | [SFWebSocketClient.cs](demos/csharp/SFWebSocketClient.cs) | 完整类、自动重连、7+业务接口 |
| JavaScript | [shifang_ws_client.js](demos/javascript/shifang_ws_client.js) | 完整类、自动重连、浏览器端 |
