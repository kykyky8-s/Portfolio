using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SettingPanel : PanelBase
{
    [SerializeField] private  Button closeButton;
    [SerializeField] private Slider sliderMusic;
    [SerializeField] private Slider sliderSound;
    [SerializeField] private Toggle togMusic;
    [SerializeField] private Toggle togSound;

    protected override void Start()
    {
        Init();//将读取数据显示到面板上
        
        closeButton.onClick.AddListener(() =>
        {
            GameDataMgr.Instance.SaveMusicData();//关闭时将数据写入硬盘中
            UIManger.Instance.CreatePanel<BeginPanel>();
            UIManger.Instance.HidePanel<SettingPanel>();
        });
        
        togMusic.onValueChanged.AddListener((b) =>//改变播放器与数据
        {
            MusicPlay.Instance.SetMusicPlay(b);
            GameDataMgr.Instance.musicData.musicOpen = b;
        });
        
        togSound.onValueChanged.AddListener((b) =>
        {
            //音效开关。。。
            GameDataMgr.Instance.musicData.soundOpen = b;
        });
        
        sliderMusic.onValueChanged.AddListener((v) =>
        {
            MusicPlay.Instance.SetMusicVolume(v);
            GameDataMgr.Instance.musicData.musicValue = v;
        });
        
        sliderSound.onValueChanged.AddListener((v) =>
        {
            //音效改变。。。
            GameDataMgr.Instance.musicData.soundValue = v;
        });
    }

    void Init()
    {   
        var data = GameDataMgr.Instance.musicData;
        
        togMusic.isOn = data.musicOpen;
        togSound.isOn = data.soundOpen;
        sliderMusic.value = data.musicValue;
        sliderSound.value = data.soundValue;
    }

}
