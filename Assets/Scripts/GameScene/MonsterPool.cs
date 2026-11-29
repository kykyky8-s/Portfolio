using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MonsterPool//怪物对象池 按预制体路径分桶 避免每波Instantiate/Destroy带来的GC尖峰
{
    private static readonly MonsterPool instance = new MonsterPool();
    public static MonsterPool Instance => instance;//全局唯一

    static MonsterPool()//池容器是常驻的 换场景时必须主动清空 否则上一关的怪会被带到下一关
    {
        SceneManager.sceneLoaded += (scene, mode) => instance.Clear();
    }

    private static Transform root;
    private static readonly Dictionary<string, Stack<MonsterObject>> pools = new Dictionary<string, Stack<MonsterObject>>();

    private static Transform Root
    {
        get
        {
            if (root == null)
            {
                GameObject go = new GameObject("MonsterPool");
                Object.DontDestroyOnLoad(go);
                root = go.transform;
            }
            return root;
        }
    }

    public MonsterObject GetMonster(string res, Vector3 pos, Quaternion rot)
    {
        if (!pools.TryGetValue(res, out Stack<MonsterObject> stack))
        {
            stack = new Stack<MonsterObject>();
            pools.Add(res, stack);
        }

        MonsterObject monster = null;
        while (stack.Count > 0 && monster == null) monster = stack.Pop();//将MonsterObject弹出

        if (monster == null)//没有时创建
        {
            GameObject obj = Object.Instantiate(Resources.Load<GameObject>(res));
            monster = obj.GetComponent<MonsterObject>();
            if (monster == null) monster = obj.AddComponent<MonsterObject>();//预制体没挂脚本时兜底
        }

        monster.resKey = res;
        monster.transform.SetParent(null);//脱离容器
        //池容器在DontDestroyOnLoad场景里 只SetParent(null)的话怪还留在那个场景
        //换场景时不会被销毁 会变成没人管的残留对象 所以必须搬回当前场景
        Scene activeScene = SceneManager.GetActiveScene();
        if (monster.gameObject.scene != activeScene)
            SceneManager.MoveGameObjectToScene(monster.gameObject, activeScene);
        monster.transform.SetPositionAndRotation(pos, rot);
        monster.gameObject.SetActive(true);//激活会触发 Awake 缓存组件

        return monster;
    }

    public void Release(MonsterObject monster)//将怪物加入池子中
    {
        if (monster == null) return;
        if (!monster.gameObject.activeSelf) return;//已经在池子里了 防止重复入池

        monster.gameObject.SetActive(false);
        monster.transform.SetParent(Root);

        if (!pools.TryGetValue(monster.resKey, out Stack<MonsterObject> stack))
        {
            stack = new Stack<MonsterObject>();
            pools.Add(monster.resKey, stack);
        }
        stack.Push(monster);
    }

    public void Clear()//清空池子 换场景时调用
    {
        foreach (Stack<MonsterObject> stack in pools.Values)
        {
            while (stack.Count > 0)
            {
                MonsterObject monster = stack.Pop();
                if (monster != null) Object.Destroy(monster.gameObject);
            }
        }
        pools.Clear();

        if (root != null)//容器一起销毁 下次用时重建
        {
            Object.Destroy(root.gameObject);
            root = null;
        }
    }
}
