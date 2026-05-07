using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;

public class UdpAsyncMgr : MonoBehaviour
{
    private static UdpAsyncMgr instance;
    public static UdpAsyncMgr Instance => instance;

    //本质是封装socket
    private Socket socket;
    // 缓存服务器的终点信息，方便发消息直接用
    private EndPoint serverEp;

    //缓存池用来接收Receive的信息
    private byte[] cacheBytes = new byte[1024];

    //将接收的文件存到队列里,然后在Update生命周期调用不用受到线程无法使用unity数据的影响
    public Queue<byte[]> receiveMsgs = new Queue<byte[]>();
    //用来lock接收文件防止多线程带来的数据意外
    private object receiveDataUsed = new object();

    private void Awake()
    {
        //单例赋值,并保证不被摧毁
        instance = this;
        DontDestroyOnLoad(this.gameObject);
    }

    public void StartClient(string serverIp, int serverPort)
    {
        // 1. 初始化 Socket
        socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 8080));

        // 🌟 修复：防止本地调试时服务器强退导致客户端也跟着崩溃（10054神坑）
        const int SIO_UDP_CONNRESET = -1744830452;
        socket.IOControl(SIO_UDP_CONNRESET, new byte[] { 0, 0, 0, 0 }, null);

        // 2. 存下服务器的地址
        serverEp = new IPEndPoint(IPAddress.Parse(serverIp), serverPort);
        // 3. 开启且仅开启一个后台接收线程
        ReceiveMsg();


        Debug.Log("UDP 客户端启动成功，准备接收数据");
    }

    private void ReceiveMsg()
    {
        //异步方法要用的事件参数
        SocketAsyncEventArgs e = new SocketAsyncEventArgs();
        //把收取容器设置成缓存池,这样异步方法执行完后接收的数据就会从缓存池的游标位置开始存入接收的数据
        //,后面的参数是设置最大可接收数据,防止溢出

        e.SetBuffer(cacheBytes, 0, cacheBytes.Length);
        //异步接收完数据后的回调函数
        e.Completed += ReceiveCallBack;

        // 🌟 修复 1：UDP 异步接收必须提供一个远端点载体，否则报错！
        e.RemoteEndPoint = new IPEndPoint(IPAddress.Any, 0);

        //异步接收消息方法
        socket.ReceiveFromAsync(e);
    }

    private void ReceiveCallBack(object socket, SocketAsyncEventArgs args)
    {
        //判断是否成功连接,并且BytesTransferred这个属性提供异步套接字作业中传送的字节数目，可接收或传送数据。
        //如果读取作业传回零，则远程端已关闭连接。所以记得要判断否则线程断开后线程无限接收消息
        if (args.SocketError == SocketError.Success && args.BytesTransferred > 0)
        {
            // 🌟 修复 2：获取实际接收到的字节数
            int msgLen = args.BytesTransferred;

            // 🌟 修复 3：拿出真正的发件人地址进行比对
            EndPoint realSenderEp = args.RemoteEndPoint;

            //int msgLen = args.Buffer.Length;
            if (msgLen > 8 && serverEp.Equals(realSenderEp))
            {
                byte[] realData = new byte[msgLen];
                Array.Copy(cacheBytes, realData, msgLen);
                lock (receiveMsgs)
                {
                    receiveMsgs.Enqueue(realData);
                }
            }

        }

        args.RemoteEndPoint = new IPEndPoint(IPAddress.Any, 0); // 重置接收篮子
        args.SetBuffer(0 , cacheBytes.Length);
        this.socket.ReceiveFromAsync(args);       
    }
    public void Deseries(byte[] bytes)
    {
        byte[] cacheBytes = bytes;
        int msgId = 0;
        int index = 0;
        int msgBodyLength = 0;

        msgId = BitConverter.ToInt32(cacheBytes, index);
        index += 4;
        msgBodyLength = BitConverter.ToInt32(cacheBytes, index);
        index += 4;

        if (cacheBytes.Length < 8 + msgBodyLength)
        {
            Console.WriteLine("收到非法或损坏的 UDP 包，丢弃！");
            return;
        }

        SendData receiveMsg = null;
        switch (msgId)
        {
            case 501:
                MonsterMsg monsterMsg = new MonsterMsg();
                monsterMsg.Reading(cacheBytes, ref index);
                receiveMsg = monsterMsg;
                break;
            case 999:
                HeartMsg heartMsg = new HeartMsg();
                receiveMsg = heartMsg;
                break;
            default:
                index += msgBodyLength;
                break;
        }
        if (receiveMsg != null)
        {
            HandleMsg(receiveMsg);
        }
    }

    private void HandleMsg(object obj)
    {
        SendData data = obj as SendData;
        if (data is MonsterMsg)
        {
            print("接受到信息" + (data as MonsterMsg).monster.name);
        }
    }

    public void SendMsg(SendData msg)
    {
        if (socket != null && serverEp != null)
        {
            // 客户端直接同步发送即可，非常高效
            socket.SendTo(msg.Writing(), serverEp);
        }
    }


    void Update()
    {
        if (socket != null && receiveMsgs.Count > 0)
        {
            // 🌟 性能优化：快速将队列里的数据转移出来，迅速释放 lock 锁
            // 这样能防止解包时间过长导致网络线程一直处于等待状态
            Queue<byte[]> tempQueue = new Queue<byte[]>();
            lock (receiveDataUsed)
            {
                while (receiveMsgs.Count > 0)
                {
                    //不要引用地址而是一个一个存入新的容器防止误操作
                    tempQueue.Enqueue(receiveMsgs.Dequeue());
                }
            }

            // 在锁的外部慢慢解包派发
            while (tempQueue.Count > 0)
            {
                byte[] data = tempQueue.Dequeue();
                Deseries(data);
            }
        }
    }

    public void CloseSocket()
    {
        if (socket != null)
        {
            // 🌟 修复：UDP 无连接，调用 Shutdown 会报错！直接 Close 即可。
            socket.Close();
            socket = null;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }


}
