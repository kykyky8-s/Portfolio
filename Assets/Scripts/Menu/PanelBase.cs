using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class PanelBase : MonoBehaviour
{
    private CanvasGroup canvasGroup;
    private int fadeSpeed = 10;
    [HideInInspector] public bool isShow = false;
    
    private event Action OnHide;
    
    protected virtual void Awake()//利用canvasGroup控制面板整体的淡入淡出
    {
        canvasGroup =  GetComponent<CanvasGroup>();
        if(canvasGroup == null)
            canvasGroup = this.gameObject.AddComponent<CanvasGroup>();
    }

    protected abstract void Start();

    protected virtual void Update()
    {
        //面板的淡入淡出
        if (isShow && canvasGroup.alpha != 1)
        {
            if (canvasGroup.alpha < 1)
                canvasGroup.alpha += fadeSpeed * Time.unscaledDeltaTime;
            if(canvasGroup.alpha > 1)
                canvasGroup.alpha = 1;
        }
        else if(!isShow && canvasGroup.alpha != 0)
        {
            if (canvasGroup.alpha > 0)
                canvasGroup.alpha -= fadeSpeed * Time.unscaledDeltaTime;
            if (canvasGroup.alpha <= 0)
            {
                canvasGroup.alpha = 0;
                OnHide?.Invoke();//隐藏完毕后删除面板
            }
        }
    }
    
    public virtual void Show()
    {
        isShow = true;
    }
    
    public virtual void Hide(Action OnHide)
    {
       isShow = false;
       this.OnHide = OnHide;
    }
    
}
