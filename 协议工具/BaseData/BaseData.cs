using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;


public abstract class BaseData
{
    public abstract int GetBytesLength();

    public abstract byte[] Writing();

    /// <summary>
    /// 读取
    /// </summary>
    /// <param name="bytes">读取的数据</param>
    /// <param name="index">非内部类使用填入初始值0</param>
    public abstract void Reading(byte[] bytes, ref int index);

    #region Write Methods

    public void WriteShort(byte[] bytes, short data, ref int index)
    {
        BitConverter.GetBytes(data).CopyTo(bytes, index);
        index += sizeof(short);
    }

    public void WriteInt(byte[] bytes, int data, ref int index)
    {
        BitConverter.GetBytes(data).CopyTo(bytes, index);
        index += sizeof(int);
    }

    public void WriteLong(byte[] bytes, long data, ref int index)
    {
        BitConverter.GetBytes(data).CopyTo(bytes, index);
        index += sizeof(long);
    }

    public void WriteBool(byte[] bytes, bool data, ref int index)
    {
        BitConverter.GetBytes(data).CopyTo(bytes, index);
        index += sizeof(bool);
    }

    public void WriteFloat(byte[] bytes, float data, ref int index)
    {
        BitConverter.GetBytes(data).CopyTo(bytes, index);
        index += sizeof(float);
    }

    public void WriteString(byte[] bytes, string data, ref int index)
    {
        byte[] strBytes = Encoding.UTF8.GetBytes(data);
        int len = strBytes.Length;
        // write string byte length first, then string content
        BitConverter.GetBytes(len).CopyTo(bytes, index);
        index += sizeof(int);
        strBytes.CopyTo(bytes, index);
        index += len;
    }

    public void WriteData<T>(byte[] bytes, T data, ref int index) where T : BaseData
    {
        data.Writing().CopyTo(bytes, index);
        index += data.GetBytesLength();
    }

    #endregion

    #region Read Methods

    public short ReadShort(byte[] bytes, ref int index)
    {
        short data = BitConverter.ToInt16(bytes , index);
        index += sizeof(short);
        return data;
    }

    public int ReadInt(byte[] bytes, ref int index)
    {
        int val = BitConverter.ToInt32(bytes, index);
        index += sizeof(int);
        return val;
    }

    public long ReadLong(byte[] bytes, ref int index)
    {
        long val = BitConverter.ToInt64(bytes, index);
        index += sizeof(long);
        return val;
    }

    public bool ReadBool(byte[] bytes, ref int index)
    {
        bool val = BitConverter.ToBoolean(bytes, index);
        index += sizeof(bool);
        return val;
    }

    public float ReadFloat(byte[] bytes, ref int index)
    {
        float val = BitConverter.ToSingle(bytes, index);
        index += sizeof(float);
        return val;
    }

    public string ReadString(byte[] bytes, ref int index)
    {
        int len = BitConverter.ToInt32(bytes, index);
        index += sizeof(int);
        string val = Encoding.UTF8.GetString(bytes, index, len);
        index += len;
        return val;
    }

    public T ReadData<T>(byte[] bytes, ref int index) where T : BaseData, new()
    {
        T data = new T();
        data.Reading(bytes , ref index);
        return data;
    }

    #endregion
}

public class TestInfo : BaseData
{
    public int id;
    public string name;
    public float speed;
    public bool sex;

    public override int GetBytesLength()
    {
        int length = 0;
        length += sizeof(int);                              // id
        length += sizeof(int);                              // string length prefix
        length += Encoding.UTF8.GetBytes(name).Length;      // name content
        length += sizeof(float);                            // speed
        length += sizeof(bool);                             // sex
        return length;
    }

    public override byte[] Writing()
    {
        int index = 0;
        byte[] data = new byte[GetBytesLength()];
        WriteInt(data, id, ref index);
        WriteString(data, name, ref index);
        WriteFloat(data, speed, ref index);
        WriteBool(data, sex, ref index);
        return data;
    }

    public override void Reading(byte[] bytes, ref int index)
    {
        id = ReadInt(bytes, ref index);
        name = ReadString(bytes, ref index);
        speed = ReadFloat(bytes, ref index);
        sex = ReadBool(bytes, ref index);
    }
}


public class PlayerInfo : BaseData
{
    public short lev;
    public TestInfo test;
    public int hp;
    public string name;
    public bool sex;

    public override int GetBytesLength()
    {
        int length = 0;
        length += sizeof(short);                            // lev
        length += test.GetBytesLength();                    // test (nested)
        length += sizeof(int);                              // hp
        length += sizeof(int);                              // string length prefix
        length += Encoding.UTF8.GetBytes(name).Length;      // name content
        length += sizeof(bool);                             // sex
        return length;
    }

    public override byte[] Writing()
    {
        int index = 0;
        byte[] data = new byte[GetBytesLength()];
        WriteShort(data, lev, ref index);
        WriteData<TestInfo>(data, test, ref index);
        WriteInt(data, hp, ref index);
        WriteString(data, name, ref index);
        WriteBool(data, sex, ref index);
        return data;
    }

    public override void Reading(byte[] bytes, ref int index)
    {
        lev = ReadShort(bytes, ref index);
        test = ReadData<TestInfo>(bytes, ref index);
        hp = ReadInt(bytes, ref index);
        name = ReadString(bytes, ref index);
        sex = ReadBool(bytes, ref index);
    }
}
