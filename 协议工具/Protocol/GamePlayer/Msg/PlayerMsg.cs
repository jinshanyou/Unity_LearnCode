using System.Collections.Generic;
using System.Text;

namespace GamePlayer
{

    [NetMsgID(1001)]
    public class PlayerMsg : SendData
    {
		public int PlayerId;
		public PlayerData data;

        public override int GetId()
        {
            return 1001;
        }
        public override int GetBytesLength()
        {
            int num = 8;//消息体id和消息体长度

            num += 4;
            num += data == null ? 0 : data.GetBytesLength();
            return num;
        }
        public override byte[] Writing()
        {
            int index = 0;
            byte[] bytes = new byte[GetBytesLength()];
            WriteInt(bytes , GetId() , ref index);
            WriteInt(bytes, GetBytesLength() - 8, ref index);

            WriteInt(bytes , PlayerId , ref index);
            WriteData<PlayerData>(bytes , data , ref index);
            return bytes;
        }
        public override void Reading(byte[] bytes , ref int index)
        {

            PlayerId = ReadInt(bytes , ref index);
            data = ReadData<PlayerData>(bytes, ref index);
        }
    }
}