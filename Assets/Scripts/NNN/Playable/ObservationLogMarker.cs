using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Timeline;
namespace NNN
{
    /// <summary>ログの固定IDを参照。旧番号は既存Asset移行のためだけに保持。</summary>
    public sealed class ObservationLogMarker : Marker
    {
        public bool Enabled = true;
        [TextArea(2, 5), Tooltip("編集用メモ。ログ・台詞の内容確認用で、ゲーム内表示やID解決には使用しません。") ]
        public string Comment;
        [Tooltip("台本の観察ログID。例: D01_SATO_RETURN_HOME")]
        public string LogId;
        [HideInInspector] public int LogIndex;
        public int ResolveIndex(IList<ObservationLogEntry> logs)
        {
            if (string.IsNullOrEmpty(LogId)) return LogIndex; // 未移行Asset互換
            int found = -1;
            for (int i = 0; i < logs.Count; i++)
                if (logs[i].LogId == LogId) { if (found >= 0) return -1; found = i; }
            return found; // 不明・重複IDは番号へ戻さず表示を拒否
        }
    }
}
