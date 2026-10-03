using UnityEngine;
using System.Collections;

public class AutoRotate : MonoBehaviour//,IBaseGameObject
{
    public Vector3 RotateSpeed;

    public bool IsUnscaledTime;

    Vector3 StartEulerRotate;
    Vector3 EulerRotate;

    public void Initialize()
    {
        EulerRotate = Vector3.zero;
    }

    // Use this for initialization
    void Start()
    {
        StartEulerRotate = transform.localEulerAngles;
        Initialize();
    }

    // Update is called once per frame
    void Update()
    {
        if (IsUnscaledTime)
        {
            EulerRotate += RotateSpeed * Time.unscaledDeltaTime;
        }
        else
        {
            EulerRotate += RotateSpeed * Time.deltaTime;
        }

        var q = Quaternion.Euler(StartEulerRotate + EulerRotate);
        transform.localRotation = q;
    }
}
