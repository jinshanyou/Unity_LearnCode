using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace UDPASYNC
{
    internal class ClientEP
    {
        public EndPoint ep;

        public long lastHeartTime = 0;

        public Action<string> OnQuit;
        public ClientEP(EndPoint ep)
        {
            this.ep = ep;
            lastHeartTime = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
        }

        public void ReceiveMsg(byte[] msg, int length)
        {
            ThreadPool.QueueUserWorkItem(DeSeries, msg);
        }
        private void DeSeries(object data)
        {

            byte[] cacheBytes = data as byte[];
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
                Console.WriteLine("接受到信息" + (data as MonsterMsg).monster.name);
            }
            else if (data is QuitMsg)
            {
                //收到了断开消息就把自己放入待删除列表中,后续交给总机将自己清除
                //Program.server.AddToDelayDel(this);
                Console.WriteLine($"用户 {ep.ToString()} 主动退出");
                OnQuit?.Invoke(ep.ToString());


            }
            else if (data is HeartMsg)
            {
                Console.WriteLine(ep.ToString() + "的心跳");
                lastHeartTime = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
            }

        }

    }
}
