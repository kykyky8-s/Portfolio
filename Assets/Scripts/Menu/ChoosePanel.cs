using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChoosePanel : PanelBase
{
    [SerializeField]private Button startButton;
    [SerializeField]private Button backButton;
    [SerializeField]private Button leftButton;
    [SerializeField]private Button rightButton;
    [SerializeField]private Button unlockButton;
    
    [SerializeField]private new TextMeshProUGUI name;
    [SerializeField]private TextMeshProUGUI money;
    [SerializeField]private TextMeshProUGUI unlockedtext;

    private Transform heroPos;//场景位置
    private GameObject heroSelected;//当前选择的英雄
    private RoleInfo roleInfo;//信息
    private int nowIndex = 0;//索引
    
    protected override void Start()
    {
        heroPos = GameObject.Find("HeroPos").transform;//界面初始化
        money.text = "￥" + GameDataMgr.Instance.playerData.haveMoney;
        roleInfo = GameDataMgr.Instance.roleInfoList[nowIndex];
        
        startButton.onClick.AddListener(() =>//开始游戏
        {
            GameDataMgr.Instance.nowSelRole = roleInfo;

            List<SceneInfo> scenes = GameDataMgr.Instance.sceneInfoList;
            if (scenes == null || scenes.Count == 0) return;
            
            SceneInfo sceneInfo = scenes[0];//记录场景信息并切换
            AsyncOperation ao = SceneManager.LoadSceneAsync(sceneInfo.sceneName);//异步加载完成后初始化 避免GameLevelMgr丢失玩家出生点
            ao.completed += (op) =>
            {
                GameLevelMgr.Instance.InitInfo(sceneInfo);//传入场景数据 初始化玩家金币
            };
            
            UIManger.Instance.HidePanel<ChoosePanel>();
        });
        
        backButton.onClick.AddListener(() =>//界面回滚
        {
            Camera.main.GetComponent<BeginCameraMove>().Play(() =>
            {
                UIManger.Instance.CreatePanel<BeginPanel>();
            });
            UIManger.Instance.HidePanel<ChoosePanel>();
        });
        
        unlockButton.onClick.AddListener(() =>
        {
            var data = GameDataMgr.Instance.playerData;
            if(data.haveMoney >= roleInfo.lockMoney)//解锁并更新数据
            {
                data.haveMoney -= roleInfo.lockMoney;
                data.buyHero.Add(roleInfo.id);
                money.text = "￥" + data.haveMoney;
                GameDataMgr.Instance.SavePlayerData();
                UpdateLockButton();
            }
            else
            {
                UIManger.Instance.CreatePanel<TipPanel>();
            }
        });
        
        //左右切换
        leftButton.onClick.AddListener(() =>
        {
            nowIndex--;
            if(nowIndex < 0)
                nowIndex = GameDataMgr.Instance.roleInfoList.Count - 1;
            UpdateHero();
        });
        
        rightButton.onClick.AddListener(() =>
        {
            nowIndex++;
            if(nowIndex > GameDataMgr.Instance.roleInfoList.Count - 1)
                nowIndex = 0;
            UpdateHero();
        });

        UpdateHero();
    }

    private void UpdateHero()//更新场景人物
    {
        if (heroSelected != null)
        {
            Object.Destroy(heroSelected);
            heroSelected  = null;
        }
        
        roleInfo = GameDataMgr.Instance.roleInfoList[nowIndex];
        name.text = roleInfo.tips;
        heroSelected = Instantiate(Resources.Load<GameObject>(roleInfo.res), heroPos.position, heroPos.rotation);
        UpdateLockButton();
    }

    private void UpdateLockButton()//解锁或切换英雄时更新下方按钮
    {
        if(roleInfo.lockMoney > 0 && !GameDataMgr.Instance.playerData.buyHero.Contains(roleInfo.id))
        {
            startButton.gameObject.SetActive(false);
            backButton.gameObject.SetActive(false);
            unlockButton.gameObject.SetActive(true);
            unlockedtext.text = "￥" + roleInfo.lockMoney;
        }
        else
        {
            startButton.gameObject.SetActive(true);
            backButton.gameObject.SetActive(true);
            unlockButton.gameObject.SetActive(false);
        }
    }
    
    private void OnDestroy()//退出时删除角色
    {
        if (heroSelected != null) Destroy(heroSelected);
    }
}
