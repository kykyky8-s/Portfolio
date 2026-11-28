using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TowerPoint : MonoBehaviour//造塔点
{
    private GameObject towerObj = null;//这个点上塔对象
    public TowerInfo nowTowerInfo = null;//这个点上塔的数据 没造过塔就是空

    public List<int> chooseIDs;//这个点能造的塔ID

    public void CreateTower(int id)//造一座塔 已经有塔就替换掉
    {
        TowerInfo info = GameDataMgr.Instance.towerInfoList[id - 1];
        //钱不够就不用造了
        if (info.money > GameLevelMgr.Instance.Money)
            return;

        GameLevelMgr.Instance.AddMoney(-info.money);//扣钱

        //之前有塔 先删掉
        if(towerObj != null)
        {
            Destroy(towerObj);
            towerObj = null;
        }
        towerObj = Instantiate(Resources.Load<GameObject>(info.res), this.transform.position, Quaternion.identity);//实例化塔对象
        towerObj.GetComponent<TowerObject>().InitInfo(info);//初始化塔

        nowTowerInfo = info;//记录当前塔的数据

        //更新界面 还能升级就显示升级按钮 满级就收起
        if(nowTowerInfo.nextLev != 0)
        {
            UIManger.Instance.GetPanel<GamePanel>().UpdateSelTower(this);
        }
        else
        {
            UIManger.Instance.GetPanel<GamePanel>().UpdateSelTower(null);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerObject>() == null) return;//只认玩家 僵尸路过不能弹面板
        //已经有满级塔 就不用再显示界面了
        if (nowTowerInfo != null && nowTowerInfo.nextLev == 0) return;
        UIManger.Instance.GetPanel<GamePanel>().UpdateSelTower(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerObject>() == null) return;//只处理玩家离开
        //传空 收起下方造塔界面
        UIManger.Instance.GetPanel<GamePanel>().UpdateSelTower(null);
    }
}
