using System.Collections;
using UnityEngine;

/// <summary>
/// シングルトンクラステンプレート
/// Awakeからの呼び出しに対応版
/// </summary>
/// <typeparam name="T">対象クラス</typeparam>
public class SingletonMonoBehaviour<T> : MonoBehaviour where T : MonoBehaviour
{
    protected static T instance;

    /**
	   Returns the instance of this singleton.
	*/
    public static T Instance
    {
        get
        {
            if (instance == null)
            {
                instance = (T)FindObjectOfType(typeof(T));

                if (instance == null)
                {
//                    Debug.LogWarning( typeof( T ) + " をアタッチしているGameObjectはありません" );
                }
            }

            return instance;
        }
    }

    protected virtual void Awake()
    {
        if (this != Instance)
        {
            Destroy(this.gameObject);
        }
        else
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    public static void DestroyInstance()
    {
        if (instance != null)
        {
            Destroy(instance.gameObject);
            instance = null;
        }
    }

    protected virtual void OnDestroy()
    {
//      instance = null;
    }
}
