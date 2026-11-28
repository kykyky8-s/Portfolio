using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class BeginCameraMove : MonoBehaviour
{
    private Animator anim;
    private UnityAction overAction;

    private void Awake()
    {
        anim = GetComponent<Animator>();
    }

    public void Play(UnityAction action)//开始面板与选择面板的英雄选择
    {
        this.overAction = action;
        anim.SetTrigger("Switch");
    }
    
    public void PlayOver()//完成后显示目标面板
    {
        overAction?.Invoke();
        overAction = null;
    }
}
