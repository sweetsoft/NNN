using System;
using System.Collections.Generic;

    public static class EnumExtensions
    {
        /// <summary>
        /// 指定された列挙型の値の要素数を返します
        /// </summary>
        public static int GetEnumLength<T>()
        {
            return Enum.GetValues(typeof(T)).Length;
        }
    }
