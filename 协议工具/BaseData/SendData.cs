using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SendData : BaseData
{

    public virtual int GetId()
    {
        return 0;
    }


    public override int GetBytesLength()
    {
        throw new System.NotImplementedException();
    }

    public override void Reading(byte[] bytes, ref int index)
    {
        throw new System.NotImplementedException();
    }

    public override byte[] Writing()
    {
        throw new System.NotImplementedException();
    }
}



