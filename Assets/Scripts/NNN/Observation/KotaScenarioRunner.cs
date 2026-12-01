using System;
using System.Collections.Generic;
using System.Linq;
namespace NNN
{
    public enum SatoConflictState { None, Conflict, Reconciled }
    public enum SatoEndingType { None, PersonalTime, SharedWorkspace, StillLearning }
    public enum SatoIncident { None, Accident, Avoided }
    public enum WatchOutcome { NoChange, Noticed, Acted }
    /// <summary>派遣前から引き継ぐ値。未制作Situationを既存Shotへ置き換えない。</summary>
    [Serializable] public sealed class KotaScenarioInput
    {
        public string DispatchSituation = "RETURN_HOME";
        public List<string> Knowledge = new List<string>();
        public List<ObservationPlayerActionRecord> History = new List<ObservationPlayerActionRecord>();
    }
    public sealed class KotaScenarioBranch
    {
        public string[] Required = Array.Empty<string>(), Excluded = Array.Empty<string>();
        public string[] Shots = Array.Empty<string>(), Results = Array.Empty<string>();
    }
    public sealed class KotaScenarioSlot
    {
        public string Id;
        public List<KotaScenarioBranch> Branches = new List<KotaScenarioBranch>();
    }
    public sealed class KotaScenarioShot
    {
        public string Id, EventId, SceneId, Text;
        public bool Placeholder;
    }
    /// <summary>コタだけの固定日次実行。旧Simulatorを呼ばず、状態は既存型の単一インスタンスへ保持する。</summary>
    public sealed class KotaScenarioRunner
    {
        public string ScenarioId => "SATO_KOTA_RETURN_HOME_V1";
        public const string CatResearch = "S_INV_CAT", HumanResearch = "S_INV_HUMAN", HomeResearch = "S_INV_HOME", Watch = "S_WATCH";
        public const string Layout = "K_HOME_BASIC_LAYOUT", Risk = "K_DESK_RISK", Work = "K_SATO_OVERWORK", Deadline = "K_SATO_DEADLINE_CHANGE";
        public const string Break = "WORK_BREAK_ROUTINE_AVAILABLE";
        public readonly ObservationSimulationState State = new ObservationSimulationState();
        public readonly HashSet<string> Story = new HashSet<string>();
        public readonly Dictionary<int, List<KotaScenarioSlot>> Days = new Dictionary<int, List<KotaScenarioSlot>>();
        public readonly Dictionary<string, KotaScenarioShot> Shots = new Dictionary<string, KotaScenarioShot>();
        public readonly List<NNNActionDefinition> Actions = new List<NNNActionDefinition>();
        public readonly List<string> TodayShots = new List<string>();
        public readonly string DispatchSituation;
        public SatoConflictState Conflict { get; private set; }
        public SatoEndingType Ending { get; private set; }
        public SatoIncident Incident { get; private set; }
        public WatchOutcome WatchResult { get; private set; }
        public ObservationDayPhase Phase { get; private set; } = ObservationDayPhase.Completed;
        public bool ResultPending { get; private set; }
        public bool RequiresAction => State.CurrentDay >= 4 && State.CurrentDay <= 10;
        public CatReportResult Report { get; private set; }
        public InvestigationResult Investigation { get; private set; }
        public List<ObservationScene> Scenes { get; private set; } = new List<ObservationScene>();
        public string SelectedAction { get; private set; }
        public string PreviousSummary { get; private set; } = "派遣先での観察を始めます。";
        private bool open, evaluated;
        private readonly ObservationRouteDefinition legacy;
        private readonly Dictionary<string, int[]> windows = new Dictionary<string, int[]>();
        private readonly Dictionary<string, string> prerequisites = new Dictionary<string, string>();
        private readonly HashSet<string> startWorld = new HashSet<string>();
        public KotaScenarioRunner(ObservationRouteDefinition route, KotaScenarioInput input = null)
        {
            input = input ?? new KotaScenarioInput();
            if (input.DispatchSituation != "RETURN_HOME") throw new NotSupportedException("未対応の派遣シチュエーション: " + input.DispatchSituation);
            DispatchSituation = input.DispatchSituation; legacy = route;
            foreach (string id in input.Knowledge)
            {
                if (id == "K_KOTA_PLAY_PATTERN") State.PlayerKnowledgeFlags.UnionWith(new[] { SatoKotaObservationFactory.EveningKnowledge, SatoKotaObservationFactory.PlayKnowledge });
                else if (id == "K_KOTA_VERTICAL_NEED") State.PlayerKnowledgeFlags.UnionWith(new[] { SatoKotaObservationFactory.VerticalKnowledge, SatoKotaObservationFactory.ExplorationKnowledge });
                else State.PlayerKnowledgeFlags.Add(id == "K_KOTA_HUMAN_PROXIMITY" ? SatoKotaObservationFactory.ProximityKnowledge : id);
            }
            // 入力の可変コレクションを共有しない。派遣前履歴はDay0以前に限定する。
            foreach (var item in input.History)
            {
                if (item.Day > 0) throw new ArgumentException("派遣前履歴に派遣後のDAYがあります。");
                State.PlayerActionHistory.Add(new ObservationPlayerActionRecord { Day = item.Day, ActionId = item.ActionId, Time = item.Time });
            }
            KotaScenarioData.Build(this);
            Validate();
        }
        public void AddOperation(string id, string name, int from, int until, string story, string[] knowledge, params string[] world)
        {
            windows.Add(id, new[] { from, until }); prerequisites.Add(id, story);
            Actions.Add(new NNNActionDefinition(id, name, "DAY " + from + "〜" + until + " / 当日から反映", NNNActionKind.Operation,
                requiredKnowledgeTags: knowledge, effect: new OperationEffect(world)));
        }
        public void BeginDay(int day)
        {
            if (open || day != State.CurrentDay + 1 || day > 11) throw new InvalidOperationException("DAYは一度ずつ順番に開始します。");
            open = true; evaluated = false; State.CurrentDay = day; SelectedAction = null; Investigation = null; Report = null;
            ResultPending = false; TodayShots.Clear(); Scenes = new List<ObservationScene>(); WatchResult = WatchOutcome.NoChange;
            startWorld.Clear(); startWorld.UnionWith(State.WorldFlags);
            Phase = RequiresAction ? ObservationDayPhase.ActionSelection : ObservationDayPhase.Observing;
            if (!RequiresAction) EvaluateDay();
        }
        public List<NNNActionOption> Options()
        {
            return Actions.Select(a =>
            {
                if (a.Kind != NNNActionKind.Operation)
                {
                    var gains = Research(a.Id).Except(State.PlayerKnowledgeFlags).ToList();
                    var display = a.Kind == NNNActionKind.Investigation ? new NNNActionDefinition(a.Id, a.DisplayName,
                        gains.Count == 0 ? "新しい情報はありません（既知情報の再確認）" : "現在の状況を調べます。", a.Kind) : a;
                    return new NNNActionOption(display, NNNActionVisibility.Available, "");
                }
                var range = windows[a.Id]; string reason = null;
                if (State.CurrentDay < range[0] || State.CurrentDay > range[1]) reason = "実行期間外";
                else if (!Story.Contains(prerequisites[a.Id])) reason = "状況が未発生";
                else if (a.Effect.AddWorldFlags.All(State.WorldFlags.Contains)) reason = "実行済み・環境成立済み";
                if (reason != null) return new NNNActionOption(a, NNNActionVisibility.Hidden, reason);
                var missing = a.RequiredKnowledgeTags.Where(k => !State.PlayerKnowledgeFlags.Contains(k)).ToArray();
                return new NNNActionOption(a, missing.Length == 0 ? NNNActionVisibility.Available : NNNActionVisibility.VisibleLocked,
                    string.Join(" / ", missing.Select(Label)));
            }).ToList();
        }
        public void Choose(string id)
        {
            if (!open || !RequiresAction || Phase != ObservationDayPhase.ActionSelection || SelectedAction != null) throw new InvalidOperationException("ACTIONはDAY4〜10に一度だけです。");
            var option = Options().SingleOrDefault(x => x.Definition.Id == id);
            if (option == null || !option.IsAvailable) throw new InvalidOperationException("選択できないACTION: " + id);
            var before = Options().Where(x => x.IsAvailable && x.Definition.Kind == NNNActionKind.Operation).Select(x => x.Definition.Id).ToHashSet();
            SelectedAction = id;
            State.PlayerActionHistory.Add(new ObservationPlayerActionRecord { Day = State.CurrentDay, Time = 8, ActionId = id });
            var action = Actions.Single(x => x.Id == id);
            if (action.Kind == NNNActionKind.Operation) action.Effect.Apply(State);
            else if (action.Kind == NNNActionKind.Investigation)
            {
                var added = Research(id).Except(State.PlayerKnowledgeFlags).ToList(); State.PlayerKnowledgeFlags.UnionWith(added);
                var unlocked = Options().Where(x => x.IsAvailable && x.Definition.Kind == NNNActionKind.Operation && !before.Contains(x.Definition.Id)).Select(x => x.Definition.Id).ToList();
                Investigation = new InvestigationResult { InvestigationId = id, ResultText = added.Count == 0 ? "状況に新しい変化はありません。既知の情報を確認しました。" : string.Join("\n", added.Select(Label)),
                    AddedKnowledgeTags = added.AsReadOnly(), NewlyDiscoveredOperationIds = unlocked.AsReadOnly(), NewlyUnlockedOperationIds = unlocked.AsReadOnly() };
            }
            // 結果表示中も当日の観察は未確定。NEXTで初めて分岐を評価する。
            ResultPending = true; Phase = ObservationDayPhase.Completed;
        }
        private IEnumerable<string> Research(string id)
        {
            if (id == HomeResearch)
            {
                if (Story.Contains("KOTA_ENTERED_HOME")) yield return Layout;
                if (Story.Contains("SATO_DESK_TROUBLE_SEEN")) yield return Risk;
            }
            if (id == HumanResearch)
            {
                yield return "K_SATO_DAILY_ROUTINE";
                if (State.CurrentDay >= 4) yield return Work;
                if (Story.Contains("SATO_DEADLINE_MOVED_EARLIER")) yield return Deadline;
                if (Incident == SatoIncident.Accident) yield return "K_SATO_STRESS_RESPONSE";
                if (State.WorldFlags.Contains(Break) || State.WorldFlags.Contains(SatoKotaObservationFactory.PlayRoutine)) yield return "K_SATO_LIFE_CHANGE";
            }
            if (id == CatResearch)
            {
                if (Story.Contains("SATO_DESK_TROUBLE_SEEN"))
                {
                    yield return SatoKotaObservationFactory.ProximityKnowledge;
                    yield return SatoKotaObservationFactory.VerticalKnowledge;
                    yield return SatoKotaObservationFactory.ExplorationKnowledge;
                }
                if (Story.Contains("KOTA_NIGHT_ACTIVITY_SEEN"))
                { yield return SatoKotaObservationFactory.EveningKnowledge; yield return SatoKotaObservationFactory.PlayKnowledge; }
            }
        }
        public bool Has(string token)
        {
            if (token == "WATCH") return SelectedAction == Watch;
            if (token == "CONFLICT") return Conflict == SatoConflictState.Conflict;
            if (token == "REPAIRED") return Conflict == SatoConflictState.Reconciled;
            if (token == "ACCIDENT") return Incident == SatoIncident.Accident;
            return Story.Contains(token) || State.WorldFlags.Contains(token);
        }
        public void EvaluateDay()
        {
            if (!open || evaluated || (RequiresAction && SelectedAction == null)) throw new InvalidOperationException("未選択または二重のシナリオ実行です。");
            // 途中で条件エラーが起きても再実行して結果を二重適用できない。
            evaluated = true; ResultPending = false; Phase = ObservationDayPhase.Observing;
            foreach (var slot in Days[State.CurrentDay])
            {
                var matches = slot.Branches.Where(b => b.Required.All(Has) && !b.Excluded.Any(Has)).ToList();
                if (matches.Count != 1) throw new InvalidOperationException("分岐一致数 " + matches.Count + ": " + slot.Id);
                var branch = matches[0];
                foreach (string shot in branch.Shots) TodayShots.Add(shot);
                foreach (string result in branch.Results) ApplyResult(result);
            }
            // 同じ既存Sceneに対応する企画Shotは一度だけ再生し、既存Human LineのStepIndexを維持。
            var used = new HashSet<string>();
            foreach (var id in TodayShots)
            {
                var shot = Shots[id]; string key = shot.EventId + "/" + shot.SceneId;
                if (!used.Add(key)) continue;
                var e = legacy.Events.FirstOrDefault(x => x.Id == shot.EventId);
                var logs = e?.Logs.Where(x => (x.SceneId ?? "") == shot.SceneId).Select(x => new ObservationLogEntry {
                    LogId = x.LogId, EventId = e.Id, SceneId = shot.SceneId, Actor = x.Actor, ActionId = x.ActionId, Text = x.Text, Time = x.Time }).ToList();
                if (logs == null || logs.Count == 0) logs = new List<ObservationLogEntry> { new ObservationLogEntry {
                    LogId = id + "_SUMMARY", EventId = shot.EventId, SceneId = shot.SceneId, Actor = ObservationActor.Human, ActionId = "HUMAN_IDLE_STAND", Text = shot.Text, Time = 18 } };
                Scenes.Add(new ObservationScene { EventId = shot.EventId, SceneId = shot.SceneId, Logs = logs, IsPlaceholder = shot.Placeholder });
                State.OccurredEventIds.Add(shot.EventId);
            }
            if (State.CurrentDay <= 3)
            {
                var source = legacy.Events.Single(x => x.Id == Shots[TodayShots[0]].EventId);
                source.StateChange.Apply(State.Relationship);
                State.HistoryFlags.UnionWith(source.AddHistoryFlags);
            }
            Report = new CatReportResult { Day = State.CurrentDay, Id = "KOTA_SCENARIO_REPORT_" + State.CurrentDay,
                Text = State.CurrentDay <= 3 ? legacy.CatReports.Single(x => x.RequiredTodayEventId == Shots[TodayShots[0]].EventId).Text :
                    Conflict == SatoConflictState.Conflict ? "今日は、少し離れている。" : State.WorldFlags.Contains(SatoKotaObservationFactory.DeskSpot) ? "近く、落ち着く。" : "ここで、暮らす。" };
        }
        private void ApplyResult(string value)
        {
            if (value == "ACCIDENT") Incident = SatoIncident.Accident;
            else if (value == "AVOIDED") Incident = SatoIncident.Avoided;
            else if (value == "CONFLICT") Conflict = SatoConflictState.Conflict;
            else if (value == "REPAIRED") { Conflict = SatoConflictState.Reconciled; Story.Add("SATO_RELATIONSHIP_REPAIRED"); }
            else if (value == "ENDING_A") Ending = SatoEndingType.PersonalTime;
            else if (value == "ENDING_B") Ending = SatoEndingType.SharedWorkspace;
            else if (value == "ENDING_C") Ending = SatoEndingType.StillLearning;
            else if (value == "WATCH_ACTED") WatchResult = WatchOutcome.Acted;
            else if (value == "WATCH_NOTICED") { if (WatchResult != WatchOutcome.Acted) WatchResult = WatchOutcome.Noticed; }
            else if (value.StartsWith("W:")) State.WorldFlags.Add(value.Substring(2));
            else Story.Add(value);
        }
        public void CompleteObservation()
        { if (!evaluated || Phase != ObservationDayPhase.Observing) throw new InvalidOperationException(); Phase = ObservationDayPhase.CatReport; }
        public void CompleteReport()
        { if (Phase != ObservationDayPhase.CatReport) throw new InvalidOperationException(); Phase = ObservationDayPhase.Completed; }
        public void EndDay()
        {
            if (!open || !evaluated || ResultPending || Phase != ObservationDayPhase.Completed) throw new InvalidOperationException();
            PreviousSummary = string.Join(" / ", TodayShots.Take(2).Select(x => Shots[x].Text)); open = false;
        }
        public ObservationReview Review()
        {
            if (State.CurrentDay <= 3)
            {
                // 導入の確定Insight文言を再利用する。旧Simulatorを動かして表示を作らない。
                string eventId = Shots[TodayShots[0]].EventId;
                var definition = SatoKotaInsightFactory.Create().Single(x => x.Condition.TodayEvents.Contains(eventId));
                return new ObservationReview { SelectedInsightId = definition.Id, CurrentQuestion = definition.CurrentQuestion,
                    Updates = definition.Updates, Changes = definition.Changes };
            }
            var review = new ObservationReview { SelectedInsightId = "SCENARIO_" + State.CurrentDay, CurrentQuestion = "二人の生活はどう変わった？" };
            foreach (var shot in TodayShots.Select(x => Shots[x]).Reverse().Take(3).Reverse()) review.Updates.Add(new InsightEntry { Id = shot.Id, Text = shot.Text });
            if (SelectedAction == Watch) review.Changes.Add(new InsightEntry { Id = "WATCH", Text = "見守り：" + WatchLabel });
            foreach (var flag in State.WorldFlags.Except(startWorld).Take(2 - review.Changes.Count)) review.Changes.Add(new InsightEntry { Id = flag, Text = Label(flag) });
            return review;
        }
        public string WatchLabel => WatchResult == WatchOutcome.Acted ? "自発的な行動" : WatchResult == WatchOutcome.Noticed ? "気づき" : "変化なし";
        public string DayStartSummary => "前日の主な出来事\n" + PreviousSummary + "\n生活環境：" +
            (State.WorldFlags.Count == 0 ? "追加の工作なし" : string.Join(" / ", State.WorldFlags.Select(Label))) +
            "\n取得済み情報 " + State.PlayerKnowledgeFlags.Count + "件：" + string.Join(" / ", State.PlayerKnowledgeFlags.Take(3).Select(Label)) +
            (State.PlayerKnowledgeFlags.Count > 3 ? " ほか（F1で一覧）" : "");
        public void Validate()
        {
            if (Days.Count != 11) throw new InvalidOperationException("DAY定義不足");
            foreach (var shot in Shots.Values.Where(x => !x.Placeholder))
                if (!legacy.Events.Any(e => e.Id == shot.EventId && e.Logs.Any(log => (log.SceneId ?? "") == shot.SceneId)))
                    throw new InvalidOperationException("既存Scene参照欠落: " + shot.Id);
            foreach (var slot in Days.Values.SelectMany(x => x))
                foreach (var branch in slot.Branches)
                {
                    if (branch.Required.Intersect(branch.Excluded).Any()) throw new InvalidOperationException("矛盾条件: " + slot.Id);
                    foreach (var id in branch.Shots) if (!Shots.ContainsKey(id)) throw new InvalidOperationException("Shot欠落: " + id);
                }
        }
        public static string Label(string id) => KotaScenarioData.Labels.TryGetValue(id, out var label) ? label : id;
    }
}
