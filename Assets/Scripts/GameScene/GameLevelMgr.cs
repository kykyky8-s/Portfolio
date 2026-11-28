using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameLevelMgr
{
    private static GameLevelMgr instance = new GameLevelMgr();
    public static GameLevelMgr Instance => instance;

    public PlayerObject player;

    private int nowWaveNum = 0;//当前还有多少波怪物
    private int maxWaveNum = 0;//一共有多少波怪物

    private int money = 0;//当前关卡内持有的金钱
    public int Money => money;//当前金币 外部只读
    
    private List<MonsterPoint> points = new List<MonsterPoint>();//出怪点
    private List<MonsterObject> monsterList = new List<MonsterObject>();//当前场景上怪物的列表

    private GameLevelMgr() { }
    
    public void InitInfo(SceneInfo info)//初始化游戏
    {
        UIManger.Instance.CreatePanel<GamePanel>();//显示游戏界面
        
        RoleInfo roleInfo = GameDataMgr.Instance.nowSelRole;//获取之前记录的当前选中的玩家数据
        Transform heroPos = GameObject.Find("HeroBornPos").transform;
        GameObject heroObj = GameObject.Instantiate(Resources.Load<GameObject>(roleInfo.res), heroPos.position, heroPos.rotation);//实例化玩家
        player = heroObj.GetComponent<PlayerObject>(); player.enabled = true;//开启脚本
        player.InitPlayerInfo(roleInfo.atk);//玩家脚本初始化
        InitMoney(info.money);//初始化当前关卡的局内金钱
        
        Camera.main.GetComponent<CameraMove>().SetTarget(heroObj.transform);
        MainTowerObject.Instance.UpdateHp(info.towerHp, info.towerHp);//初始化中央保护区域的血量
    }
    
    //金钱相关
    public void InitMoney(int money)//金钱初始化
    {
        this.money = money;
        UpdateMoney();
    }
    public void AddMoney(int money)//提供给外部加钱/扣钱的方法
    {
        this.money += money;
        UpdateMoney();
    }
    private void UpdateMoney()// 更新界面上钱的数量
    {
        GamePanel panel = UIManger.Instance.GetPanel<GamePanel>();
        if (panel != null) panel.UpdateMoney(money);//面板可能还没创建或已经销毁 做个保护
    }
    
    //更新游戏界面波数相关
    public int MaxWaveNum => maxWaveNum;//本关一共有多少波
    public int NowWaveNum//当前还有多少波没出 取各出怪点里剩得最少的那个
    {
        get
        {
            int min = int.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                if (points[i] == null) continue;//出怪点已经被销毁 跳过
                if (points[i].maxWave < min) min = points[i].maxWave;
            }
            return min == int.MaxValue ? 0 : min;
        }
    }

    public void UpdatgeMaxNum(int num)//出怪点启动时上报自己有多少波
    {
        if (num > maxWaveNum) maxWaveNum = num;//几个出怪点波数一样 取一个就行
        nowWaveNum = NowWaveNum;
        UpdateWaveUI();
    }
    public void ChangeNowWaveNum(int num)//每出一波调用一次 剩余波数从出怪点上实时读
    {
        nowWaveNum = NowWaveNum;
        UpdateWaveUI();
    }
    private void UpdateWaveUI()
    {
        GamePanel panel = UIManger.Instance.GetPanel<GamePanel>();
        if (panel != null) panel.UpdateWaveNum(nowWaveNum, maxWaveNum);//面板可能还没创建 做个保护
    }
    
    //怪物管理
    public void AddMonsterPoint(MonsterPoint point) => points.Add(point);//添加出怪点
    public void AddMonster(MonsterObject obj) => monsterList.Add(obj);//添加怪物到列表中
    public void RemoveMonster(MonsterObject obj)
    {
        monsterList.Remove(obj);//死亡时将怪物从列表中移除
        if(GameLevelMgr.Instance.CheckOver()) GameOver();//如果此时没有怪物 游戏结束
    }
    
    //防御塔攻击
    public MonsterObject FindMonster(Vector3 pos, int range)//射程内的单个怪物
    {
        for (int i = 0; i < monsterList.Count; i++)
        {
            if( !monsterList[i].isDead && Vector3.Distance(pos, monsterList[i].transform.position) <= range)
            {
                return monsterList[i];
            }
        }
        return null;
    }
    public List<MonsterObject> FindMonsters(Vector3 pos, int range)//射程内的多个怪物
    {
        List<MonsterObject> list = new List<MonsterObject>();
        for (int i = 0; i < monsterList.Count; i++)
        {
            if (!monsterList[i].isDead && Vector3.Distance(pos, monsterList[i].transform.position) <= range)
            {
                list.Add(monsterList[i]);
            }
        }
        return list;
    }
    
    //关卡整体
    public bool CheckOver()//检查游戏是否结束
    {
        for (int i = 0; i < points.Count; i++)
        {
            if (!points[i].CheckOver()) return false;//怪物出完
        }
        if (monsterList.Count > 0) return false;//场景中无怪

        return true;
    }
    public void GameOver()//游戏结束
    {
        GameOverPanel panel = UIManger.Instance.CreatePanel<GameOverPanel>();//显示结束界面
        panel.InitInfo(Money, true);
    }
    public void ClearInfo()//游戏结束界面中清空当前关卡记录的数据
    {
        points.Clear();
        monsterList.Clear();
        nowWaveNum = maxWaveNum = 0;
        money = 0;
        player = null;
    }
}
