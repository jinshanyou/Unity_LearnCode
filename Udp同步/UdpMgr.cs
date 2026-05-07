using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Unity.VisualScripting;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.UIElements;

public class UdpMgr : MonoBehaviour
{

    private static UdpMgr instance;
    public static UdpMgr Instance => instance;

    private Socket socket;

    // 缓存服务器的终点信息，方便发消息直接用
    private EndPoint serverEp;

    public byte[] cacheBytes = new byte[1024];

    public Queue<byte[]> receiveMsgs = new Queue<byte[]>();

    private void Awake()
    {
        instance = this;
        DontDestroyOnLoad(gameObject);
    }



    // Start is called before the first frame update
    void Start()
    {



        //UdpSocket.Shutdown(SocketShutdown.Both);
        //UdpSocket.Close();

    }

    public void StartClient(string serverIp, int serverPort)
    {
        // 1. 初始化 Socket
        socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 8080));
        // 2. 存下服务器的地址（客户端不需要 Bind！）
        serverEp = new IPEndPoint(IPAddress.Parse(serverIp), serverPort);
        // 3. 开启且仅开启一个后台接收线程
        ThreadPool.QueueUserWorkItem(ReceiveMsg);

        Debug.Log("UDP 客户端启动成功，准备接收数据");
    }

    public void SendMsg(SendData msg)
    {
        if (socket != null && serverEp != null)
        {
            socket.SendTo(msg.Writing(), serverEp);
        }
    }

    public void ReceiveMsg(object obj)
    {
        EndPoint ep = new IPEndPoint(IPAddress.Any, 0);
        if (socket != null)
        {
            while (true)
            {
                try
                {
                    int msgLen = socket.ReceiveFrom(cacheBytes, ref ep);
                    if (msgLen < 8 || !serverEp.Equals(ep))
                    {
                        continue;
                    }
                    byte[] realData = new byte[msgLen];
                    Array.Copy(cacheBytes, realData, msgLen);
                    lock (receiveMsgs)
                    {
                        receiveMsgs.Enqueue(realData);
                    }
                }
                catch
                {

                }
            }
        }
    }

    private void Update()
    {
        // 游戏每刷新一帧，就去仓库看看有没有新消息
        if (receiveMsgs.Count > 0)
        {
            lock (receiveMsgs)
            {
                // 把当前仓库里积压的快递，一次性全拿出来解开！
                while (receiveMsgs.Count > 0)
                {
                    byte[] data = receiveMsgs.Dequeue();
                    Deseries(data); // 解包并派发
                }
            }
        }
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

}
