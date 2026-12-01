using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace NNN
{
    /// <summary>uGUIによる表示専用View。再生済みの観察とControllerの結果だけを表示する。</summary>
    public sealed class SatoHachiPlayableUI : MonoBehaviour
    {
        public SatoHachiPlayableController Controller;
        public Camera WorldCamera;
        public bool CaptionsVisible = true;
        public Canvas Canvas;
        public RawImage ObservationImage;
        public Text DayText, TimeText, LocationText, CaptionText, PhaseText, BodyText, DetailText, LogText, DebugText, ErrorText;
        public Text HumanLineText;
        public Button NextButton, GuidedButton;
        public Button[] ActionButtons;
        public Toggle DebugToggle, AutoToggle, GuidedToggle, CaptionToggle;
        public GameObject DebugPanel;
        public ScrollRect LogScroll;
        private Font runtimeFont;
        private RenderTexture texture;
        private RenderTexture previousTarget;
        private Rect previousRect;
        private readonly Vector3[] corners = new Vector3[4];
        private string lastLog;
        private int scenarioMenu; // 0:種別、1:調査、2:工作
        private int operationPage;
        private RectTransform wipeMask;
        [Serializable] public sealed class EventCgImage { public string Id; public Texture Image; }
        public EventCgImage[] EventCgImages = new EventCgImage[0];
        private RawImage eventCg;
        private Text eventCgLabel;
        private RenderTexture cgSnapshot;
        private string shownCg;
        private Texture shownCgImage;
        private void UpdateEventCg()
        {
            string id = Controller.Presentation.CurrentEventCgId;
            var directImage = Controller.Presentation.CurrentEventCgImage;
            bool visible = (directImage != null || !string.IsNullOrEmpty(id)) && Controller.Phase == ObservationDayPhase.Observing && !Controller.SliceComplete;
            if (!visible)
            {
                shownCg = null; shownCgImage = null;
                if (eventCg != null) eventCg.gameObject.SetActive(false);
                ReleaseCgSnapshot(); return;
            }
            if (shownCg == id && shownCgImage == directImage) return;
            if (eventCg == null)
            {
                var go = new GameObject("Event CG", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
                eventCg = go.GetComponent<UnityEngine.UI.RawImage>();
                var rect = eventCg.rectTransform; rect.SetParent(ObservationImage.transform, false);
                // 観察枠の中央80%に表示し、上下左右に10%ずつ余白を残す。
                rect.anchorMin = new Vector2(.1f, .1f); rect.anchorMax = new Vector2(.9f, .9f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                eventCg.raycastTarget = false;
                var caption = new GameObject("CG Label", typeof(RectTransform), typeof(UnityEngine.UI.Text));
                eventCgLabel = caption.GetComponent<UnityEngine.UI.Text>();
                var labelRect = eventCgLabel.rectTransform; labelRect.SetParent(rect, false);
                labelRect.anchorMin = new Vector2(0, .85f); labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(20, 0); labelRect.offsetMax = new Vector2(-20, -12);
                eventCgLabel.font = runtimeFont; eventCgLabel.fontSize = 24;
                eventCgLabel.color = Color.white; eventCgLabel.raycastTarget = false;
                caption.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;
            }
            ReleaseCgSnapshot();
            var assigned = directImage != null ? directImage : EventCgImages?.FirstOrDefault(x => x != null && x.Id == id)?.Image;
            if (assigned == null)
            {
                if (texture == null) return; // RenderTextureの準備後に再試行する。
                cgSnapshot = new RenderTexture(texture.width, texture.height, 0) { name = "Event CG Placeholder" };
                cgSnapshot.Create(); Graphics.Blit(texture, cgSnapshot);
            }
            eventCg.texture = assigned != null ? assigned : cgSnapshot;
            eventCgLabel.text = assigned != null ? "" : "EVENT CG · 仮画像\n" + id;
            eventCg.gameObject.SetActive(true);
            eventCg.transform.SetAsFirstSibling(); // Human LineとワイプはCGより上に表示。
            shownCg = id; shownCgImage = directImage;
        }
        private void ReleaseCgSnapshot()
        {
            if (cgSnapshot == null) return;
            if (eventCg != null) eventCg.texture = null;
            cgSnapshot.Release(); Destroy(cgSnapshot); cgSnapshot = null;
        }
        /// <summary>観察枠内だけを左から覆う。0=表示、1=全面黒。右端を左へ戻して開く。</summary>
        public void SetWipe(float coverage)
        {
            if (ObservationImage == null) return;
            if (wipeMask == null)
            {
                var mask = new GameObject("Shot Wipe", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                wipeMask = (RectTransform)mask.transform;
                wipeMask.SetParent(ObservationImage.transform, false);
                mask.GetComponent<UnityEngine.UI.Image>().color = Color.black;
                mask.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            }
            wipeMask.SetAsLastSibling();
            wipeMask.anchorMin = Vector2.zero;
            wipeMask.anchorMax = new Vector2(Mathf.Clamp01(coverage), 1);
            wipeMask.offsetMin = wipeMask.offsetMax = Vector2.zero;
            wipeMask.gameObject.SetActive(coverage > 0);
        }

        private void Awake()
        {
            if (Canvas == null) PlayableUGUILayout.Build(this);
            PlayableUGUILayout.EnsureHumanLine(this);
            Controller.TransitionUI = this;
            SetWipe(0);
            runtimeFont = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic", "Meiryo", "Arial" }, 22);
            foreach (var label in Canvas.GetComponentsInChildren<Text>(true)) label.font = runtimeFont;
            NextButton.onClick.AddListener(() => { if (Controller.SliceComplete) Controller.Restart(); else Controller.Advance(); });
            GuidedButton.onClick.AddListener(Controller.SelectGuided);
            DebugToggle.onValueChanged.AddListener(value => Controller.DebugVisible = value);
            AutoToggle.onValueChanged.AddListener(value => Controller.AutoAdvance = value);
            GuidedToggle.onValueChanged.AddListener(value => Controller.GuidedMode = value);
            CaptionToggle.onValueChanged.AddListener(value => CaptionsVisible = value);
            for (int i = 0; i < ActionButtons.Length; i++)
            {
                int index = i;
                ActionButtons[i].onClick.AddListener(() => SelectOption(index));
            }
        }
        private void OnEnable()
        {
            if (WorldCamera == null) return;
            previousTarget = WorldCamera.targetTexture; previousRect = WorldCamera.rect;
        }
        private void OnDisable()
        {
            shownCg = null; ReleaseCgSnapshot();
            if (eventCg != null) eventCg.gameObject.SetActive(false);
            if (WorldCamera != null) { WorldCamera.targetTexture = previousTarget; WorldCamera.rect = previousRect; }
            if (ObservationImage != null) ObservationImage.texture = null;
            if (texture != null) { texture.Release(); Destroy(texture); texture = null; }
        }
        private void OnDestroy() { if (runtimeFont != null) Destroy(runtimeFont); }

        private void LateUpdate()
        {
            UpdateCamera();
            if (Controller == null) return;
            if (Controller.CurrentState == null)
            {
                ErrorText.text = Controller.Error ?? "";
                NextButton.interactable = false;
                foreach (var button in ActionButtons) button.gameObject.SetActive(false);
                return;
            }
            UpdateEventCg();
            DayText.text = "DAY " + Controller.Day.ToString("00") + " / " + Controller.Definition.CatName;
            LocationText.text = !string.IsNullOrEmpty(Controller.Presentation.BackgroundLabel) ? Controller.Presentation.BackgroundLabel
                : Controller.Presentation.BackgroundId == "SHOPPING_STREET" ? "商店街" : "佐藤宅";
            var line = Controller.Presentation.CurrentLine;
            bool showLine = line != null && Controller.Phase == ObservationDayPhase.Observing && Controller.SceneIndex >= 0 && !Controller.ReviewVisible;
            HumanLineText.transform.parent.gameObject.SetActive(showLine);
            HumanLineText.text = showLine ? FormatLine(line) : "";
            UpdateLog();
            CaptionText.text = CaptionsVisible && !Controller.ReviewVisible ? Controller.Presentation.Caption : "";
            if (CaptionsVisible && Controller.Presentation.IsPlaceholder && Controller.Phase == ObservationDayPhase.Observing)
                CaptionText.text = "[仮演出 / " + Controller.Presentation.EventId + "]\n" + CaptionText.text;
            DebugToggle.SetIsOnWithoutNotify(Controller.DebugVisible);
            AutoToggle.SetIsOnWithoutNotify(Controller.AutoAdvance);
            GuidedToggle.SetIsOnWithoutNotify(Controller.GuidedMode);
            CaptionToggle.SetIsOnWithoutNotify(CaptionsVisible);
            DebugPanel.SetActive(Controller.DebugVisible);
            UpdateDebug();
            ErrorText.text = Controller.Error ?? "";
            if (Controller.Phase != ObservationDayPhase.ActionSelection || Controller.SliceComplete)
            {
                foreach (var button in ActionButtons) button.gameObject.SetActive(false);
                scenarioMenu = operationPage = 0;
            }
            GuidedButton.gameObject.SetActive(Controller.GuidedMode && Controller.Phase == ObservationDayPhase.ActionSelection && !Controller.SliceComplete);
            BodyText.text = DetailText.text = "";
            NextButton.gameObject.SetActive(Controller.Phase != ObservationDayPhase.ActionSelection || Controller.SliceComplete);
            NextButton.interactable = Controller.CanAdvance || Controller.SliceComplete;
            string next = "NEXT";
            if (Controller.SliceComplete)
            {
                PhaseText.text = Controller.Definition.SliceTitle + " Complete";
                if (Controller.Scenario != null) BodyText.text = "暮らしの到達点：" + EndingName(Controller.Scenario.Ending);
                next = "もう一度プレイ";
            }
            else if (Controller.Phase == ObservationDayPhase.Observing)
            {
                PhaseText.text = Controller.SceneIndex < 0 ? "DAY START" : "OBSERVATION";
                BodyText.text = Controller.SceneIndex < 0 ? "今日の生活を観察します。" :
                    "場面 " + (Controller.SceneIndex + 1) + " / " + Controller.Scenes.Count + "   ·   " + Controller.Presentation.LogIndex + " / " + Controller.Presentation.LogCount;
                DetailText.text = "NEXT / Space / Enter で次へ";
                if (Controller.Presentation.IsWaitingForInput)
                { next = Controller.Presentation.WaitButtonLabel; DetailText.text = "NEXT / Space / Enter で再開"; }
                else if (Controller.Presentation.IsPlaying) next = "再生中…";
            }
            else if (Controller.ReviewVisible)
            {
                PhaseText.text = "OBSERVATION UPDATE";
                BodyText.text = string.Join("\n", Controller.Review.Updates.Select(x => "・" + x.Text));
                DetailText.text = Controller.Review.Changes.Count == 0 ? "" : "CHANGE\n" + string.Join("\n", Controller.Review.Changes.Select(x => "・" + x.Text));
                next = "CAT REPORT →";
            }
            else if (Controller.Phase == ObservationDayPhase.CatReport)
            {
                PhaseText.text = "CAT REPORT / " + Controller.Definition.CatName;
                BodyText.text = "「" + Controller.CurrentReport.Text + "」";
                DetailText.text = Controller.Scenario != null || Controller.Simulator.ObservedKnowledgeTags.Count == 0 ? "" : "観察で分かったこと\n" +
                    string.Join("\n", Controller.Simulator.ObservedKnowledgeTags.Select(Controller.Definition.InformationText));
                next = Controller.Scenario != null ? "今日を終える →" : "NNN ACTION →";
            }
            else if (Controller.Phase == ObservationDayPhase.ActionSelection)
            { if (Controller.Scenario != null) ShowScenarioActions(); else ShowActions(); }
            else
            {
                if (Controller.Scenario != null && !Controller.Scenario.ResultPending)
                { PhaseText.text = "DAY COMPLETE"; BodyText.text = Controller.Day == 11 ? EndingName(Controller.Scenario.Ending) : "今日の観察が終わりました。"; }
                else ShowResult();
                next = Controller.Scenario?.ResultPending == true ? "OBSERVATION →" : Controller.Day == 11 ? "COMPLETE" : "NEXT DAY →";
            }
            NextButton.GetComponentInChildren<Text>().text = next;
            if (Controller.IsTransitioning)
                foreach (var button in ActionButtons) button.interactable = false;
        }

        // CameraはRawImageの中へ描画する。Size/位置はSceneのCamera設定をそのまま使う。
        private void UpdateCamera()
        {
            if (WorldCamera == null || ObservationImage == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            ObservationImage.rectTransform.GetWorldCorners(corners);
            int width = Mathf.Clamp(Mathf.RoundToInt(Vector3.Distance(corners[0], corners[3])), 16, 4096);
            int height = Mathf.Clamp(Mathf.RoundToInt(Vector3.Distance(corners[0], corners[1])), 16, 4096);
            if (texture == null || texture.width != width || texture.height != height)
            {
                if (texture != null) { WorldCamera.targetTexture = null; texture.Release(); Destroy(texture); }
                texture = new RenderTexture(width, height, 24) { name = "Observation View", antiAliasing = 1 };
                texture.Create(); ObservationImage.texture = texture;
            }
            WorldCamera.targetTexture = texture;
            WorldCamera.rect = new Rect(0, 0, 1, 1);
        }
        private void UpdateLog()
        {
            var body = new StringBuilder();
            float? time = null;
            // Simulatorは一日分を先に生成するため、その全ログを直接表示しない。
            for (int i = 0; i <= Controller.SceneIndex && i < Controller.Scenes.Count; i++)
            {
                var scene = Controller.Scenes[i];
                int count = i < Controller.SceneIndex ? scene.Logs.Count : scene.Logs.Count;
                for (int j = 0; j < count; j++)
                {
                    if (i == Controller.SceneIndex && !Controller.Presentation.IsLogVisible(j)) continue;
                    var log = scene.Logs[j]; time = log.Time;
                    body.Append(Clock(log.Time)).Append("  ").Append(log.Actor == ObservationActor.Human ? Controller.Definition.HumanName : Controller.Definition.CatName)
                        .Append('\n').Append(log.Text).Append("\n\n");
                }
            }
            if (Controller.SelectedAction != null) body.Append("NNN ACTION\n").Append(Controller.SelectedAction.DisplayName);
            string value = body.Length == 0 ? "観察を始めると、ここに行動が記録されます。" : body.ToString();
            TimeText.text = "時間  " + (time.HasValue ? Clock(time.Value) : "--:--");
            if (value == lastLog) return;
            lastLog = value; LogText.text = value;
            UnityEngine.Canvas.ForceUpdateCanvases(); LogScroll.verticalNormalizedPosition = 0;
        }
        private string FormatLine(PresentationLine line)
        {
            string name = line.Speaker == PresentationSpeaker.Human ? Controller.Definition.HumanName : Controller.Definition.CatName;
            string kind = line.LineType == PresentationLineType.Mutter ? " · 独り言" : line.LineType == PresentationLineType.Thought ? " · 心の声" : "";
            return name + kind + "\n" + (line.LineType == PresentationLineType.Thought ? "（" + line.Text + "）" : "「" + line.Text + "」");
        }
        private static string Clock(float hours)
        {
            int minutes = Mathf.RoundToInt(hours * 60);
            return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
        }
        private void SelectOption(int index)
        {
            if (Controller.Scenario != null) { SelectScenarioOption(index); return; }
            if (Controller.Options == null) return;
            var options = Controller.Options.Where(x => x.Visibility != NNNActionVisibility.Hidden).ToList();
            if (index < options.Count && options[index].IsAvailable) Controller.SelectAction(options[index].Definition.Id);
        }
        private void ShowActions()
        {
            PhaseText.text = "NNN ACTION / 今日はひとつ";
            CaptionText.text = "CURRENT QUESTION   " + Controller.Review?.CurrentQuestion;
            var options = Controller.Options.Where(x => x.Visibility != NNNActionVisibility.Hidden).ToList();
            for (int i = 0; i < ActionButtons.Length; i++)
            {
                var button = ActionButtons[i];
                button.gameObject.SetActive(i < options.Count);
                if (i >= options.Count) continue;
                var option = options[i];
                button.gameObject.SetActive(true); button.interactable = option.IsAvailable;
                string kind = option.Definition.Kind == NNNActionKind.Investigation ? "INVESTIGATION / 調査" : option.Definition.Kind == NNNActionKind.Operation ? "OPERATION / 工作" : "SKIP";
                string value = kind + "\n" + option.Definition.DisplayName;
                if (option.Definition.Kind != NNNActionKind.Skip) value += "\n" + option.Definition.IntentText;
                if (!option.IsAvailable) value += "\nLOCKED · " + Friendly(option.UnavailableReason);
                button.GetComponentInChildren<Text>().text = value;
                button.image.color = option.Definition.Kind == NNNActionKind.Investigation ? new Color(.78f, .9f, .89f) : new Color(.96f, .89f, .73f);
            }
        }
        private void ShowResult()
        {
            if (Controller.Investigation != null)
            {
                var result = Controller.Investigation;
                PhaseText.text = "調査結果 / " + Controller.SelectedAction.DisplayName;
                BodyText.text = result.ResultText;
                var operations = result.NewlyDiscoveredOperationIds.Union(result.NewlyUnlockedOperationIds).Select(id => Controller.Route.Actions.Single(x => x.Id == id).DisplayName).ToList();
                DetailText.text = "NEW INFORMATION\n" + string.Join("\n", result.AddedKnowledgeTags.Select(x => "・" + (Controller.Scenario != null ? KotaScenarioRunner.Label(x) : Controller.Definition.InformationText(x)))) +
                    "\n\nNEW OPERATION\n" + (operations.Count > 0 ? string.Join(" / ", operations) : "今回の新規発見はありません") +
                    (Controller.Scenario != null ? "\n工作は翌日以降のACTIONで選択できます。" : "");
            }
            else
            {
                bool operation = Controller.SelectedAction.Kind == NNNActionKind.Operation;
                PhaseText.text = operation ? "NNN OPERATION" : Controller.Scenario != null ? "見守り" : "SKIP";
                BodyText.text = operation ? "次の工作を手配しました。\n「" + Controller.SelectedAction.DisplayName + "」\n" +
                    (Controller.Scenario != null ? "今日の観察から環境に反映されます。" : "効果は翌日以降に現れます。") : "今日は手を加えず、様子を見ます。";
            }
        }
        private string Friendly(string value)
        {
            foreach (var label in Controller.Definition.Information) value = value.Replace(label.Id, label.Label);
            return value;
        }
        private void UpdateDebug()
        {
            if (!Controller.DebugVisible) return;
            var state = Controller.CurrentState;
            DebugText.text = "DAY " + Controller.Day + " / " + Controller.Phase + "\nEvent: " + Controller.Presentation.EventId +
                "\nScene: " + Controller.Presentation.SceneId + "\n\n" + state.Relationship +
                "\n\nKnowledge\n" + string.Join("\n", state.PlayerKnowledgeFlags) + "\n\nWorld Flags\n" + string.Join("\n", state.WorldFlags) +
                "\n\nDays played: " + Controller.Measurements.Count + "\nTOTAL: " + Controller.Measurements.Sum(x => x.Seconds).ToString("F1") + " sec" +
                (Controller.Review == null ? "" : "\n\nInsight: " + Controller.Review.SelectedInsightId + "\nQuestion: " + Controller.Review.CurrentQuestionId);
        }
        private static string EndingName(SatoEndingType ending) => ending == SatoEndingType.PersonalTime ? "自分の時間を取り戻す" :
            ending == SatoEndingType.SharedWorkspace ? "仕事場を共有する" : "まだ練習中";
        private List<NNNActionOption> ScenarioChoices() => Controller.Options.Where(x => x.Visibility != NNNActionVisibility.Hidden &&
            x.Definition.Kind == (scenarioMenu == 1 ? NNNActionKind.Investigation : NNNActionKind.Operation)).ToList();
        private void ShowScenarioActions()
        {
            PhaseText.text = "DAY START / NNN ACTION（1日1回）";
            CaptionText.text = "観察前に、今日の関わり方を選びます。";
            BodyText.text = Controller.Scenario.DayStartSummary;
            for (int i = 0; i < ActionButtons.Length; i++) { ActionButtons[i].gameObject.SetActive(false); ActionButtons[i].interactable = true; }
            if (scenarioMenu == 0)
            {
                ScenarioButton(0,"調査\n対象を選ぶ"); ScenarioButton(1,"工作\n解禁条件・期限を確認"); ScenarioButton(2,"見守る\n今日の二人に任せる");
                return;
            }
            var choices = ScenarioChoices();
            int capacity = ActionButtons.Length - 1;
            for (int i = 0; i < capacity && operationPage * capacity + i < choices.Count; i++)
            {
                var option = choices[operationPage * capacity + i];
                ScenarioButton(i,option.Definition.DisplayName + "\n" + option.Definition.Description +
                    (option.IsAvailable ? "" : "\n不足：" + option.UnavailableReason)); ActionButtons[i].interactable = option.IsAvailable;
            }
            ScenarioButton(capacity,(operationPage + 1) * capacity < choices.Count ? "次の工作 →" : "← 種別選択へ戻る");
            if (choices.Count == 0) DetailText.text = "現在、期間と状況に合う工作はありません。";
        }
        private void ScenarioButton(int index,string text)
        { var button = ActionButtons[index]; button.gameObject.SetActive(true); button.GetComponentInChildren<Text>().text = text; }
        private void SelectScenarioOption(int index)
        {
            if (Controller.Phase != ObservationDayPhase.ActionSelection) return;
            if (scenarioMenu == 0)
            { if (index == 2) Controller.SelectAction(KotaScenarioRunner.Watch); else { scenarioMenu = index + 1; operationPage = 0; } return; }
            int capacity = ActionButtons.Length - 1; var choices = ScenarioChoices();
            if (index == capacity)
            { if ((operationPage + 1) * capacity < choices.Count) operationPage++; else scenarioMenu = operationPage = 0; return; }
            int selected = operationPage * capacity + index;
            if (selected < choices.Count && choices[selected].IsAvailable) Controller.SelectAction(choices[selected].Definition.Id);
        }
    }
}
