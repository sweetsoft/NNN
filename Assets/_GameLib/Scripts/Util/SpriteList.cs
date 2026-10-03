using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SpriteList : MonoBehaviour
{
    public Image Target;

    public SpriteRenderer TargetSprite;

    public int  Index;
    public List<Sprite> Sprites = new List<Sprite>();

    int _Index = -1;

    private void Update()
    {
        if (_Index != Index)
        {
            SetImage(Index);
        }
    }

    void SetImage(int index)
    {
        if (index < 0)
        {
            if (null != this.Target)
            {
                this.Target.gameObject.SetActive(false);
            }

            if (null != this.TargetSprite)
            {
                TargetSprite.gameObject.SetActive(false);
            }
        }
        else
        {
            var sp = Sprites[index];
            if (null != this.Target)
            {
                this.Target.gameObject.SetActive(sp != null);
                this.Target.sprite = sp;
            }

            if (null != this.TargetSprite)
            {
                this.TargetSprite.gameObject.SetActive(sp != null);
                TargetSprite.sprite = sp;
            }
        }
    }
}
