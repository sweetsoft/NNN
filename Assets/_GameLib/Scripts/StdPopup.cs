using DG.Tweening;

//using SolitaireFish;

using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

public class StdPopup : MonoBehaviour
{
    [SerializeField]
    GameObject Contents;

    [SerializeField]
    GameObject InputMask;

    [SerializeField]
    List<Button> ButtonList;

    [SerializeField]
    public bool AutoButtonDisable = true;

    private void Awake()
    {
        foreach (var button in ButtonList)
        {
            button.onClick.AddListener(OnClickButton);
        }
    }

    protected void OnClickButton()
    {
//        SoundManager.Instance.PlaySound(SoundId.BUTTON_CLICK);

        if (AutoButtonDisable)
        {
            DisableButton();
        }
    }

    public void EnableButton()
    {
        InputMask.SetActive(false);

        foreach (var button in ButtonList)
        {
            button.interactable = true;
        }
    }

    protected void DisableButton()
    {
        InputMask.SetActive(true);

        foreach (var button in ButtonList)
        {
            button.interactable = false;
        }
    }

    public virtual void Open(Action callback)
    {
        DisableButton();

        this.gameObject.SetActive(true);

        Contents.transform.localScale = Vector3.zero;
        Contents.transform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack).SetUpdate(true).OnComplete(() =>
        {
            EnableButton();
            callback.Call();
        });
    }

    public virtual void Close(Action callback)
    {
        DisableButton();

        Contents.transform.DOScale(Vector3.zero, 0.5f).SetEase(Ease.InBack).SetUpdate(true).OnComplete(() =>
        {
            this.gameObject.SetActive(false);
            callback.Call();
        });
    }
}
