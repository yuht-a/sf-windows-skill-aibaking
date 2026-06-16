using System;
using System.Text;
using System.Net.WebSockets;
using System.Threading;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/*
   食方AI社餐/烘焙插件 WebSocket 客户端 — Windows平台
   该文件可以直接加入调用方代码中使用

   第一步: 创建一个WebSocketClient对象
   第二步: 注册事件 (OnMessageReceived, OnConnected, OnDisconnected)
   第三步: Start() 连接 ws://127.0.0.1:6588
   第四步: OnConnected 后立即 AddDish(全部菜品)
   第五步: 监听 cmd=200 处理识别结果
*/

namespace SFBaking
{
    // ========== 菜品数据模型 ==========
    public class Dish
    {
        /// <summary>菜品名称（必填）</summary>
        public string name { get; set; }
        /// <summary>菜品编码（必填）</summary>
        public string code { get; set; }
        /// <summary>价格</summary>
        public double price { get; set; }
        /// <summary>菜品分组（荤菜/素菜/酒水等）</summary>
        public string type { get; set; }
        /// <summary>价格单位：yuan/jiao/fen（默认yuan）</summary>
        public string priceUnit { get; set; }

        public Dish() { priceUnit = "yuan"; }
        public Dish(string name, string code, double price = 0, string type = "", string priceUnit = "yuan")
        {
            this.name = name; this.code = code; this.price = price;
            this.type = type; this.priceUnit = priceUnit;
        }
    }

    // ========== 通用请求/响应模型 ==========
    public class WSRequest
    {
        public int cmd { get; set; }
        public object data { get; set; }
    }

    public class WSResponse
    {
        public int cmd { get; set; }
        public string code { get; set; }
        public string message { get; set; }
        public object data { get; set; }

        public bool IsSuccess() => code == "00000";
    }

    // ========== WebSocket 客户端 ==========
    public class SFWebSocketClient
    {
        private ClientWebSocket _client;
        private Uri _serverUri;
        private int _reconnectDelay;
        private bool _isRunning;
        private Thread _receiveThread;

        // ========== 命令常量 ==========
        public const int CMD_GET_WINDOW_HANDLE = 1;       // 获取窗口句柄
        public const int CMD_EXIT_PLUGIN = 2;              // 控制插件退出
        public const int CMD_GET_PLUGIN_INFO = 11;         // 查询插件信息
        public const int CMD_SET_PLUGIN_PARAM = 12;        // 设置插件参数
        public const int CMD_ADD_DISH = 100;               // 全量覆盖更新菜品
        public const int CMD_REQUEST_SYNC_DISH = 101;      // 插件请求同步菜品
        public const int CMD_QUERY_ONE_DISH = 110;         // 查询单个菜品
        public const int CMD_QUERY_ALL_DISH = 111;         // 查询所有菜品
        public const int CMD_DELETE_ONE_DISH = 120;        // 删除单个菜品
        public const int CMD_DELETE_ALL_DISH = 121;        // 删除所有菜品
        public const int CMD_SEND_REC_RESULT = 200;        // 识别结果推送
        public const int CMD_RECOGNIZE_AGAIN = 202;        // 重新识别
        public const int CMD_LEARN_DISH = 210;             // 学习单个菜
        public const int CMD_FEEDBACK = 211;               // 强化学习/反馈
        public const int CMD_COUNT_DISH = 220;             // 识别碗内菜品个数
        public const int CMD_SET_RECOGNIZE_STATE = 230;    // 控制识别状态
        public const int CMD_SET_VISIBLE = 300;            // 显示/隐藏插件
        public const int CMD_SHOW_SUB_WINDOW = 301;        // 显示子窗口
        public const int CMD_SET_GEOMETRY = 302;           // 设置插件位置和大小

        // ========== 错误码 ==========
        public static string ECODE_SUCCESS = "00000";
        public static string ECODE_FAIL = "00001";
        public static string ECODE_NOT_FOUND = "00400";

        // ========== 事件 ==========
        /// <summary>收到消息</summary>
        public event Action<string> OnMessageReceived;
        /// <summary>连接成功</summary>
        public event Action OnConnected;
        /// <summary>连接断开</summary>
        public event Action OnDisconnected;

        // ========== 构造 ==========
        public SFWebSocketClient(string uri = "ws://127.0.0.1:6588", int reconnectDelay = 5000)
        {
            _serverUri = new Uri(uri);
            _reconnectDelay = reconnectDelay;
            _client = new ClientWebSocket();
        }

        // ========== 生命周期 ==========
        public void Start()
        {
            _isRunning = true;
            Connect();
        }

        public void Stop()
        {
            _isRunning = false;
            if (_client.State == WebSocketState.Open)
            {
                _client.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None).Wait();
            }
            _receiveThread?.Join();
        }

        // ========== 业务接口 ==========

        /// <summary>全量覆盖更新菜品（连接成功后必须调用）</summary>
        public void AddDish(List<Dish> dishes)
        {
            DoSend(CMD_ADD_DISH, dishes);
        }

        /// <summary>根据code查询菜品</summary>
        public void GetOneDish(string dishCode)
        {
            DoSend(CMD_QUERY_ONE_DISH, dishCode);
        }

        /// <summary>查询所有菜品</summary>
        public void GetAllDish()
        {
            DoSend(CMD_QUERY_ALL_DISH, null);
        }

        /// <summary>根据code删除菜品</summary>
        public void RemoveOneDish(string dishCode)
        {
            DoSend(CMD_DELETE_ONE_DISH, dishCode);
        }

        /// <summary>删除所有菜品</summary>
        public void RemoveAllDish()
        {
            DoSend(CMD_DELETE_ALL_DISH, null);
        }

        /// <summary>显示/隐藏插件</summary>
        public void setPluginVisible(bool visible)
        {
            DoSend(CMD_SET_VISIBLE, new { visible });
        }

        /// <summary>设置插件位置和大小</summary>
        public void setPluginGeometry(int x, int y, int w, int h)
        {
            DoSend(CMD_SET_GEOMETRY, new { x, y, w, h });
        }

        /// <summary>获取插件窗口句柄（子窗口嵌入模式）</summary>
        public void GetWindowHandle()
        {
            DoSend(CMD_GET_WINDOW_HANDLE, null);
        }

        /// <summary>控制插件退出（子窗口嵌入模式）</summary>
        public void ExitPlugin()
        {
            DoSend(CMD_EXIT_PLUGIN, null);
        }

        /// <summary>查询插件信息</summary>
        public void GetPluginInfo()
        {
            DoSend(CMD_GET_PLUGIN_INFO, null);
        }

        /// <summary>设置插件参数（场景模型、视频流等）</summary>
        public void SetPluginParam(object param)
        {
            DoSend(CMD_SET_PLUGIN_PARAM, param);
        }

        /// <summary>重新识别</summary>
        public void RecognizeAgain()
        {
            DoSend(CMD_RECOGNIZE_AGAIN, null);
        }

        /// <summary>学习单个菜</summary>
        public void LearnDish(string name, string code)
        {
            DoSend(CMD_LEARN_DISH, new { name, code });
        }

        /// <summary>强化学习/反馈</summary>
        public void Feedback(string code, string name)
        {
            DoSend(CMD_FEEDBACK, new { code, name });
        }

        /// <summary>识别碗内菜品个数</summary>
        public void CountDish()
        {
            DoSend(CMD_COUNT_DISH, null);
        }

        /// <summary>控制识别状态（0=暂停，1=恢复）</summary>
        public void SetRecognizeState(int state)
        {
            DoSend(CMD_SET_RECOGNIZE_STATE, new { state });
        }

        /// <summary>显示子窗口（settings/dishManagement）</summary>
        public void ShowSubWindow(string type)
        {
            DoSend(CMD_SHOW_SUB_WINDOW, new { type });
        }

        // ========== 内部实现 ==========

        private void DoSend(int cmd, object data)
        {
            WSRequest req = new WSRequest { cmd = cmd, data = data };
            string json = JsonConvert.SerializeObject(req);
            SendMessage(json);
        }

        private void Connect()
        {
            while (_isRunning)
            {
                try
                {
                    _client = new ClientWebSocket();
                    _client.ConnectAsync(_serverUri, CancellationToken.None).Wait();
                    OnConnected?.Invoke();

                    _receiveThread = new Thread(ReceiveMessages);
                    _receiveThread.Start();
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"连接异常: {ex.Message}");
                }

                if (_isRunning)
                {
                    Thread.Sleep(_reconnectDelay);
                    Console.WriteLine("尝试重新连接...");
                }
            }
        }

        private void SendMessage(string message)
        {
            if (_client.State == WebSocketState.Open)
            {
                byte[] buffer = Encoding.UTF8.GetBytes(message);
                _client.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, CancellationToken.None).Wait();
            }
        }

        private void ReceiveMessages()
        {
            try
            {
                while (_client.State == WebSocketState.Open)
                {
                    byte[] buffer = new byte[4096];
                    var result = _client.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None).Result;

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        string msg = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        OnMessageReceived?.Invoke(msg);
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        _client.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None).Wait();
                        OnDisconnected?.Invoke();
                        AttemptReconnect();
                    }
                }
            }
            catch
            {
                OnDisconnected?.Invoke();
                AttemptReconnect();
            }
        }

        private void AttemptReconnect()
        {
            if (_isRunning)
            {
                Thread.Sleep(_reconnectDelay);
                Connect();
            }
        }
    }

    // ========== 使用示例 ==========
    public class UsageExample
    {
        private SFWebSocketClient client;
        private List<Dish> allDishes;

        public void Init()
        {
            client = new SFWebSocketClient("ws://127.0.0.1:6588");

            client.OnConnected += () =>
            {
                Console.WriteLine("连接成功");
                // 连接成功后立即同步菜品
                client.AddDish(allDishes);
            };

            client.OnDisconnected += () =>
            {
                Console.WriteLine("连接断开，将自动重连...");
            };

            client.OnMessageReceived += (message) =>
            {
                WSResponse resp = JsonConvert.DeserializeObject<WSResponse>(message);

                if (resp.cmd == SFWebSocketClient.CMD_SEND_REC_RESULT)
                {
                    // 处理识别结果
                    JArray arr = resp.data as JArray;
                    foreach (var item in arr)
                    {
                        string code = item.Value<string>("code");
                        double price = item.Value<double>("price");

                        if (code == "临时菜code")
                        {
                            // 临时菜：用插件的价格
                            AddToCart(code, item.Value<string>("name"), price);
                        }
                        else
                        {
                            // 普通菜：用收银软件自己的价格
                            double myPrice = GetMyPrice(code);
                            AddToCart(code, item.Value<string>("name"), myPrice);
                        }
                    }
                }
                else if (resp.cmd == SFWebSocketClient.CMD_REQUEST_SYNC_DISH)
                {
                    // 插件请求同步菜品
                    client.AddDish(allDishes);
                }
                else if (!resp.IsSuccess())
                {
                    Console.WriteLine($"插件异常: {resp.message}");
                }
            };

            client.Start();
        }

        public void OnPay() => client.setPluginVisible(false);
        public void OnPayComplete() => client.setPluginVisible(true);

        private void AddToCart(string code, string name, double price) { }
        private double GetMyPrice(string code) => 0;
    }
}
