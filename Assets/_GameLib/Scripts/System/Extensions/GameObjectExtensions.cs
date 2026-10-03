using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public static class GameObjectExtensions
{
    /// <summary>
    /// 子オブジェクトを検索
    /// </summary>
    /// <param name="self">GameObjectインスタンス</param>
    /// <param name="name">名前</param>
    /// <param name="includeInactive">非アクティブなオブジェクトも対象か</param>
    /// <returns>子オブジェクト</returns>
    public static GameObject FindChild(this GameObject self, string name, bool includeInactive = false)
    {
        var childs = self.GetComponentsInChildren<Transform>( includeInactive );
        foreach (var transform in childs)
        {
            if (transform.name == name)
            {
                return transform.gameObject;
            }
        }
        return null;
    }

    /// <summary>
    /// 子オブジェクト全てのタグを設定
    /// </summary>
    /// <param name="self">GameObjectインスタンス</param>
    /// <param name="tag">タグ名</param>
    /// <param name="includeInactive">非アクティブなオブジェクトも対象か</param>
    public static void SetTagAllChild(this GameObject self, string tag, bool includeInactive = false)
    {
        var childs = self.GetComponentsInChildren<Transform>( includeInactive );
        foreach (var transform in childs)
        {
            transform.tag = tag;
        }
    }

    /// <summary>
    /// 子オブジェクト全てのレイヤーを設定
    /// </summary>
    /// <param name="self">GameObjectインスタンス</param>
    /// <param name="layer">レイヤー</param>
    /// <param name="includeInactive">非アクティブなオブジェクトも対象か</param>
    public static void SetLayerAllChild(this GameObject self, int layer, bool includeInactive = false)
    {
        var childs = self.GetComponentsInChildren<Transform>( includeInactive );
        foreach (var transform in childs)
        {
            transform.gameObject.layer = layer;
        }
    }

    [System.Diagnostics.Conditional("DEBUG")]
    public static void Log(this MonoBehaviour self, object o)
    {
#if SHOW_LOG
        Debug.Log(string.Format("[{0}]{1}", self.gameObject.name, o));
#endif
    }

    const int DIVNUM = 16;

    public static void DrawGizmoLineCiecle(this GameObject self, float r)
    {
        {
            var pos = self.transform.position;

            for (int i = 0; i < DIVNUM; i++)
            {
                var ang = 360.0f / DIVNUM * i;

                var x0 = Mathf.Sin(ang * Mathf.Deg2Rad) * r;
                var y0 = Mathf.Cos(ang * Mathf.Deg2Rad) * r;
                var p0 = pos + new Vector3(x0, 0.0f, y0);

                ang += 360.0f / DIVNUM;
                var x1 = Mathf.Sin(ang * Mathf.Deg2Rad) * r;
                var y1 = Mathf.Cos(ang * Mathf.Deg2Rad) * r;
                var p1 = pos + new Vector3(x1, 0.0f, y1);
                Gizmos.DrawLine(p0, p1);
            }
        }
    }


}
