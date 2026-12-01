using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Timeline;
namespace NNN
{
    /// <summary>
    /// Shotごとの表示時計。入力待ちで固定されたTimeline時刻を渡す。
    /// 同時刻はLog → Clear → Lineの順。飛ばされたフレームのマーカーも一度ずつ処理する。
    /// </summary>
    public sealed class TimelineDisplaySequence
    {
        private readonly List<IMarker> markers;
        private readonly IList<ObservationLogEntry> logs;
        private int cursor;
        private HumanLineMarker activeLine;
        private EventImageMarker activeImage;
        public bool HasImages { get; }
        public event Action<EventImageMarker> Image;
        public event Action ClearImage;
        private double previous = -1, expires = double.PositiveInfinity;
        public bool HasLogs { get; }
        public bool HasLines { get; }
        public event Action<int> Log;
        public event Action<HumanLineMarker> Line;
        public event Action Clear;
        public event Action Reset;
        public float Remaining(double time) => double.IsPositiveInfinity(expires) ? float.PositiveInfinity : (float)Math.Max(0, expires-time);
        public TimelineDisplaySequence(TimelineAsset asset, IList<ObservationLogEntry> logs = null)
        {
            this.logs = logs;
            markers = Tracks(asset).SelectMany(t=>t.GetMarkers()).Distinct()
                .Where(m=>(m is ObservationLogMarker lm && lm.Enabled) || (m is HumanLineMarker hm && hm.Enabled) || m is ClearHumanLineMarker || m is EventImageMarker)
                .OrderBy(m=>m.time).ThenBy(m=>m is ObservationLogMarker ? 0 : m is ClearHumanLineMarker ? 1 : 2).ToList();
            HasImages = markers.Any(m=>m is EventImageMarker);
            HasLogs = markers.Any(m=>m is ObservationLogMarker);
            HasLines = markers.Any(m=>m is HumanLineMarker || m is ClearHumanLineMarker);
        }
        public static IEnumerable<TrackAsset> Tracks(TimelineAsset asset)
        {
            if(asset == null) yield break;
            if(asset.markerTrack != null) yield return asset.markerTrack;
            foreach(var root in asset.GetRootTracks()) foreach(var track in Children(root)) yield return track;
        }
        private static IEnumerable<TrackAsset> Children(TrackAsset track)
        { yield return track; foreach(var child in track.GetChildTracks()) foreach(var t in Children(child)) yield return t; }
        public void Tick(double time)
        {
            if(time < previous) { cursor=0; ClearActiveImage(); activeLine=null; expires=double.PositiveInfinity; Reset?.Invoke(); Clear?.Invoke(); }
            previous=time;
            while(cursor<markers.Count && markers[cursor].time<=time)
            {
                var marker=markers[cursor++]; Expire(marker.time);
                if(marker is ObservationLogMarker log) Log?.Invoke(logs == null ? log.LogIndex : log.ResolveIndex(logs));
                else if(marker is EventImageMarker image) { activeImage=image; Image?.Invoke(image); }
                else if(marker is ClearHumanLineMarker) ClearActiveLine();
                else if(marker is HumanLineMarker line)
                { activeLine=line; expires=line.EndMode == HumanLineEndMode.Duration && line.DurationSeconds>0 ? line.time+line.DurationSeconds : double.PositiveInfinity; Line?.Invoke(line); }
            }
            Expire(time);
        }
        /// <summary>受理されたNEXT入力から呼ぶ。同時刻の台詞も先に処理してから消す。</summary>
        public void ReleaseInputWait(double time)
        {
            Tick(time);
            if (activeLine != null && activeLine.EndMode == HumanLineEndMode.InputWaitReleased)
                ClearActiveLine();
            ClearActiveImage();
        }
        private void ClearActiveImage()
        { if(activeImage == null) return; activeImage=null; ClearImage?.Invoke(); }
        private void ClearActiveLine()
        { activeLine=null; expires=double.PositiveInfinity; Clear?.Invoke(); }
        private void Expire(double time)
        { if(time>=expires) ClearActiveLine(); }
    }
}
