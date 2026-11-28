using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TowerBtn : MonoBehaviour//造塔按钮 组合控件
{
    public Image imgPic;//塔的图标

    public TextMeshProUGUI txtTip;//按键提示

    public TextMeshProUGUI txtMoney;//价格

    public void InitInfo(int id, string inputStr)//按塔ID刷新按钮显示
    {
        TowerInfo info = GameDataMgr.Instance.towerInfoList[id - 1];
        imgPic.sprite = Resources.Load<Sprite>(info.imgRes);
        txtMoney.text = "￥" + info.money;
        txtTip.text = inputStr;
        //钱不够就提示
        if (info.money > GameLevelMgr.Instance.Money)
            txtMoney.text = "金钱不足";
    }
}
