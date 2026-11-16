using UnityEngine;
using UnityEngine.Timeline;
namespace NNN
{
    /// <summary>Timelineの一枚絵。次の入力待ち解除・Shot終了で消去する表示専用データ。</summary>
    public sealed class EventImageMarker : Marker
    {
        [Tooltip("表示する画像を直接指定。未指定ならEvent Cg Idから既存UIの画像登録を参照")]
        public Texture Image;
        [Tooltip("既存EventCgImagesのId。Imageの直接指定を優先する")]
        public string EventCgId;
    }
}
