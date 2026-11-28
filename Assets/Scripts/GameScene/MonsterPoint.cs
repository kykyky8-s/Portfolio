using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MonsterPoint : MonoBehaviour
{
    public int maxWave;
    public int monsterNumOneWave;
    private int waitingNum;//还有多少怪物待创建

    public List<int> monsterIDs;//记录待创建怪物的ID
    private int nowID;//当前要创建的怪物ID

    //间隔时间
    public float createOffsetTime;//单只怪物
    public float delayTime;//波与波
    public float firstDelayTime;//第一波

    void Start()
    {
        Invoke("CreateWave", firstDelayTime);

        GameLevelMgr.Instance.AddMonsterPoint(this);//记录出怪点于波数
        GameLevelMgr.Instance.UpdatgeMaxNum(maxWave);
    }

    private void CreateWave()//开始创建一波的怪物
    {
        nowID = monsterIDs[Random.Range(0, monsterIDs.Count)];//随机取得怪物ID
        waitingNum = monsterNumOneWave;//将一波怪物总数放入待创建怪物总数

        --maxWave;//先扣掉这一波 再创建 否则一波只有1只怪时会多刷一波 波数还会变成-1
        CreateMonster();

        GameLevelMgr.Instance.ChangeNowWaveNum(1);//通知关卡管理器
    }

    private void CreateMonster()
    {
        MonsterInfo info = GameDataMgr.Instance.monsterInfoList[nowID - 1];//取出怪物数据
        
        //创建预设体并初始化
        GameObject obj = Instantiate(Resources.Load<GameObject>(info.res), this.transform.position, Quaternion.identity);
        MonsterObject monsterObj = obj.AddComponent<MonsterObject>();
        monsterObj.InitInfo(info);
        
        GameLevelMgr.Instance.AddMonster(monsterObj);//记录怪物到列表中
        --waitingNum;//创建完一只怪物后 减去要创建的怪物数量1
        
        if(waitingNum != 0)
            Invoke("CreateMonster", createOffsetTime);//递归调用自己 继续创建
        else if(maxWave > 0)
            Invoke("CreateWave", delayTime);//创建完毕 等待下一波
    }
    
    public bool CheckOver() => waitingNum == 0 && maxWave == 0;//检查出怪是否结束
}
