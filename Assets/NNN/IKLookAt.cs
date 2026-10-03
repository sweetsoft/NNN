using UnityEngine;
using System.Collections;

public class IKLookAt : MonoBehaviour
{
    private Animator avator;
    public Transform lookAtObj = null;

    [SerializeField, Range(0, 1)]
    private float lookAtWeight = 1.0f;
    /// <summary>イベント演出から視線IKを切り替える。0ならアニメーション本来の姿勢を使う。</summary>
    public float LookAtWeight
    {
        get => lookAtWeight;
        set => lookAtWeight = Mathf.Clamp01(value);
    }
    [SerializeField, Range(0, 1)]
    private float bodyWeight = 0.4f;
    [SerializeField, Range(0, 1)]
    private float headWeight = 0.7f;
    [SerializeField, Range(0, 1)]
    private float eyesWeight = 0.5f;
    [SerializeField, Range(0, 1)]
    private float clampWeight = 0.5f;

    // Use this for initialization
    void Start()
    {
        avator = GetComponent<Animator>();
        if (lookAtObj == null)
        {
//          lookAtObj = Camera.main.transform;
        }
    }

    void OnAnimatorIK(int layorIndex)
    {
        if (avator)
        {
            avator.SetLookAtWeight(lookAtObj != null ? lookAtWeight : 0f, bodyWeight, headWeight, eyesWeight, clampWeight);
            if (lookAtObj != null && lookAtWeight > 0f) avator.SetLookAtPosition(lookAtObj.position);
        }
    }
}
