using UnityEngine;

public class Camera2DScaler : MonoBehaviour
{
    //解像度に合わせて画面のサイズを自動調整

    [Header("編集時のスクリーン横サイズ")]
    [SerializeField]
    float EditScreenWidth = 720.0f;

    [Header("編集時のスクリーン縦サイズ")]
    [SerializeField]
    float EditScreenHeight = 1280.0f;

    void Awake()
    {
        var camera = GetComponent<Camera>();

        // 開発している画面を元に縦横比取得 (縦画面) iPhone6, 6sサイズ
        float developAspect = EditScreenWidth / EditScreenHeight;

        // 実機のサイズを取得して、縦横比取得
        float deviceAspect = (float)Screen.width / (float)Screen.height;

        // 実機と開発画面との対比
        float scale = deviceAspect / developAspect;

        // カメラに設定していたorthographicSizeを実機との対比でスケール
        float deviceSize = camera.orthographicSize;
        // scaleの逆数
        float deviceScale = 1.0f / scale;
        // orthographicSizeを計算し直す
        camera.orthographicSize = deviceSize * deviceScale;
    }
}
