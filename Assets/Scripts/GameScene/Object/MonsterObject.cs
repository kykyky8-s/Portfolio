using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class MonsterObject : MonoBehaviour
{
    private Animator animator;
    private NavMeshAgent agent;
    private MonsterInfo monsterInfo;

    private int curHp;
    private float frontTime;//攻击冷却
    
    public bool isDead = false;
    public string resKey;

    void Awake()
    {
        agent = this.GetComponent<NavMeshAgent>();
        animator = this.GetComponent<Animator>();
    }

    public void InitInfo(MonsterInfo info)//读取并初始化信息
    {
        monsterInfo = info;
        
        resKey = info.res;
        curHp = info.hp;
        frontTime = 0;

        isDead = false;//重置死亡状态
        
        animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(info.animator);//重置状态机
        animator.Rebind();
        animator.SetBool("Dead", false);
        animator.SetBool("Run", false);
        animator.Update(0f);

        Collider[] cols = GetComponentsInChildren<Collider>(true);//开启碰撞盒
        for (int i = 0; i < cols.Length; i++) cols[i].enabled = true;

        agent.enabled = true;//重置NavMeseh
        agent.ResetPath();
        agent.Warp(transform.position);
        agent.speed = agent.acceleration = info.moveSpeed;
        agent.angularSpeed = info.roundSpeed;
        agent.isStopped = false;
    }

    public void Wound(int dmg)
    {
        if (isDead) return;

        curHp -= dmg;
        animator.SetTrigger("Wound");//受伤动画

        if( curHp <= 0 ) Dead();
        else GameDataMgr.Instance.PlaySound("Music/Wound");//播放音效
    }

    public void Dead()
    {
        isDead = true;
        agent.enabled = false;//停止移动
        animator.SetBool("Dead", true);

        Collider[] cols = GetComponentsInChildren<Collider>();//尸体不再挡枪 关掉所有受击碰撞体
        for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;
        
        GameDataMgr.Instance.PlaySound("Music/dead");//播放音效
        GameLevelMgr.Instance.AddMoney(10);//通过关卡管理器加钱
    }
    
    public void DeadEvent()//死亡动画结束事件调用方法 移除对象
    {
        GameLevelMgr.Instance.RemoveMonster(this);
        MonsterPool.Instance.Release(this);
    }
    
    public void BornOver()//出生动画结束调用的方法 
    {
        agent.SetDestination(MainTowerObject.Instance.transform.position);//朝目标移动
        animator.SetBool("Run", true);
    }

    void Update()
    {
        if (isDead) return;
        
        animator.SetBool("Run", agent.velocity != Vector3.zero);//速度为0时停止移动
        if( Vector3.Distance(this.transform.position, MainTowerObject.Instance.transform.position ) < 5 && Time.time - frontTime >= monsterInfo.atkOffset)//距离 + 攻击冷却双重判定
        {
            frontTime = Time.time;
            animator.SetTrigger("Atk");
        }
    }

    public void AtkEvent()//攻击动画攻击命中帧调用的方法
    {
        Collider[] colliders = Physics.OverlapSphere(this.transform.position + this.transform.forward + this.transform.up, 1, 1 << LayerMask.NameToLayer("MainTower"));
        GameDataMgr.Instance.PlaySound("Music/Eat");//攻击音效
        for (int i = 0; i < colliders.Length; i++)
        {
            if( MainTowerObject.Instance.gameObject == colliders[i].gameObject)
                MainTowerObject.Instance.Wound(monsterInfo.atk);
        }
    }
}
