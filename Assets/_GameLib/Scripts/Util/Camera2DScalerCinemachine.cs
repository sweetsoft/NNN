using UnityEngine;
using Cinemachine;

public class Camera2DScalerCinemachine : MonoBehaviour
{
    //解像度に合わせて画面のサイズを自動調整

    void Awake()
    {
        var camera = GetComponent<CinemachineVirtualCamera>();

        // 開発している画面を元に縦横比取得 (縦画面) iPhone6, 6sサイズ
        float developAspect = 720.0f / 1280.0f;

        // 実機のサイズを取得して、縦横比取得
        float deviceAspect = (float)Screen.width / (float)Screen.height;

        // 実機と開発画面との対比
        float scale = deviceAspect / developAspect;

        // カメラに設定していたorthographicSizeを実機との対比でスケール
        float deviceSize = camera.m_Lens.OrthographicSize;
        // scaleの逆数
        float deviceScale = 1.0f / scale;
        // orthographicSizeを計算し直す
        camera.m_Lens.OrthographicSize = deviceSize * deviceScale;
    }
}
