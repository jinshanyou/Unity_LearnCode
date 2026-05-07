using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace UDPASYNC
{
    internal class ServerSocket
    {
        public Socket server;

        private Dictionary<string, ClientEP> clientEps = new Dictionary<string, ClientEP>();

        private byte[] cacheBytes = new byte[1024];

        private int OUT_TIME = 100;

        public void Start(string ip, int port)
        {
            server = new Socket(AddressFamily.InterNetwork, SocketType.Dgram , ProtocolType.Udp);
            IPEndPoint endPoint = new IPEndPoint(IPAddress.Parse(ip), port);

            EndPoint ep = new IPEndPoint(IPAddress.Any , 0);
            try
            {
                server.Bind(endPoint);

                const int SIO_UDP_CONNRESET = -1744830452;
                server.IOControl(SIO_UDP_CONNRESET, new byte[] { 0, 0, 0, 0 }, null);

                //等待客户端上线来注册与其连接的分机
                server.BeginReceiveFrom(cacheBytes , 0 , cacheBytes.Length , SocketFlags.None , ref ep , ReceiveCallBack, ep);
                ThreadPool.QueueUserWorkItem(CheckHeart);
                //BroadMsg("欢迎加入服务器");
            }
            catch (Exception)
            {

                throw;
            }
        }
        public void ReceiveCallBack(IAsyncResult result)
        {
            try
            {
                EndPoint clientEp = (EndPoint)result.AsyncState;

                int msgLength = server.EndReceiveFrom(result , ref clientEp);
                if (msgLength >= 8)
                {
                    lock (clientEps)
                    {
                        byte[] realData = new byte[msgLength];
                        Array.Copy(cacheBytes, realData, msgLength);
                        // 然后把这份独立的真身（realData）传给 Client
                        string clientKey = clientEp.ToString();
                        if (!clientEps.ContainsKey(clientKey))
                        {
                            ClientEP client = new ClientEP(clientEp);
                            client.OnQuit = (key) =>
                            {
                                lock (clientEps) { clientEps.Remove(key); }
                            };
                            clientEps.Add(clientKey, client);
                            client.lastHeartTime = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
                            Console.WriteLine("新的用户上线");
                            client.ReceiveMsg(realData, msgLength);
                        }
                        else
                        {
                            // 如果是老顾客（字典里存过），直接把现在的包裹交给他处理！
                            clientEps[clientKey].ReceiveMsg(realData, msgLength);
                            clientEps[clientKey].lastHeartTime = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
                        }
                    }
                }
                EndPoint newEp = new IPEndPoint(IPAddress.Any, 0);

                server.BeginReceiveFrom(cacheBytes, 0, cacheBytes.Length, SocketFlags.None, ref newEp, ReceiveCallBack, newEp);

            }
            catch (Exception)
            {

                throw;
            }
        }

        public void SendMsg(SendData sendData , EndPoint ep)
        {
            if (server != null)
            {
                byte[] bytes = sendData.Writing();
                server.BeginSendTo(bytes , 0 , bytes.Length , SocketFlags.None , ep , SendCallBack , null);
            }
        }

        public void SendCallBack(IAsyncResult result)
        {
            try
            {
                Console.WriteLine("成功发送消息");
                server.EndSendTo(result);
            }
            catch (Exception)
            {

                throw;
            }
        }
        public void BroadMsg(SendData sendData)
        {
            lock (clientEps)
            {
                foreach (var client in clientEps.Values)
                {
                    SendMsg(sendData , client.ep);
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
                        ClientEP client = kvp.Value;
                        if (client.lastHeartTime != -1 && (currentTime - client.lastHeartTime) >= OUT_TIME)
                        {
                            Console.WriteLine($"客户端 {clientKey} 心跳超时！");
                            keysToRemove.Add(clientKey);
                        }
                    }
                    foreach (var key in keysToRemove)
                    {
                        clientEps.Remove(key);
                    }

                }
                Thread.Sleep(5000);
            }
        }


    }
}
