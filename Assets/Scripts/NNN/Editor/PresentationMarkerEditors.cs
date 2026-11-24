using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Timeline;

namespace NNN.Editor
{
    /// <summary>
    /// Timeline上だけの表示。小さい表示でも色だけに依存せず、書類・吹き出し・×・一時停止で識別する。
    /// Markerの時刻、選択範囲、再生処理は変更しない。
    /// </summary>
    public abstract class PresentationMarkerEditor : MarkerEditor
    {
        protected abstract Color Tint { get; }
        protected abstract string Title { get; }
        protected abstract int Symbol { get; }
        protected virtual string Details(IMarker marker) => "";
        public override MarkerDrawOptions GetMarkerOptions(IMarker marker)
        {
            return new MarkerDrawOptions { tooltip = $"{Title}  ({marker.time:0.###} s)\n{Details(marker)}" };
        }

        public override void DrawOverlay(IMarker marker, MarkerUIStates uiState, MarkerOverlayRegion region)
        {
            var r = region.markerRegion;
            if (r.width < 4 || r.height < 4) return;
            // 選択時は白枠を残す。GUI色を変更せず他のTimeline描画へ影響させない。
            bool selected = (uiState & MarkerUIStates.Selected) != 0;
            EditorGUI.DrawRect(r, selected ? Color.white : new Color(.08f, .09f, .11f));
            var inner = new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2);
            EditorGUI.DrawRect(inner, Tint);
            float size = Mathf.Min(12, Mathf.Min(r.width - 4, r.height - 4));
            var icon = new Rect(r.center.x - size / 2, r.center.y - size / 2, size, size);
            // 正規化した座標で描き、EditorのDPI設定にも追従する。
            void Box(float x, float y, float w, float h, Color c) =>
                EditorGUI.DrawRect(new Rect(icon.x + x * size, icon.y + y * size, w * size, h * size), c);
            var ink = Color.white;
            if (Symbol == 0) // 書類
            {
                Box(.12f, .05f, .76f, .9f, ink);
                for (int i = 0; i < 3; i++) Box(.27f, .23f + i * .23f, .46f, .1f, Tint);
            }
            else if (Symbol == 1) // 吹き出し
            {
                Box(.05f, .1f, .9f, .6f, ink);
                Box(.18f, .7f, .22f, .22f, ink);
                Box(.2f, .25f, .6f, .1f, Tint);
                Box(.2f, .45f, .4f, .1f, Tint);
            }
            else if (Symbol == 2) // 消去 ×
            {
                for (int i = 0; i < 5; i++)
                {
                    float t = .1f + .16f * i;
                    Box(t, t, .2f, .2f, ink);
                    Box(.74f - .16f * i, t, .2f, .2f, ink);
                }
            }
            else if (Symbol == 4) // 額入りの一枚絵
            {
                Box(.05f, .1f, .9f, .8f, ink);
                Box(.15f, .2f, .7f, .6f, Tint);
                Box(.23f, .55f, .3f, .2f, ink);
                Box(.43f, .4f, .3f, .35f, ink);
                Box(.23f, .28f, .14f, .14f, ink);
            }
            else // 入力待ち ||
            {
                Box(.15f, .1f, .24f, .8f, ink);
                Box(.61f, .1f, .24f, .8f, ink);
            }
        }
    }

    [CustomTimelineEditor(typeof(EventImageMarker))]
    public sealed class EventImageMarkerEditor : PresentationMarkerEditor
    {
        protected override Color Tint => new Color(.64f, .28f, .78f);
        protected override string Title => "Event Image / 一枚絵";
        protected override int Symbol => 4;
        protected override string Details(IMarker marker)
        {
            var image = (EventImageMarker)marker;
            return $"画像: {image.Image?.name ?? image.EventCgId}\n消去: 次のInputWait解除";
        }
    }

    [CustomTimelineEditor(typeof(ObservationLogMarker))]
    public sealed class ObservationLogMarkerEditor : PresentationMarkerEditor
    {
        protected override Color Tint => new Color(.12f, .43f, .8f);
        protected override string Title => "Observation Log / 観察ログ";
        protected override int Symbol => 0;
        protected override string Details(IMarker marker) => $"Log Index: {((ObservationLogMarker)marker).LogIndex}\n{((ObservationLogMarker)marker).Comment}";
    }

    [CustomTimelineEditor(typeof(HumanLineMarker))]
    public sealed class HumanLineMarkerEditor : PresentationMarkerEditor
    {
        protected override Color Tint => new Color(.12f, .57f, .34f);
        protected override string Title => "Human Line / 台詞";
        protected override int Symbol => 1;
        protected override string Details(IMarker marker)
        {
            var line = (HumanLineMarker)marker;
            string end = line.EndMode == HumanLineEndMode.InputWaitReleased ? "次のInputWait解除" :
                line.EndMode == HumanLineEndMode.ExplicitClear ? "明示Clear" : $"{line.DurationSeconds:0.##}秒（0は保持）";
            return $"Line ID: {line.LineId}\n{line.Comment}\n消去: {end}";
        }
    }

    [CustomTimelineEditor(typeof(ClearHumanLineMarker))]
    public sealed class ClearHumanLineMarkerEditor : PresentationMarkerEditor
    {
        protected override Color Tint => new Color(.43f, .46f, .51f);
        protected override string Title => "Clear Human Line / 台詞を消去";
        protected override int Symbol => 2;
    }

    [CustomTimelineEditor(typeof(WaitForInputMarker))]
    public sealed class WaitForInputMarkerEditor : PresentationMarkerEditor
    {
        protected override Color Tint => new Color(.85f, .43f, .08f);
        protected override string Title => "Input Wait / 入力待ち";
        protected override int Symbol => 3;
        protected override string Details(IMarker marker)
        {
            var wait = (WaitForInputMarker)marker;
            return $"ボタン: {wait.ButtonLabel}\nHuman: {wait.HumanLoop?.name ?? "未設定"}\nCat: {wait.CatLoop?.name ?? "未設定"}\nBlend: {wait.BlendSeconds:0.##}秒";
        }
    }
}
