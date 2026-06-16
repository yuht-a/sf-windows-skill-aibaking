# 食方AI社餐/烘焙插件 API 接口参考

## 通用格式

### WebSocket 请求

```json
{"cmd": int, "data": ...}
```

### WebSocket 响应

```json
{"cmd": int, "code": "00000", "message": "success", "data": ...}
```

### 错误码

| code | 含义 |
|------|------|
| `"00000"` | 成功 |
| `"00001"` | 失败 |
| `"00400"` | 未找到 |

---

## cmd=1 — 获取插件窗口句柄（子窗口嵌入模式）

**请求：**
```json
{"cmd": 1}
```

**响应：**
```json
{
  "cmd": 1,
  "code": "00000",
  "message": "success",
  "data": {
    "CashierDialog": "1234567"
  }
}
```

| 字段 | 说明 |
|------|------|
| `CashierDialog` | 插件主窗口句柄（十进制字符串） |

**使用：** 通过 `SetParent` API 将此句柄嵌入收银软件窗口。

---

## cmd=2 — 控制插件退出（子窗口嵌入模式）

**请求：**
```json
{"cmd": 2}
```

**响应：**
```json
{"cmd": 2, "code": "00000", "message": "success"}
```

---

## cmd=11 — 查询插件信息/参数

**请求：**
```json
{"cmd": 11}
```

**响应：**
```json
{
  "cmd": 11,
  "code": "00000",
  "data": {
    "modelType": "bowl",
    "avaliableModelTypes": ["bowl", "breakfast", "dividedPlate", "bread"],
    "pushCameraStreamEnable": false,
    "pushRecognizationResultEnable": false,
    "version": "1.4.0"
  }
}
```

| 字段 | 类型 | 说明 |
|------|------|------|
| `modelType` | string | 当前场景模型 |
| `avaliableModelTypes` | string[] | 可用场景模型列表 |
| `pushCameraStreamEnable` | bool | 是否推送视频流 |
| `pushRecognizationResultEnable` | bool | 是否推送识别结果明细 |
| `version` | string | 插件版本号 |

---

## cmd=12 — 设置插件参数

**请求：**
```json
{
  "cmd": 12,
  "data": {
    "modelType": "bread",
    "pushCameraStreamEnable": true,
    "pushRecognizationResultEnable": true
  }
}
```

| 参数 | 类型 | 说明 |
|------|------|------|
| `modelType` | string | 场景模型：bowl/breakfast/dividedPlate/bread |
| `pushCameraStreamEnable` | bool | 是否推送视频流 |
| `pushRecognizationResultEnable` | bool | 是否推送识别结果明细(cmd=201) |

**响应：**
```json
{"cmd": 12, "code": "00000", "message": "success"}
```

---

## cmd=100 — 全量覆盖更新菜品（⭐核心）

**请求：**
```json
{
  "cmd": 100,
  "data": [
    {
      "name": "西红柿炒鸡蛋",
      "code": "10010",
      "price": 10,
      "type": "现炒",
      "priceUnit": "yuan"
    },
    {
      "name": "宫保鸡丁",
      "code": "10020",
      "price": 15,
      "type": "现炒",
      "priceUnit": "yuan"
    }
  ]
}
```

| 字段 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `name` | string | ✅ | 菜品名称 |
| `code` | string | ✅ | 菜品编码 |
| `price` | number | ❌ | 价格（默认0） |
| `type` | string | ❌ | 分组（荤菜/素菜/酒水等） |
| `priceUnit` | string | ❌ | 价格单位：yuan/jiao/fen（默认yuan） |

**响应：**
```json
{"cmd": 100, "code": "00000", "message": "success"}
```

**注意：** 每次调用会**全量覆盖**插件中的菜品数据。

---

## cmd=101 — 插件请求同步菜品

**方向：** 插件 → 收银软件

**请求（插件发出）：**
```json
{"cmd": 101}
```

**处理：** 收银软件收到后，应使用 cmd=100 向插件推送菜品数据。

---

## cmd=110 — 查询单个菜品

**请求：**
```json
{"cmd": 110, "data": "10010"}
```

| 参数 | 类型 | 说明 |
|------|------|------|
| `data` | string | 菜品编码 |

**响应：**
```json
{
  "cmd": 110,
  "code": "00000",
  "data": {
    "name": "西红柿炒鸡蛋",
    "code": "10010",
    "price": 10,
    "type": "现炒"
  }
}
```

---

## cmd=111 — 查询所有菜品

**请求：**
```json
{"cmd": 111}
```

**响应：**
```json
{
  "cmd": 111,
  "code": "00000",
  "data": [
    {"name": "西红柿炒鸡蛋", "code": "10010", "price": 10, "type": "现炒"},
    {"name": "宫保鸡丁", "code": "10020", "price": 15, "type": "现炒"}
  ]
}
```

---

## cmd=120 — 删除单个菜品

**请求：**
```json
{"cmd": 120, "data": "10010"}
```

| 参数 | 类型 | 说明 |
|------|------|------|
| `data` | string | 菜品编码 |

**响应：**
```json
{"cmd": 120, "code": "00000", "message": "success"}
```

---

## cmd=121 — 删除所有菜品

**请求：**
```json
{"cmd": 121}
```

**响应：**
```json
{"cmd": 121, "code": "00000", "message": "success"}
```

---

## cmd=200 — 识别结果推送（⭐核心）

**方向：** 插件 → 收银软件

**推送：**
```json
{
  "cmd": 200,
  "code": "00000",
  "data": [
    {
      "name": "西红柿炒鸡蛋",
      "code": "10010",
      "price": 10,
      "type": "现炒",
      "confidence": 0.95
    },
    {
      "name": "宫保鸡丁",
      "code": "10020",
      "price": 15,
      "type": "现炒",
      "confidence": 0.03
    }
  ]
}
```

| 字段 | 类型 | 说明 |
|------|------|------|
| `name` | string | 菜品名称 |
| `code` | string | 菜品编码 |
| `price` | number | 菜品价格（临时菜用此价格） |
| `type` | string | 菜品分组 |
| `confidence` | number | 置信度 |

**处理逻辑：**
```
收到 cmd=200 →
  ├── 临时菜（code === "临时菜code"）→ 用 price 加入购物车
  └── 普通菜 → 用收银软件自己的 price 加入购物车
```

---

## cmd=201 — 识别结果明细推送

**方向：** 插件 → 收银软件（需通过cmd=12开启）

**推送：**
```json
{
  "cmd": 201,
  "code": "00000",
  "data": {
    "results": [...],
    "image": "base64..."
  }
}
```

---

## cmd=202 — 重新识别

**请求：**
```json
{"cmd": 202}
```

**响应：**
```json
{"cmd": 202, "code": "00000", "message": "success"}
```

---

## cmd=210 — 学习单个菜

**请求：**
```json
{
  "cmd": 210,
  "data": {
    "name": "新菜品",
    "code": "99999"
  }
}
```

---

## cmd=211 — 强化学习/反馈

**请求：**
```json
{
  "cmd": 211,
  "data": {
    "code": "10010",
    "name": "西红柿炒鸡蛋"
  }
}
```

---

## cmd=220 — 识别碗内菜品个数

**请求：**
```json
{"cmd": 220}
```

**响应：**
```json
{
  "cmd": 220,
  "code": "00000",
  "data": {
    "count": 3
  }
}
```

---

## cmd=230 — 控制识别状态

**请求：**
```json
{
  "cmd": 230,
  "data": {
    "state": 0
  }
}
```

| 参数 | 说明 |
|------|------|
| `state` | 0=暂停识别，1=恢复识别 |

---

## cmd=300 — 显示/隐藏插件

**请求：**
```json
{
  "cmd": 300,
  "data": {
    "visible": true
  }
}
```

| 参数 | 类型 | 说明 |
|------|------|------|
| `visible` | bool | true=显示，false=隐藏 |

**响应：**
```json
{"cmd": 300, "code": "00000", "message": "success"}
```

---

## cmd=301 — 显示子窗口

**请求：**
```json
{
  "cmd": 301,
  "data": {
    "type": "settings"
  }
}
```

| 参数 | 说明 |
|------|------|
| `type` | "settings"=设置窗口，"dishManagement"=菜品管理窗口 |

---

## cmd=302 — 设置插件位置和大小

**请求：**
```json
{
  "cmd": 302,
  "data": {
    "x": 100,
    "y": 100,
    "w": 800,
    "h": 600
  }
}
```

| 参数 | 类型 | 说明 |
|------|------|------|
| `x` | int | 窗口左上角X坐标 |
| `y` | int | 窗口左上角Y坐标 |
| `w` | int | 窗口宽度 |
| `h` | int | 窗口高度 |

**响应：**
```json
{"cmd": 302, "code": "00000", "message": "success"}
```

---

## HTTP API

### 同步菜品

```
POST http://127.0.0.1:6567/api/v1/products
Content-Type: application/json

[{"name":"西红柿","code":"10010","price":10}]
```

### 获取识别结果

```
POST http://127.0.0.1:6567/api/v1/getRecognizationResult
```

### 显示插件

```
POST http://127.0.0.1:6567/api/v1/ui/show
```

### 隐藏插件

```
POST http://127.0.0.1:6567/api/v1/ui/hide
```
