using System.Collections.Generic;
using UnityEngine;

public class HumanActorView : MonoBehaviour
{
    [SerializeField]
    SteppedAnimator SteppedAnimator;

    public Transform LookTarget;
    
    public void Play(string stateName, int layer = 0)
    {
        this.SteppedAnimator.Play(stateName, layer);
    }

    public void SetTrigger(string parameterName)
    {
        this.SteppedAnimator.SetTrigger(parameterName);
    }
}
