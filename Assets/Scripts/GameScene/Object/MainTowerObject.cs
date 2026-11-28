using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MainTowerObject : MonoBehaviour
{
    private int hp;
    private int maxHp;
    private bool isDead;

    private static MainTowerObject instance;
    public static MainTowerObject Instance => instance;

    private void Awake()
    {
        instance = this;
    }
    
    public void UpdateHp(int hp, int maxHP)
    {
        this.hp = hp;
        this.maxHp = maxHP;

        UIManger.Instance.GetPanel<GamePanel>().UpdateTowerHp(hp, maxHP);//更新游戏面板血量
    }

    public void Wound(int dmg)
    {
        if (isDead) return;
        hp -= dmg;
        
        if( hp <= 0 )
        {
            hp = 0; isDead = true;
            GameOverPanel panel = UIManger.Instance.CreatePanel<GameOverPanel>();
            panel.InitInfo((int)(GameLevelMgr.Instance.Money * 0.5f), false);//得到一半奖励
        }
        
        UpdateHp(hp, maxHp);
    }

    private void OnDestroy()
    {
        instance = null;
    }
}
