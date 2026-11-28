using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TowerObject : MonoBehaviour
{
    public Transform head;//炮塔头部
    public Transform gunPoint;//开火点
    private float roundSpeed = 20;
    
    private TowerInfo info;//炮台数据

    private List<MonsterObject> targetObjs = new List<MonsterObject> { null };//攻击目标 单体取[0]
    private float nowTime;//冷却时间

    private Vector3 monsterPos;//怪物位置

    public void InitInfo(TowerInfo info) => this.info = info;
    void Update()
    {
        if (info.atkType == 1)//单体攻击逻辑
        {
            //没有目标 或者 目标死亡 或者 目标超出攻击距离 切换新的攻击目标
            if( targetObjs[0] == null || targetObjs[0].isDead || 
                Vector3.Distance(this.transform.position, targetObjs[0].transform.position) > info.atkRange)
            {
                targetObjs[0] = GameLevelMgr.Instance.FindMonster(this.transform.position, info.atkRange);
            }

            if (targetObjs[0] == null) return;//没有攻击对象 不旋转

            monsterPos = targetObjs[0].transform.position;
            monsterPos.y = head.position.y;//炮台上下不转
            head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(monsterPos - head.position), roundSpeed * Time.deltaTime);//旋转
            
            if( Vector3.Angle(head.forward, monsterPos - head.position) < 5 && Time.time - nowTime >= info.offsetTime )//夹角小于一定角度 且 冷区时间到
            {
                //射击
                targetObjs[0].Wound(info.atk);
                GameDataMgr.Instance.PlaySound("Music/Tower");
                GameObject effObj = Instantiate(Resources.Load<GameObject>(info.eff), gunPoint.position, gunPoint.rotation);
                Destroy(effObj, 0.2f);
                nowTime = Time.time;
            }
        }
        else//群体攻击逻辑
        {
            //无旋转            
            targetObjs = GameLevelMgr.Instance.FindMonsters(this.transform.position, info.atkRange);
            if( targetObjs.Count > 0 && Time.time - nowTime >= info.offsetTime)
            {
                //攻击
                GameObject effObj = Instantiate(Resources.Load<GameObject>(info.eff), gunPoint.position, gunPoint.rotation);
                Destroy(effObj, 0.2f);
                for (int i = 0; i < targetObjs.Count; i++)
                {
                    targetObjs[i].Wound(info.atk);
                }
                nowTime = Time.time;
            }
        }
    }
}
