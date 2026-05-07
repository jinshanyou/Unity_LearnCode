using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IHandler
{
    void Execute(SendData data);
}

public abstract class BaseHandler<T> : IHandler where T : SendData
{
    public void Execute(SendData data)
    {
        T msg = data as T;
        if (msg != null)
        {
            HandleMsg(msg);
        }
    }
    protected abstract void HandleMsg(T msg);
}
