using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameOverPanel : PanelBase
{
    public TextMeshProUGUI txtResult;
    public TextMeshProUGUI txtMoney;

    public Button btnSure;

    protected override void Start()
    {
        btnSure.onClick.AddListener(()=> {
            Time.timeScale = 1;
            UIManger.Instance.HidePanel<GameOverPanel>();
            UIManger.Instance.HidePanel<GamePanel>();
            GameLevelMgr.Instance.ClearInfo();
            SceneManager.LoadScene("BeginScene");
        });
    }

    public void InitInfo(int money, bool isWin)
    {
        if (!isWin) GameDataMgr.Instance.PlaySound("Music/GameOver");//播放失败音效
        txtResult.text = isWin ? "你活下来了，暂时的..." : "你的脑子被丧尸吃掉了！";
        txtMoney.text = "￥" + money;

        GameDataMgr.Instance.playerData.haveMoney += money;//改变玩家局外金币
        GameDataMgr.Instance.SavePlayerData();
    }

    public override void Show()
    {
        base.Show();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0;
        if (GameLevelMgr.Instance.player != null)
            GameLevelMgr.Instance.player.SetInputEnabled(false);//结算时关掉玩家输入
    }
}
