using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/**
 *  FileName    :   ListShuffle.cs
 *  Description :   リストの内容をシャッフルする拡張メゾット
 *
 *  Copyright 2023 H.Nakata All rights reserved.
 */

namespace System.Collections.Generic
{
    public static class ListExtensions
    {

        public static T Fast<T>(this List<T> list)
        {
            if (list.Count > 0)
            {
                return list[0];
            }

            return default;
        }

        public static T Last<T>(this List<T> list)
        {
            if (list.Count > 0)
            {
                return list[list.Count-1];
            }

            return default;
        }

        /// <summary>
        /// リスト内のランダムな要素を取得
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="list"></param>
        /// <returns></returns>
        public static T Random<T>(this List<T> list)
        {
            var index = UnityEngine.Random.Range(0, list.Count);
            return list[index];
        }

        /// <summary>
        /// リストの中身をシャッフルする
        /// </summary>
        public static void Shuffle<T>(this List<T> list)
        {
            var nlist = list.Select(i => i)
                .OrderBy(i => Guid.NewGuid()).ToList();

            for (var i = 0; i < nlist.Count; i++)
            {
                if (i < list.Count)
                {
                    list[i] = nlist[i];
                }
            }
        }

    }
}