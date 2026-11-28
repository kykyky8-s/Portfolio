using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GamePanel : PanelBase//游戏主界面
{
    public TextMeshProUGUI txtHPInfo;//血量数值 例如 100/100
    public RectTransform imgHP;//血条填充 靠改宽度表现血量比例

    public TextMeshProUGUI txtWave;//剩余波数
    public TextMeshProUGUI txtWaveInfo;//波数文字
    public TextMeshProUGUI txtMoney;//金币数量
    public TextMeshProUGUI txtMoneyInfo;//金币文字

    private float hpBarWidth;//血条原始宽度
    private bool hpBarCached;
    private bool towerUICached;

    public Transform botTrans;//下方造塔控件的父对象 用来控制显隐
    public List<TowerBtn> towerBtns = new List<TowerBtn>();//管理 3 个造塔按钮
    private TowerPoint nowSelTowerPoint;//当前进入/选中的造塔点
    private bool checkInput;//是否检测造塔输入的按键

    [Header("造塔按键")]
    [SerializeField] private Key towerKey1 = Key.Digit1;//建第 1 种塔
    [SerializeField] private Key towerKey2 = Key.Digit2;//建第 2 种塔
    [SerializeField] private Key towerKey3 = Key.Digit3;//建第 3 种塔
    [SerializeField] private Key upgradeKey = Key.Space;//升级当前塔

    protected override void Start()
    {
        //预制体里没接线时按名字兜底找一遍 避免空引用
        if (txtHPInfo == null) txtHPInfo = FindComponent<TextMeshProUGUI>("txtHPInfo");
        CacheHpBar();
        CacheTowerUI();

        //面板如果比出怪点晚创建 这里先把当前波数补上
        if (GameLevelMgr.Instance.MaxWaveNum > 0)
            UpdateWaveNum(GameLevelMgr.Instance.NowWaveNum, GameLevelMgr.Instance.MaxWaveNum);

        //一开始隐藏下方的造塔 UI
        if (botTrans != null)
            botTrans.gameObject.SetActive(false);
    }

    //第一次用到血条时记录它的原始宽度
    //关卡初始化会在面板 Start 之前就调 UpdateTowerHp 所以不能只在 Start 里算
    private void CacheHpBar()
    {
        if (hpBarCached) return;

        if (imgHP == null)
        {
            Transform t = FindDeep(transform, "ImgHP");
            if (t != null) imgHP = t as RectTransform;
        }

        if (imgHP != null)
            hpBarWidth = imgHP.sizeDelta.x;

        hpBarCached = true;
    }

    //第一次用到造塔 UI 时把下方三个按钮找齐
    //预制体里只要有名为 Bot 的节点 TowerBtn 就会自动收集并按从左到右排序
    private void CacheTowerUI()
    {
        if (towerUICached) return;

        if (botTrans == null)
            botTrans = FindDeep(transform, "Bot");

        if (botTrans != null && towerBtns.Count == 0)
        {
            TowerBtn[] btns = botTrans.GetComponentsInChildren<TowerBtn>(true);
            //按 x 坐标左到右排序 保证顺序是 数字键1/2/3
            System.Array.Sort(btns, (a, b) =>
            {
                RectTransform ra = a.transform as RectTransform;
                RectTransform rb = b.transform as RectTransform;
                float xa = ra != null ? ra.anchoredPosition.x : 0f;
                float xb = rb != null ? rb.anchoredPosition.x : 0f;
                return xa.CompareTo(xb);
            });
            towerBtns.AddRange(btns);
        }

        towerUICached = true;
    }

    //更新安全区域血量
    public void UpdateTowerHp(int hp, int maxHP)
    {
        if (maxHP <= 0) maxHP = 1;
        if (hp < 0) hp = 0;

        if (txtHPInfo == null) txtHPInfo = FindComponent<TextMeshProUGUI>("txtHPInfo");
        CacheHpBar();

        if (txtHPInfo != null)
            txtHPInfo.text = hp + "/" + maxHP;

        //更新血条的长度
        if (imgHP != null)
            imgHP.sizeDelta = new Vector2(hpBarWidth * Mathf.Clamp01((float)hp / maxHP), imgHP.sizeDelta.y);
    }

    //更新剩余波数
    public void UpdateWaveNum(int nowNum, int maxNum)
    {
        if (txtWave != null)
            txtWave.text = nowNum + "/" + maxNum;
    }

    //更新金币数量
    public void UpdateMoney(int money)
    {
        if (txtMoney != null)
            txtMoney.text = "￥" + money;
    }

    //更新当前选中造塔点的界面显示
    public void UpdateSelTower(TowerPoint point)
    {
        CacheTowerUI();

        nowSelTowerPoint = point;//根据造塔点的信息 决定界面显示什么

        //传空 说明离开了造塔点
        if (nowSelTowerPoint == null)
        {
            checkInput = false;
            //隐藏下方造塔按钮
            if (botTrans != null)
                botTrans.gameObject.SetActive(false);
        }
        else
        {
            checkInput = true;
            //显示下方造塔按钮
            if (botTrans != null)
                botTrans.gameObject.SetActive(true);

            //还没造过塔 显示 3 个可选塔
            if (nowSelTowerPoint.nowTowerInfo == null)
            {
                for (int i = 0; i < towerBtns.Count && i < nowSelTowerPoint.chooseIDs.Count; i++)
                {
                    if (towerBtns[i] == null) continue;
                    towerBtns[i].gameObject.SetActive(true);
                    towerBtns[i].InitInfo(nowSelTowerPoint.chooseIDs[i], "数字键" + (i + 1));
                }
            }
            //已经造过塔 只显示升级按钮
            else
            {
                for (int i = 0; i < towerBtns.Count; i++)
                {
                    if (towerBtns[i] == null) continue;
                    towerBtns[i].gameObject.SetActive(false);
                }

                if (towerBtns.Count > 1 && towerBtns[1] != null)
                {
                    towerBtns[1].gameObject.SetActive(true);
                    towerBtns[1].InitInfo(nowSelTowerPoint.nowTowerInfo.nextLev, "空格键");
                }
            }
        }
    }

    protected override void Update()
    {
        base.Update();

        if (Time.timeScale == 0f) return;//暂停时不响应造塔按键

        //主要用来处理造塔点的键盘输入
        if (!checkInput || nowSelTowerPoint == null)
            return;

        Keyboard kb = Keyboard.current;//没有键盘的纯触屏设备 直接跳过
        if (kb == null) return;

        //没造过塔 检测 1 2 3 去建塔
        if (nowSelTowerPoint.nowTowerInfo == null)
        {
            if (kb[towerKey1].wasPressedThisFrame)
                nowSelTowerPoint.CreateTower(nowSelTowerPoint.chooseIDs[0]);
            else if (kb[towerKey2].wasPressedThisFrame)
                nowSelTowerPoint.CreateTower(nowSelTowerPoint.chooseIDs[1]);
            else if (kb[towerKey3].wasPressedThisFrame)
                nowSelTowerPoint.CreateTower(nowSelTowerPoint.chooseIDs[2]);
        }
        //造过塔 检测空格键去升级
        else
        {
            if (kb[upgradeKey].wasPressedThisFrame)
                nowSelTowerPoint.CreateTower(nowSelTowerPoint.nowTowerInfo.nextLev);
        }
    }

    //在自身层级下按名字找组件(不区分大小写) 找不到返回空
    private T FindComponent<T>(string objName) where T : Component
    {
        Transform t = FindDeep(transform, objName);
        return t != null ? t.GetComponent<T>() : null;
    }

    //按名字递归查找子物体(不区分大小写)
    private static Transform FindDeep(Transform root, string objName)
    {
        if (root == null) return null;
        if (string.Equals(root.name, objName, System.StringComparison.OrdinalIgnoreCase))
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform t = FindDeep(root.GetChild(i), objName);
            if (t != null) return t;
        }
        return null;
    }
}
