/**
 * 食方AI社餐/烘焙插件 WebSocket 客户端 — JavaScript/浏览器端
 *
 * 使用方式：
 *   const client = new ShifangWSClient('ws://127.0.0.1:6588');
 *   client.onConnected = () => { client.addDish(allDishes); };
 *   client.onMessage = (data) => { ... };
 *   client.connect();
 */

class ShifangWSClient {
  // ========== 命令常量 ==========
  static CMD_GET_WINDOW_HANDLE = 1;
  static CMD_EXIT_PLUGIN = 2;
  static CMD_GET_PLUGIN_INFO = 11;
  static CMD_SET_PLUGIN_PARAM = 12;
  static CMD_ADD_DISH = 100;
  static CMD_REQUEST_SYNC_DISH = 101;
  static CMD_QUERY_ONE_DISH = 110;
  static CMD_QUERY_ALL_DISH = 111;
  static CMD_DELETE_ONE_DISH = 120;
  static CMD_DELETE_ALL_DISH = 121;
  static CMD_SEND_REC_RESULT = 200;
  static CMD_RECOGNIZE_AGAIN = 202;
  static CMD_LEARN_DISH = 210;
  static CMD_FEEDBACK = 211;
  static CMD_COUNT_DISH = 220;
  static CMD_SET_RECOGNIZE_STATE = 230;
  static CMD_SET_VISIBLE = 300;
  static CMD_SHOW_SUB_WINDOW = 301;
  static CMD_SET_GEOMETRY = 302;

  // ========== 错误码 ==========
  static ECODE_SUCCESS = '00000';
  static ECODE_FAIL = '00001';
  static ECODE_NOT_FOUND = '00400';

  constructor(url = 'ws://127.0.0.1:6588', reconnectInterval = 5000) {
    this.mUrl = url;
    this.mReconnectInterval = reconnectInterval;
    this.mSocket = null;
    this.mIsRunning = false;

    // 回调
    this.onConnected = null;
    this.onDisconnected = null;
    this.onMessage = null;
  }

  // ========== 生命周期 ==========

  /** 连接WebSocket */
  connect() {
    this.mIsRunning = true;
    this._doConnect();
  }

  /** 断开连接 */
  disconnect() {
    this.mIsRunning = false;
    if (this.mSocket) {
      this.mSocket.close();
      this.mSocket = null;
    }
  }

  // ========== 业务接口 ==========

  /** 全量覆盖更新菜品（连接成功后必须调用） */
  addDish(dishes) {
    this._send(ShifangWSClient.CMD_ADD_DISH, dishes);
  }

  /** 根据code查询菜品 */
  getOneDish(code) {
    this._send(ShifangWSClient.CMD_QUERY_ONE_DISH, code);
  }

  /** 查询所有菜品 */
  getAllDish() {
    this._send(ShifangWSClient.CMD_QUERY_ALL_DISH, null);
  }

  /** 根据code删除菜品 */
  removeOneDish(code) {
    this._send(ShifangWSClient.CMD_DELETE_ONE_DISH, code);
  }

  /** 删除所有菜品 */
  removeAllDish() {
    this._send(ShifangWSClient.CMD_DELETE_ALL_DISH, null);
  }

  /** 显示/隐藏插件 */
  setPluginVisible(visible) {
    this._send(ShifangWSClient.CMD_SET_VISIBLE, { visible });
  }

  /** 设置插件位置和大小 */
  setPluginGeometry(x, y, w, h) {
    this._send(ShifangWSClient.CMD_SET_GEOMETRY, { x, y, w, h });
  }

  /** 获取插件窗口句柄（子窗口嵌入模式） */
  getWindowHandle() {
    this._send(ShifangWSClient.CMD_GET_WINDOW_HANDLE, null);
  }

  /** 控制插件退出（子窗口嵌入模式） */
  exitPlugin() {
    this._send(ShifangWSClient.CMD_EXIT_PLUGIN, null);
  }

  /** 查询插件信息 */
  getPluginInfo() {
    this._send(ShifangWSClient.CMD_GET_PLUGIN_INFO, null);
  }

  /** 设置插件参数（场景模型、视频流等） */
  setParam(params) {
    this._send(ShifangWSClient.CMD_SET_PLUGIN_PARAM, params);
  }

  /** 重新识别 */
  recognizeAgain() {
    this._send(ShifangWSClient.CMD_RECOGNIZE_AGAIN, null);
  }

  /** 学习单个菜 */
  learnDish(name, code) {
    this._send(ShifangWSClient.CMD_LEARN_DISH, { name, code });
  }

  /** 强化学习/反馈 */
  feedback(code, name) {
    this._send(ShifangWSClient.CMD_FEEDBACK, { code, name });
  }

  /** 识别碗内菜品个数 */
  countDish() {
    this._send(ShifangWSClient.CMD_COUNT_DISH, null);
  }

  /** 控制识别状态（0=暂停，1=恢复） */
  setRecognizeState(state) {
    this._send(ShifangWSClient.CMD_SET_RECOGNIZE_STATE, { state });
  }

  /** 显示子窗口（settings/dishManagement） */
  showSubWindow(type) {
    this._send(ShifangWSClient.CMD_SHOW_SUB_WINDOW, { type });
  }

  // ========== 内部实现 ==========

  _send(cmd, data) {
    if (!this.mSocket || this.mSocket.readyState !== WebSocket.OPEN) return;
    const msg = JSON.stringify({ cmd, data });
    this.mSocket.send(msg);
  }

  _doConnect() {
    if (!this.mIsRunning) return;

    this.mSocket = new WebSocket(this.mUrl);

    this.mSocket.addEventListener('open', () => {
      console.log('[ShifangWS] 连接成功');
      if (this.onConnected) this.onConnected();
    });

    this.mSocket.addEventListener('message', (event) => {
      // 处理文本消息和二进制消息（视频流）
      if (typeof event.data === 'string') {
        try {
          const obj = JSON.parse(event.data);
          if (this.onMessage) this.onMessage(obj);
        } catch (e) {
          console.error('[ShifangWS] JSON解析失败:', e);
        }
      } else {
        // 二进制数据（视频流）
        if (this.onBinaryMessage) this.onBinaryMessage(event.data);
      }
    });

    this.mSocket.addEventListener('close', () => {
      console.log('[ShifangWS] 连接断开');
      if (this.onDisconnected) this.onDisconnected();
      this._attemptReconnect();
    });

    this.mSocket.addEventListener('error', (error) => {
      console.error('[ShifangWS] 连接错误:', error);
    });
  }

  _attemptReconnect() {
    if (!this.mIsRunning) return;
    setTimeout(() => {
      console.log('[ShifangWS] 尝试重新连接...');
      this._doConnect();
    }, this.mReconnectInterval);
  }
}

// ========== 使用示例 ==========
/*
const client = new ShifangWSClient('ws://127.0.0.1:6588');

const allDishes = [
  { name: '西红柿炒鸡蛋', code: '10010', price: 10, type: '现炒', priceUnit: 'yuan' },
  { name: '宫保鸡丁', code: '10020', price: 15, type: '现炒', priceUnit: 'yuan' },
  { name: '面包', code: '20010', price: 8, type: '烘焙', priceUnit: 'yuan' },
];

client.onConnected = () => {
  console.log('连接成功，同步菜品');
  client.addDish(allDishes);
};

client.onMessage = (obj) => {
  if (obj.cmd === ShifangWSClient.CMD_SEND_REC_RESULT) {
    // 处理识别结果
    for (const dish of obj.data) {
      if (dish.code === '临时菜code') {
        // 临时菜：用插件的价格
        addToCart(dish.code, dish.name, dish.price);
      } else {
        // 普通菜：用收银软件自己的价格
        addToCart(dish.code, dish.name, getMyPrice(dish.code));
      }
    }
  } else if (obj.cmd === ShifangWSClient.CMD_REQUEST_SYNC_DISH) {
    // 插件请求同步菜品
    client.addDish(allDishes);
  } else if (obj.code !== ShifangWSClient.ECODE_SUCCESS) {
    console.error('插件异常:', obj.message);
  }
};

client.connect();

// 支付时
function onPay() { client.setPluginVisible(false); }
// 支付完成
function onPayComplete() { client.setPluginVisible(true); }
// 切换场景模型
function switchToBreadModel() { client.setParam({ modelType: 'bread' }); }
*/
