using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MusicPlay : MonoBehaviour
{
    private static MusicPlay instance;
    private AudioSource audioSource;
    public static MusicPlay Instance//饿汉式
    {
        get
        {
            if (instance == null)
            {
                GameObject obj = Instantiate(Resources.Load<GameObject>("Music/MusicPlay"));
                instance = obj.GetComponent<MusicPlay>();
            }
            return instance;
        }
    }
    
    private void Awake()
    {
        instance = this;
        audioSource = GetComponent<AudioSource>();
        
        MusicData data = GameDataMgr.Instance.musicData;
        SetMusicPlay(data.musicOpen);//设置音效原组件
        SetMusicVolume(data.musicValue);
    }

    public void SetMusicPlay(bool isnotMuted) => audioSource.mute = !isnotMuted;
    public void SetMusicVolume(float volume) => audioSource.volume = volume;
        
}
