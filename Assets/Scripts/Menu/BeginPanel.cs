using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BeginPanel : PanelBase
{
    
    [SerializeField] private Button startButton;
    [SerializeField] private Button settingButton;
    [SerializeField] private Button aboutButton;
    [SerializeField] private Button closeButton;
    
    protected override void Start()
    {
        startButton.onClick.AddListener(()=>
        {
            Camera.main.GetComponent<BeginCameraMove>().Play(() =>
            {
                UIManger.Instance.CreatePanel<ChoosePanel>();
            });
            UIManger.Instance.HidePanel<BeginPanel>();
        });
        
        settingButton.onClick.AddListener(() =>
        {
            UIManger.Instance.CreatePanel<SettingPanel>();
            UIManger.Instance.HidePanel<BeginPanel>();
        });
        
        aboutButton.onClick.AddListener(() =>
        {
            UIManger.Instance.CreatePanel<AboutPanel>();
        });
        
        closeButton.onClick.AddListener(() =>
        {
            Application.Quit();
        });
    }
}
