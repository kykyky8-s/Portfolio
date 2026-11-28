using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIManger
{
    private static UIManger instance = new UIManger();
    public static UIManger Instance => instance;

    private Dictionary<string, PanelBase> panels = new Dictionary<string, PanelBase>();//管理创建的面板
    private Transform canvasTransform;
    
    private UIManger()
    {
        GameObject canvasObj = GameObject.Instantiate(Resources.Load<GameObject>("UI/Canvas"));
        canvasTransform = canvasObj.transform;
        GameObject.DontDestroyOnLoad(canvasObj);//创建并设置渲染面板
    }

    public T GetPanel<T>() where T : PanelBase => panels.ContainsKey(typeof(T).Name) ? panels[typeof(T).Name] as T : null;

    public T CreatePanel<T>() where T : PanelBase
    {
        var name = typeof(T).Name;
        if(panels.ContainsKey(name)) return panels[name] as T;//暂定同种面板只能有一个

        GameObject panel = GameObject.Instantiate(Resources.Load<GameObject>("UI/" + name), canvasTransform);
        
        T panelScript = panel.GetComponent<T>();
        if(panelScript == null)  
            panelScript = panel.AddComponent<T>();
        
        panelScript.Show();
        panels[name] = panelScript;
        return panelScript;
    }

    public void HidePanel<T>()  where T : PanelBase
    {
        var name = typeof(T).Name;
        if (panels.TryGetValue(name, out var panel))
        {
            panel.Hide(() =>
            {
                GameObject.Destroy(panel.gameObject);//界面隐藏之后删除
            });
            panels.Remove(name);
        }
    }
    
    public void DestroyPanel<T>() where T : PanelBase
    {
        var name = typeof(T).Name;
        if (panels.TryGetValue(name, out var panel))
        {
            GameObject.Destroy(panel.gameObject);//直接删除
            panels.Remove(name);
        }
    }
}
