using System.Collections.Generic;
using System.Text;

namespace GameSystem
{
    public class HeartMsg : SendData
    {

        public override int GetId()
        {
            return 2001;
        }
        public override int GetBytesLength()
        {
            int num = 8;//消息体id和消息体长度

            return num;
        }
        public override byte[] Writing()
        {
            int index = 0;
            byte[] bytes = new byte[GetBytesLength()];
            WriteInt(bytes , GetId() , ref index);
            WriteInt(bytes, GetBytesLength() - 8, ref index);

            return bytes;
        }
        public override void Reading(byte[] bytes , ref int index)
        {

        }
    }
}