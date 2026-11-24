using UnityEngine;
using UnityEngine.Timeline;
namespace NNN
{
    /// <summary>表示する観察事実の参照。文章やSimulation状態は保持しない。</summary>
    public sealed class ObservationLogMarker : Marker
    {
        [TextArea(2, 5), Tooltip("内容確認用コメント。ゲーム内表示やID解決には使用しません。") ]
        public string Comment;
        [Min(0), Tooltip("このShotの観察ログ番号（0始まり）")]
        public int LogIndex;
    }
}
