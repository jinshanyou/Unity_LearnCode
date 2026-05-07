using GamePlayer;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[NetMsgID(1001)]
public class PlayerMsgHandler : BaseHandler<PlayerMsg>
{
    protected override void HandleMsg(PlayerMsg msg)
    {
        //处理传递消息
        Debug.Log(msg.GetType().Name);
    }
}
