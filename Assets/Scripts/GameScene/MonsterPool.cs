using System.Collections.Generic;
using UnityEngine;

public class MonsterPool//怪物对象池 按预制体路径分桶 避免每波Instantiate/Destroy带来的GC尖峰
{
    private static readonly MonsterPool instance = new MonsterPool();
    public static MonsterPool Instance => instance;//全局唯一
    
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
        monster.transform.SetPositionAndRotation(pos, rot);
        monster.gameObject.SetActive(true);//激活会触发 Awake 缓存组件

        return monster;
    }

    public void Release(MonsterObject monster)//将怪物加入池子中
    {
        if (monster == null) return;

        monster.gameObject.SetActive(false);
        monster.transform.SetParent(Root);

        if (!pools.TryGetValue(monster.resKey, out Stack<MonsterObject> stack))
        {
            stack = new Stack<MonsterObject>();
            pools.Add(monster.resKey, stack);
        }
        stack.Push(monster);
    }
    
}
