using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace NNN
{
    [Serializable] public sealed class WorldVisibilityBinding { public string Flag; public GameObject Target; public bool HideWhenSet; }
    /// <summary>複数Idから同じPlaceholderを参照してもよい。将来はStage Assetの背景へ差し替えられる。</summary>
    [Serializable] public sealed class BackgroundVariantBinding { public string Id; public GameObject Root; public string DisplayName; }

    /// <summary>独立した短い生活場面の再生。位置・姿勢・小物状態を前Sceneから継承しない。</summary>
    public sealed class ObservationScenePresenter : MonoBehaviour
    {
        public ObservationActionPresenter Actions;
        public Transform Markers;
        public GameObject Home;
        public GameObject ShoppingStreet;
        public List<BackgroundVariantBinding> Backgrounds = new List<BackgroundVariantBinding>();
        public List<WorldVisibilityBinding> WorldProps = new List<WorldVisibilityBinding>();
        [Serializable] public sealed class PreparationPropBinding { public HomePreparation Required; public ObservationPropView Prop; }
        public List<PreparationPropBinding> PreparationProps = new List<PreparationPropBinding>();
        private HomePreparation preparationSnapshot;
        public void SyncPreparation(HomePreparation preparation) => preparationSnapshot = preparation;
        public string BackgroundLabel => Backgrounds.Find(x => x.Id == BackgroundId)?.DisplayName;
        public List<ObservationPropView> Props = new List<ObservationPropView>();
        // Simulatorのコレクションを保持せずコピーする。Presenterに書き戻し経路はない。
        private readonly HashSet<string> worldFlags = new HashSet<string>();
        public void SyncWorld(ISet<string> flags)
        {
            worldFlags.Clear(); if (flags != null) worldFlags.UnionWith(flags);
            foreach (var binding in WorldProps)
                if (binding.Target != null) binding.Target.SetActive(worldFlags.Contains(binding.Flag) != binding.HideWhenSet);
        }
        public PresentationLine CurrentLine { get; private set; }
        public float LineTimer { get; private set; }
        public event Action<PresentationLine> LinePresented;
        public void ClearLine() { CurrentLine = null; LineTimer = 0; }
        private void Update()
        {
            if (displaySequence?.HasLines == true || CurrentLine == null || (inputWait != null && inputWait.Active)) return;
            LineTimer = Mathf.Max(0, LineTimer - Time.unscaledDeltaTime);
            if (LineTimer == 0) ClearLine();
        }
        private void OnDisable() { DisposeStage(); }
        public string Caption { get; private set; }
        public string BackgroundId { get; private set; } = "HOME";
        public string EventId { get; private set; }
        public string SceneId { get; private set; }
        public int LogIndex { get; private set; }
        public int LogCount { get; private set; }
        public string CurrentEventCgId { get; private set; }
        public Texture CurrentEventCgImage { get; private set; }
        private void ClearEventImage() { CurrentEventCgId = null; CurrentEventCgImage = null; }
        /// <summary>指定Stepの演出終了時に通知するだけ。画像表示・進行停止・世界状態更新は行わない。</summary>
        public event Action<string> EventCgRequested;
        private Coroutine sequence;
        private SceneStageBinding currentStage;
        public bool IsPlaying => sequence != null;
        public bool UsesTimeline { get; private set; }
        private PlayableDirector director;
        private TimelineInputWait inputWait;
        private TimelineDisplaySequence displaySequence;
        private readonly HashSet<int> visibleTimelineLogs = new HashSet<int>();
        public bool IsLogVisible(int index) => displaySequence?.HasLogs == true ? visibleTimelineLogs.Contains(index) : index < LogIndex;
        public bool IsWaitingForInput => inputWait != null && inputWait.WaitingForInput;
        public string WaitButtonLabel => inputWait != null ? inputWait.ButtonLabel : "NEXT";
        public bool ResumeTimeline()
        {
            if (inputWait == null || !inputWait.Resume()) return false;
            // 入力受理時に消去。待機開始・無効入力・復帰ブレンド中の再入力では消さない。
            displaySequence?.ReleaseInputWait(inputWait.PresentationTime);
            return true;
        }
        public bool IsPlaceholder { get; private set; }
        public ObservationStageView CurrentStage { get; private set; }
        public Camera StageCamera;
        private Vector3 cameraPosition;
        private Quaternion cameraRotation;
        private float cameraSize;
        private bool cameraCaptured;
        public IEnumerable<ObservationPropView> ActiveProps => CurrentStage != null ? CurrentStage.StageProps : Props;
        public readonly Dictionary<string, int> ShotPropMoves = new Dictionary<string, int>();
        public Transform ResolvePoint(string id) => Marker(id);
        private Transform Marker(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var point = CurrentStage != null ? CurrentStage.ResolvePoint(id) : Markers == null ? null : Markers.Find(id);
            if (point == null) Debug.LogWarning("Missing stage point: " + id, this);
            return point;
        }
        private ObservationPropView Prop(string id)
        {
            foreach (var prop in ActiveProps) if (prop.Id == id) return prop;
            Debug.LogWarning("Missing stage prop: " + id, this); return null;
        }
        public void ResetShotTelemetry() { DisposeStage(); ShotPropMoves.Clear(); }
        private void DisposeStage()
        {
            Stop();
            director = null; UsesTimeline = false;
            if (CurrentStage == null) return;
            foreach (var prop in CurrentStage.StageProps)
                ShotPropMoves[prop.Id] = (ShotPropMoves.TryGetValue(prop.Id, out int count) ? count : 0) + prop.Moves;
            CurrentStage.gameObject.SetActive(false); Destroy(CurrentStage.gameObject); CurrentStage = null;
            if (StageCamera != null && cameraCaptured)
            { StageCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation); StageCamera.orthographicSize = cameraSize; }
        }
        private void InstantiateStage(SceneStageBinding binding)
        {
            DisposeStage();
            if (binding.StagePrefab == null) return;
            if (binding.StagePrefab.GetComponent<ObservationStageView>() == null)
            { Debug.LogWarning("Stage prefab root is missing ObservationStageView", binding.StagePrefab); return; }
            // 非アクティブな親の下で作成し、Play On Awakeを無効にしてから表示する。
            var staging = new GameObject("Stage Setup");
            staging.transform.SetParent(transform, false); staging.SetActive(false);
            CurrentStage = Instantiate(binding.StagePrefab, staging.transform).GetComponent<ObservationStageView>();
            CurrentStage.ConfigureTimeline(binding);
            var directors = CurrentStage.GetComponentsInChildren<PlayableDirector>(true);
            UsesTimeline = directors.Length > 0;
            director = CurrentStage.TimelineDirector;
            if (director != null && Array.IndexOf(directors, director) < 0)
            {
                Debug.LogWarning("TimelineDirector must belong to this Stage instance.", CurrentStage);
                director = null;
            }
            if (director == null && directors.Length == 1) director = directors[0];
            foreach (var item in directors) item.playOnAwake = false;
            if (director != null && director.playableAsset == null)
            {
                // Assetがない場合だけ通常Stepへ戻す。既存PrefabもAnimatorを自動検出して重複を防ぐ。
                foreach (var root in CurrentStage.TimelineActorRoots) if (root != null) root.SetActive(false);
                foreach (var animator in CurrentStage.GetComponentsInChildren<Animator>(true)) animator.gameObject.SetActive(false);
                director = null; UsesTimeline = false;
                Debug.LogWarning("Shot Timeline Asset is missing; using Presentation Steps.", CurrentStage);
            }
            if (UsesTimeline && director == null)
                Debug.LogWarning("Multiple Directors: specify ObservationStageView.TimelineDirector. NEXT remains available.", CurrentStage);
            CurrentStage.transform.SetParent(transform, false);
            Destroy(staging);
            CurrentStage.gameObject.SetActive(true);
            if (!UsesTimeline)
            {
                CurrentStage.BindActor(Actions.Human.GetComponent<ObservationStageTarget>());
                CurrentStage.BindActor(Actions.Cat.GetComponent<ObservationStageTarget>());
            }
            if (StageCamera != null && CurrentStage.CameraPoint != null)
            {
                if (!cameraCaptured) { cameraPosition = StageCamera.transform.position; cameraRotation = StageCamera.transform.rotation; cameraSize = StageCamera.orthographicSize; cameraCaptured = true; }
                StageCamera.transform.SetPositionAndRotation(CurrentStage.CameraPoint.position, CurrentStage.CameraPoint.rotation);
                StageCamera.orthographicSize = CurrentStage.CameraSize;
            }
        }
        private void PlayStep(PresentationStep step)
        {
            var actor = step.Actor == ObservationActor.Cat ? Actions.Cat : Actions.Human;
            if (!string.IsNullOrEmpty(step.StartPointId)) actor.PlaceAt(Marker(step.StartPointId));
            Transform target = null;
            if (!string.IsNullOrEmpty(step.TargetId))
            {
                var resolved = CurrentStage != null ? CurrentStage.ResolveTarget(step.TargetId) : null;
                if (resolved == null && step.TargetType == StageTargetType.Actor)
                {
                    foreach (var view in new[] { Actions.Human, Actions.Cat })
                    { var t = view.GetComponent<ObservationStageTarget>(); if (t != null && t.Id == step.TargetId) resolved = t; }
                }
                target = resolved != null && resolved.TargetType == step.TargetType ? resolved.ResolveAnchor(step.TargetAnchorId) : null;
                if (target == null) Debug.LogWarning("Missing stage target/anchor: " + step.TargetId + "." + step.TargetAnchorId, this);
            }
            var destination = Marker(string.IsNullOrEmpty(step.DestinationPointId) ? step.TargetPointId : step.DestinationPointId);
            var facingTransform = actor.ModelAnimation != null ? actor.ModelAnimation.transform : actor.Visual;
            var facing = facingTransform.rotation;
            bool flip = actor.SpriteAnimation != null && actor.SpriteAnimation.Renderer.flipX;
            if (!string.IsNullOrEmpty(step.ActionId)) Actions.Play(step.Actor, step.ActionId, destination, CurrentStage == null);
            // Prefab points own facing; legacy per-animation facing overrides only apply to v0.2 shots.
            if (CurrentStage != null)
            {
                facingTransform.rotation = facing;
                if (actor.SpriteAnimation != null) actor.SpriteAnimation.Renderer.flipX = flip;
            }
            // MoveTo may face the movement direction; explicit target-facing wins at action start.
            if (step.FaceTarget && target != null) actor.Face(target.position - actor.transform.position);
            if (step.Actor == ObservationActor.Human && !string.IsNullOrEmpty(step.ActionId))
                Actions.Human.ModelAnimation?.LookAt(target != null ? target : HumanLookTarget(step.ActionId));
            if (!string.IsNullOrEmpty(step.TargetPropId)) Prop(step.TargetPropId)?.MoveTo(destination, step.PropState);
        }

        // 旧ログにも視線を与える。新Stepの明示Target/Anchorを最優先する。
        private Transform HumanLookTarget(string actionId)
        {
            if (actionId == "HUMAN_LOOK" || actionId == "HUMAN_CROUCH" || actionId == "HUMAN_PET" || actionId == "HUMAN_PLAY")
                return Actions.Cat.GetComponent<ObservationStageTarget>()?.ResolveAnchor("HEAD") ?? Actions.Cat.transform;
            if (actionId == "HUMAN_PC") return CurrentStage?.ResolveTargetAnchor("PC", "CENTER");
            return null;
        }

        public void ResetDay()
        {
            Stop(); EventId = null; SceneId = null; LogIndex = 0; LogCount = 0; CurrentEventCgId = null;
            IsPlaceholder = false;
            SetStage(new SceneStageBinding()); Caption = "今日は、どんな一日になるだろう。";
        }
        /// <summary>Coroutineだけでなく、途中のActor/Prop移動も打ち切る。</summary>
        public void Stop()
        {
            ClearLine(); ClearEventImage();
            displaySequence = null; visibleTimelineLogs.Clear();
            if (inputWait != null) inputWait.Cancel();
            if (sequence != null) StopCoroutine(sequence); sequence = null;
            if (director != null) director.Stop();
            if (Actions != null && !UsesTimeline)
            {
                if (Actions.Human != null) Actions.Human.ResetPose();
                if (Actions.Cat != null) Actions.Cat.ResetPose();
            }
            if (!UsesTimeline) foreach (var prop in ActiveProps) if (prop != null) prop.StopMotion();
        }
        /// <summary>再生と独立したSetup入口。未定義SceneもDefault Markerから必ず組み立てる。</summary>
        public void SetupScene(ObservationScene scene)
        {
            Stop(); EventId = scene.EventId; SceneId = scene.SceneId;
            IsPlaceholder = scene.IsPlaceholder;
            Caption = null; LogIndex = 0; LogCount = scene.Logs.Count; CurrentEventCgId = null;
            currentStage = Actions.Definition.Stages.Find(x => x.EventId == EventId &&
                (x.SceneId ?? "") == (SceneId ?? "")) ?? new SceneStageBinding();
            SetStage(currentStage);
        }
        public void PlayScene(ObservationScene scene, bool fast)
        {
            SetupScene(scene);
            PlayPreparedScene(scene, fast);
        }
        /// <summary>ワイプ中に配置済みのSceneを、再配置せず開幕後から再生する。</summary>
        public void PlayPreparedScene(ObservationScene scene, bool fast)
        {
            if (IsPlaying) return;
            if (UsesTimeline)
            {
                if (director == null || !director.isActiveAndEnabled || director.playableAsset == null || double.IsInfinity(director.duration)
                    || double.IsNaN(director.duration) || director.duration <= 0)
                {
                    Debug.LogWarning("Shot Timeline is missing or has no finite duration. NEXT remains available.", this);
                    Caption = string.Join("\n", scene.Logs.ConvertAll(log => log.Text)); LogIndex = scene.Logs.Count;
                    return;
                }
                sequence = StartCoroutine(PlayTimeline(scene.Logs));
                return;
            }
            if (scene.Logs.Count > 0) sequence = StartCoroutine(PlayLogs(scene.Logs, fast));
        }
        private IEnumerator PlayTimeline(List<ObservationLogEntry> logs)
        {
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            inputWait = director.GetComponent<TimelineInputWait>();
            if (inputWait == null) inputWait = director.gameObject.AddComponent<TimelineInputWait>();
            inputWait.Begin(director);
            displaySequence = new TimelineDisplaySequence(director.playableAsset as UnityEngine.Timeline.TimelineAsset, logs);
            displaySequence.Reset += () => { visibleTimelineLogs.Clear(); LogIndex = 0; Caption = null; };
            displaySequence.Clear += ClearLine;
            displaySequence.ClearImage += ClearEventImage;
            displaySequence.Image += marker =>
            {
                CurrentEventCgImage = marker.Image;
                CurrentEventCgId = marker.EventCgId;
                if (marker.Image == null && string.IsNullOrEmpty(marker.EventCgId))
                    Debug.LogWarning("Event Image marker has no Image or Event Cg Id.", this);
                EventCgRequested?.Invoke(CurrentEventCgId);
            };
            displaySequence.Log += index =>
            {
                if (index < 0 || index >= logs.Count) { Debug.LogWarning("Invalid Timeline log index: " + index, this); return; }
                visibleTimelineLogs.Add(index); LogIndex = visibleTimelineLogs.Count; Caption = logs[index].Text;
                PresentTimelineLog(index, !displaySequence.HasLines);
            };
            displaySequence.Line += marker =>
            {
                var line = marker.Resolve(Actions.Definition, EventId, SceneId);
                if (line != null) { CurrentLine = line; LinePresented?.Invoke(line); return; }
                ClearLine(); Debug.LogWarning("Missing or duplicate Timeline Human Line ID: " + marker.LineId, this);
            };
            director.time = 0; director.Play();
            int presented = -1;
            // 最初のyieldは、短いTimelineでもCoroutineハンドルを確実に解放するため必要。
            do
            {
                double displayTime = inputWait.PresentationTime;
                displaySequence.Tick(displayTime);
                if (displaySequence.HasLines && CurrentLine != null) LineTimer = displaySequence.Remaining(displayTime);
                if (!displaySequence.HasLogs && logs.Count > 0)
                {
                    int index = Mathf.Min(logs.Count - 1, (int)(displayTime / director.duration * logs.Count));
                    while (presented < index) PresentTimelineLog(++presented, !displaySequence.HasLines);
                    LogIndex = index + 1; Caption = logs[index].Text;
                }
                yield return null;
            } while (director != null && (director.state == PlayState.Playing || (inputWait != null && inputWait.Active)) && director.time < director.duration - .0001);
            if (director != null) { director.time = director.duration; director.Evaluate(); director.Pause(); }
            displaySequence.Tick(director != null ? director.time : 0);
            if (!displaySequence.HasLogs)
            {
            while (presented + 1 < logs.Count) PresentTimelineLog(++presented, !displaySequence.HasLines);
            LogIndex = logs.Count;
            if (logs.Count > 0) Caption = logs[logs.Count - 1].Text;
            }
            if (displaySequence.HasLines) ClearLine();
            if (displaySequence.HasImages) ClearEventImage();
            sequence = null;
        }
        private void PresentTimelineLog(int index, bool showLine = true)
        {
            // 既存Human Line/CGを表示だけに利用。Actor/Prop用Stepは実行しない。
            var binding = Actions.Definition.FindStep(EventId, SceneId, index);
            if (showLine && binding != null) foreach (var step in binding.Steps)
                if (step.Line != null && !string.IsNullOrWhiteSpace(step.Line.Text))
                { CurrentLine = step.Line; LineTimer = Mathf.Max(.1f, step.Line.DurationSeconds); LinePresented?.Invoke(step.Line); }
            if (displaySequence?.HasImages != true && currentStage.TriggerStep == index && !string.IsNullOrEmpty(currentStage.EventCgId))
            { CurrentEventCgId = currentStage.EventCgId; EventCgRequested?.Invoke(CurrentEventCgId); }
        }
        private void SetStage(SceneStageBinding binding)
        {
            // デフォルト -> World由来Setup -> Scene Setup -> World表示制約の順。
            // 前SceneでFallenやStoredになったことは、この再構成には影響しない。
            InstantiateStage(binding);
            // Actorはシーンに常設されている。Timeline中はルートごと停止し、更新も抑止する。
            Actions.Human.gameObject.SetActive(!UsesTimeline);
            Actions.Cat.gameObject.SetActive(!UsesTimeline);
            foreach (var prop in Props) prop.gameObject.SetActive(CurrentStage == null);
            foreach (var prop in ActiveProps) prop.ResetProp();
            // 朝の準備状態は値コピー。場面Setupで準備途中を演出しても世界状態へ書き戻さない。
            foreach (var preparation in CurrentStage != null ? CurrentStage.Preparation : PreparationProps)
                if (preparation.Prop != null) preparation.Prop.ApplySetup(preparation.Prop.RestMarker, ScenePropState.Normal,
                    (preparationSnapshot & preparation.Required) == preparation.Required);
            ApplySetups(Actions.Definition.WorldPropSetups);
            SetBackground(binding.BackgroundId);
            if (!UsesTimeline)
            {
            Actions.Human.ResetPose(); Actions.Cat.ResetPose();
            Actions.Human.SetVisible(true); Actions.Cat.SetVisible(true);
            Actions.Human.PlaceAt(Marker(binding.HumanStartPoint) ?? Marker("Human_Default"));
            Actions.Cat.PlaceAt(Marker(binding.CatStartPoint) ?? Marker("Cat_Default"));
            if (CurrentStage != null)
            {
                var h = Marker(binding.HumanStartPoint); var cat = Marker(binding.CatStartPoint);
                if (h != null) Actions.Human.Face(h.forward);
                if (cat != null) Actions.Cat.Face(cat.forward);
            }
            Face(Actions.Human, binding.HumanFacing); Face(Actions.Cat, binding.CatFacing);
            }
            ApplySetups(binding.PropSetups);
            foreach (var world in CurrentStage != null ? CurrentStage.WorldVisibility : WorldProps)
            {
                if (world.Target == null) continue;
                bool allowed = worldFlags.Contains(world.Flag) != world.HideWhenSet;
                // Scene側で非表示としたPropをWorld側から再表示しない。
                bool isProp = false; foreach (var prop in ActiveProps) if (prop.gameObject == world.Target) isProp = true;
                world.Target.SetActive(allowed && (!isProp || world.Target.activeSelf));
            }
        }
        private void ApplySetups(List<ScenePropSetup> setups)
        {
            foreach (var setup in setups)
            {
                if (!string.IsNullOrEmpty(setup.RequiredWorldFlag) && !worldFlags.Contains(setup.RequiredWorldFlag)) continue;
                Prop(setup.PropId)?.ApplySetup(Marker(setup.PointId), setup.State, setup.Visible);
            }
        }
        private static void Face(CharacterActorView actor, ActorFacing facing)
        {
            if (facing != ActorFacing.Default) actor.Face(facing == ActorFacing.Left ? Vector3.left : Vector3.right);
        }
        private void SetBackground(string id)
        {
            BackgroundId = string.IsNullOrEmpty(id) ? "HOME" : id;
            if (Home != null) Home.SetActive(false);
            if (ShoppingStreet != null) ShoppingStreet.SetActive(false);
            foreach (var background in Backgrounds) if (background.Root != null) background.Root.SetActive(false);
            var selected = Backgrounds.Find(x => x.Id == BackgroundId)?.Root;
            if (selected == null) selected = BackgroundId == "SHOPPING_STREET" ? ShoppingStreet : Home;
            if (selected != null && CurrentStage == null) selected.SetActive(true);
        }
        private IEnumerator PlayLogs(List<ObservationLogEntry> logs, bool fast)
        {
            for (int i = 0; i < logs.Count; i++)
            {
                LogIndex = i + 1; Caption = logs[i].Text;
                var stage = Actions.Definition.FindStep(EventId, SceneId, i);
                if (stage != null)
                {
                    if (!string.IsNullOrEmpty(stage.CatMarker)) Actions.Cat.PlaceAt(Marker(stage.CatMarker));
                    if (!string.IsNullOrEmpty(stage.HumanMarker)) Actions.Human.PlaceAt(Marker(stage.HumanMarker));
                }
                if (stage != null && stage.Steps.Count > 0)
                {
                    foreach (var step in stage.Steps)
                    {
                        PlayStep(step);
                        float duration = Mathf.Max(.05f, step.DurationSeconds);
                        if (step.Line != null && !string.IsNullOrWhiteSpace(step.Line.Text))
                        {
                            CurrentLine = step.Line;
                            LineTimer = fast ? .01f : Mathf.Max(.1f, step.Line.DurationSeconds);
                            duration = Mathf.Max(duration, LineTimer);
                            LinePresented?.Invoke(step.Line);
                        }
                        yield return new WaitForSecondsRealtime(fast ? .7f / logs.Count / stage.Steps.Count : duration);
                    }
                }
                else
                {
                    // 旧データは元ログのActionへfallback。Captionはどちらの経路でも変更しない。
                    Actions.Play(logs[i], Marker(!string.IsNullOrEmpty(stage?.CatDestination) ? stage.CatDestination : currentStage.CatDestination));
                    if (logs[i].Actor == ObservationActor.Human)
                        Actions.Human.ModelAnimation?.LookAt(HumanLookTarget(logs[i].ActionId));
                    if (!string.IsNullOrEmpty(stage?.PropId)) Prop(stage.PropId)?.MoveTo(Marker(stage.PropDestination));
                    yield return new WaitForSecondsRealtime(fast ? .7f / logs.Count : 1.5f);
                }
                if (currentStage.TriggerStep == i && !string.IsNullOrEmpty(currentStage.EventCgId))
                {
                    CurrentEventCgId = currentStage.EventCgId;
                    EventCgRequested?.Invoke(CurrentEventCgId);
                }
            }
            ClearLine(); sequence = null;
        }
    }
}
