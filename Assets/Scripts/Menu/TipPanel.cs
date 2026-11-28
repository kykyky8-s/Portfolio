using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TipPanel : PanelBase
{
    [SerializeField] private TextMeshProUGUI tipInfo;
    [SerializeField] private Button btnSure;

    protected override void Start()
    {
        btnSure.onClick.AddListener(() =>
        {
            UIManger.Instance.HidePanel<TipPanel>();
        });
    }

    public void UpdateTipInfo(string info) => tipInfo.text = info;
        
}
