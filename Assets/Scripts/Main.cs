using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Main : MonoBehaviour
{
    
    void Awake()
    {
        _ = MusicPlay.Instance;
    }
    
    void Start()
    {
        //从游戏场景退回来时鼠标还是锁定的,这里解锁,否则菜单点不动
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        UIManger.Instance.CreatePanel<BeginPanel>();
    }
    
}
