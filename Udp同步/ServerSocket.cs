using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using TeachServer;

namespace Udples1
{
    internal class ServerSocket
    {
        public Socket server;

        private Dictionary<string, Client> clientEps = new Dictionary<string, Client>();

        private byte[] cacheBytes = new byte[512];


        private int OUT_TIME = 100;
        //private int cacheLength = 0;

        public List<string> delayDelClient = new List<string>();

        public void StartServer(string ip, int port)
        {
            server = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            IPEndPoint ipEndPoint = new IPEndPoint(IPAddress.Parse(ip), port);
            try
            {
                server.Bind(ipEndPoint);
                //开启线程池来循环接收服务端对象消息并保持对象地址
                ThreadPool.QueueUserWorkItem(ReceiveClientMsg);
                ThreadPool.QueueUserWorkItem(CheckHeart);

            }
            catch (Exception e)
            {
                Console.WriteLine("开启出错");
            }



        }

        private void ReceiveClientMsg(object obj)
        {
            EndPoint EP = new IPEndPoint(IPAddress.Any, 0);
            while (true)
            {
                try
                {
                    int length = server.ReceiveFrom(cacheBytes,ref EP);
                    if (length < 8) continue;
                    string clientKey = EP.ToString();
                    lock (clientEps)
                    {
                        byte[] realData = new byte[length];
                        Array.Copy(cacheBytes, realData, length);
                        // 然后把这份独立的真身（realData）传给 Client
                        if (!clientEps.ContainsKey(clientKey))
                        {
                            Client client = new Client(EP);
                            client.OnQuit = (key) =>
                            {
                                lock (clientEps) { clientEps.Remove(key); }
                            };
                            clientEps.Add(clientKey, client);
                            Console.WriteLine("新的用户上线");
                            client.ReceiveMsg(realData, length);
                        }
                        else
                        {
                            // 如果是老顾客（字典里存过），直接把现在的包裹交给他处理！
                            clientEps[clientKey].ReceiveMsg(realData, length);
                        }
                    }

                    //int msgId = 0;
                    //int index = 0;
                    //int msgBodyLength = 0;



                    //msgId = BitConverter.ToInt32(cacheBytes, index);
                    //index += 4;
                    //msgBodyLength = BitConverter.ToInt32(cacheBytes, index);
                    //index += 4;

                    //SendData receiveMsg = null;
                    //switch (msgId)
                    //{
                    //    case 501:
                    //        MonsterMsg monsterMsg = new MonsterMsg();
                    //        monsterMsg.Reading(cacheBytes, ref index);

                    //        receiveMsg = monsterMsg;
                    //        break;
                    //    case 999:
                    //        HeartMsg heartMsg = new HeartMsg();
                    //        receiveMsg = heartMsg;
                    //        break;
                    //    default:
                    //        index += msgBodyLength;
                    //        break;
                    //}
                    //if (receiveMsg != null)
                    //{
                    //    HandleMsg(receiveMsg, clientKey);
                    //}
                    //server.SendTo(Encoding.UTF8.GetBytes("欢迎接入服务器"), EP);

                }
                catch (Exception ex)
                {
                    Console.WriteLine("UDP接收出现异常：" + ex.Message);
                }

            }
        }

        public void BroadMsg(SendData sendData)
        {
            lock (clientEps)
            {
                foreach (var client in clientEps.Values)
                {
                    server.SendTo(sendData.Writing(), client.client);
                }
            }
        }

        private void HandleMsg(object obj , string clientKey)
        {
            SendData data = obj as SendData;
            if (data is MonsterMsg)
            {
                Console.WriteLine("接受到信息" + (data as MonsterMsg).monster.name);
            }
            else if (data is QuitMsg)
            {
                //收到了断开消息就把自己放入待删除列表中,后续交给总机将自己清除
                //Program.server.AddToDelayDel(this);
                lock (clientEps)
                {
                    if (clientEps.ContainsKey(clientKey))
                    {
                        clientEps.Remove(clientKey);
                        Console.WriteLine($"用户 {clientKey} 主动退出");
                    }
                }
            }
            else if (data is HeartMsg)
            {
                lock (clientEps)
                {
                    if (clientEps.ContainsKey(clientKey))
                    {
                        Console.WriteLine(clientEps[clientKey].ToString() + "的心跳");
                        clientEps[clientKey].lastHeartTime = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
                    }
                }
            }

        }

        private void CheckHeart(object obj)
        {
            while (server != null)
            {
                List<string> keysToRemove = new List<string>();
                long currentTime = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
                lock (clientEps)
                {
                    foreach (var kvp in clientEps)
                    {
                        string clientKey = kvp.Key;
                        Client client = kvp.Value;
                        if (client.lastHeartTime != -1 && (currentTime - client.lastHeartTime) >= OUT_TIME)
                        {
                            Console.WriteLine($"客户端 {clientKey} 心跳超时！");
                            keysToRemove.Add(clientKey);
                        }
                    }
                    //foreach (var client in clientEps.Values)
                    //{

                    //    //检测现在到上次心跳时间是否超时了
                    //    if (client.lastHeartTime != -1 && (DateTime.Now.Ticks / TimeSpan.TicksPerSecond - client.lastHeartTime) >= OUT_TIME)
                    //    {
                    //        Console.WriteLine($"客户端{clientEps.Keys.ToString()}心跳超时！");
                    //        AddToDelayDel();
                    //    }
                    //}
                    foreach (var key in keysToRemove)
                    {
                        clientEps.Remove(key);
                    }

                }
                Thread.Sleep(5000);
            }
        }

        private void AddToDelayDel(string key)
        {
            lock (clientEps)
            {
                if (!delayDelClient.Contains(key))
                {
                    delayDelClient.Add(key);
                    // Console.WriteLine($"客户端 {socket.clientId} 已加入待删除队列");
                }

            }
        }

        private void DelClient(object? obj)
        {
            while (true)
            {
                lock (clientEps)
                {
                    if (clientEps.Count > 0)
                    {

                        for (int i = 0; i < delayDelClient.Count; i++)
                        {
                            clientEps.Remove(delayDelClient[i]);
                        }
                        delayDelClient.Clear();
                    }
                }
                Thread.Sleep(200);
            }
        }

    }


}
