using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace GameLib
{
    public class UnityUtil
    {
        public static int StringToHash(string str)
        {
            return Animator.StringToHash(str);
        }

        public static Vector2Int GetGameViewResolution()
        {
#if UNITY_EDITOR
            return GetGameViewResolutionEditor();

#else
            return new Vector2Int(Screen.width, Screen.height);
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// Game View の解像度を取得する (戻値：Vector2Int 型)
        /// </summary>
        /// <returns>x = width, y = height</returns>
        static Vector2Int GetGameViewResolutionEditor()
            {
                var res = UnityStats.screenRes.Split('x');  //"1920x1080" 等
                return new Vector2Int(int.Parse(res[0]), int.Parse(res[1]));
            }
#endif
    }
}