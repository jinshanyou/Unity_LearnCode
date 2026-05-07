using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace AsyncTcp
{
    //对服务器socket总机的封装
    internal class ServerSocket
    {
        private Socket server;
        //将分机全都存在字典中方便对其操作
        private Dictionary<int , ClientSocket> clients = new Dictionary<int , ClientSocket>();

        //待删除的分机
        public List<ClientSocket> delayDelSocket = new List<ClientSocket>();

        //注册主机
        public void Start(string ip, int port, int num)
        {
            server = new Socket(AddressFamily.InterNetwork , SocketType.Stream , ProtocolType.Tcp);
            IPEndPoint endPoint = new IPEndPoint(IPAddress.Parse(ip), port);

            try
            {
                server.Bind(endPoint);
                server.Listen(num);

                //等待客户端上线来注册与其连接的分机
                server.BeginAccept(AcceptCallBack , null);
                ThreadPool.QueueUserWorkItem(DelClient);
                BroadMsg("欢迎加入服务器");
            }
            catch (Exception)
            {

                throw;
            }
        }

        /// <summary>
        /// 注册分机的回调函数
        /// </summary>
        /// <param name="result">得到了如分机socket这样重要参数的参数</param>
        public void AcceptCallBack(IAsyncResult result)
        {
            try
            {
                //获得分机socket
                Socket socket = server.EndAccept(result);
                //把它封装到写好的类里面
                ClientSocket client = new ClientSocket(socket);
                lock (clients)
                {
                    //加入分机列表
                    clients.Add(client.clientId, client);
                }
                //主机继续等待客户端
                server.BeginAccept(AcceptCallBack , null);
            }
            catch (Exception)
            {

                throw;
            } 
        }


        //广播测试
        public void BroadMsg(string msg)
        {
            foreach (var client in clients.Values)
            {                MonsterMsg monsterMsg = new MonsterMsg();
                monsterMsg.MonsterId = 1;
                monsterMsg.monster = new MonsterData();
                monsterMsg.monster.name = msg;
                monsterMsg.monster.hp = 1;
                monsterMsg.monster.lev = 1;
                monsterMsg.monster.attack = 1;
                client.SendMsg(monsterMsg);

            }
        }

        //将断开的客户加入待删列表
        public void AddToDelayDel(ClientSocket socket)
        {
            lock (clients)
            {
                if (!delayDelSocket.Contains(socket))
                {
                    delayDelSocket.Add(socket);
                    // Console.WriteLine($"客户端 {socket.clientId} 已加入待删除队列");
                }
            }
        }

        //关闭分机
        public void CloseClient(ClientSocket socket)
        {
            lock (clients)
            {
                socket.Close();
                if (clients.ContainsKey(socket.clientId))
                {
                    clients.Remove(socket.clientId);
                }
            }
        }

        //将待删列表清空使用单独线程池控制注意使用lock防止多线程数据冲突
        private void DelClient(object? obj)
        {
            while (true)
            {
                lock (clients)
                {
                    if (clients.Count > 0)
                    {

                        for (int i = 0; i < delayDelSocket.Count; i++)
                        {
                            CloseClient(delayDelSocket[i]);
                        }

                        delayDelSocket.Clear();

                    }
                }

                Thread.Sleep(200);
            }
        }


    }
}
