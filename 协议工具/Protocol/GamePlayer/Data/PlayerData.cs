using System.Collections.Generic;
using System.Text;

namespace GamePlayer
{
    public class PlayerData : BaseData
    {
		public int id;
		public string name;
		public float atk;
		public long lev;
		public int[] arrays;
		public List<int> list;
		public Dictionary<int,string> dic;

        public override int GetBytesLength()
        {
            int num = 0;

            num += 4;
            num += 4 + (name == null ? 0 : Encoding.UTF8.GetByteCount(name));
            num += 4;
            num += 8;
            num += 4;
            for (int i = 0; i < arrays.Length; i++)
            {
                num += 4;
            }
            num += 4;
            for (int i = 0; i < list.Count; i++)
            {
                num += 4;
            }
            num += 4;
            foreach (var dic in dic)
            {
                num += 4;
                num += 4 + (dic.Value == null ? 0 : Encoding.UTF8.GetByteCount(dic.Value));
            }
            return num;
        }
        public override byte[] Writing()
        {
            int index = 0;
            byte[] bytes = new byte[GetBytesLength()];

            WriteInt(bytes , id , ref index);
            WriteString(bytes , name , ref index);
            WriteFloat(bytes , atk , ref index);
            WriteLong(bytes , lev , ref index);
            if (arrays == null)
            {
                WriteInt(bytes, 0, ref index);
            }
            else
            {
                WriteInt(bytes , arrays.Length , ref index);
                for (int i = 0 ; i < arrays.Length ; i++)
                {
                    WriteInt(bytes , arrays[i] , ref index);                   
                }
            }
            if (list == null)
            {
                WriteInt(bytes, 0, ref index); // null则向流中写入数量为0
            }
            else
            {
                WriteInt(bytes , list.Count , ref index);
                for (int i = 0 ; i < list.Count ; i++)
                {
                    WriteInt(bytes , list[i] , ref index);                   
                }
            }
            if (dic == null)
            {
                WriteInt(bytes, 0, ref index);
            }
            else
            {
                WriteInt(bytes , dic.Count , ref index);      
                foreach (var item in dic)
                {
                    WriteInt(bytes , item.Key , ref index);                   
                    WriteString(bytes , item.Value , ref index);   
                }
            }
            return bytes;
        }
        public override void Reading(byte[] bytes , ref int index)
        {

            id = ReadInt(bytes , ref index);
            name = ReadString(bytes , ref index);
            atk = ReadFloat(bytes , ref index);
            lev = ReadLong(bytes , ref index);
            int arrayLength = ReadInt(bytes , ref index);
            arrays = new int[arrayLength];
            for (int i = 0 ; i < arrayLength ; i++)
            {
                arrays[i] = ReadInt(bytes , ref index);
            }
            list = new List<int>();
            int listCount = ReadInt(bytes , ref index);
            for (int i = 0 ; i < listCount ; i++)
            {
                list.Add(ReadInt(bytes , ref index));
            }
            int dicCount = ReadInt(bytes , ref index);
            dic = new Dictionary<int , string>();
            for (int i = 0 ; i < dicCount ; i++)
            {
                dic.Add(ReadInt(bytes , ref index),ReadString(bytes , ref index));
            }
        }
    }
}