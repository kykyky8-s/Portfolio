using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PausePanel : PanelBase
{
    [SerializeField] private Button btnSure;
    [SerializeField] private Button btnCancel;
    protected override void Start()
    {
        btnSure.onClick.AddListener(() =>
        {
            Time.timeScale = 1;
            UIManger.Instance.DestroyPanel<PausePanel>();
            UIManger.Instance.DestroyPanel<GamePanel>();
            GameLevelMgr.Instance.ClearInfo();
            SceneManager.LoadScene("BeginScene");
        });

        btnCancel.onClick.AddListener(() =>
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            UIManger.Instance.DestroyPanel<PausePanel>();
            if (GameLevelMgr.Instance.player != null)
                GameLevelMgr.Instance.player.SetInputEnabled(true);//返回游戏 恢复输入
        });
    }
    
    public override void Show()
    {
        base.Show();
        Time.timeScale = 0;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        if (GameLevelMgr.Instance.player != null)
            GameLevelMgr.Instance.player.SetInputEnabled(false);//暂停时关掉玩家输入
    }
}
