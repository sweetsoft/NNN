using System.Collections.Generic;
using System.Linq;
using static NNN.SatoKotaObservationFactory;

namespace NNN
{
    /// <summary>導入だけの演出データ。座標・状態遷移・DAY分岐をPresenterへ持ち込まない。</summary>
    public static class SatoKotaIntroPresentation
    {
        public static readonly string[] Supplies = { "FOOD_BOWL", "WATER_BOWL", "CAT_TOILET", "CAT_BED" };
        public static void Configure(ObservationPresentationDefinition d)
        {
            d.Stages.RemoveAll(x => x.EventId == Contact || x.EventId == Entry || x.EventId == Living);
            d.LogStages.RemoveAll(x => x.EventId == Contact || x.EventId == Entry || x.EventId == Living);
            d.PreviewFirstSceneOnDayStart = true;
            foreach (var binding in d.LogStages.Where(x => x.EventId == DeskTrouble))
                binding.Steps.RemoveAll(x => x.Line != null &&
                    (x.Line.Text == "そこは仕事するところ" || x.Line.Text == "……また来た"));
            foreach (var id in new[] { "HUMAN_DOOR", "CAT_DRINK", "CAT_SLEEP" })
                if (!d.Actions.Exists(x => x.ActionId == id)) d.Actions.Add(new ActionMotionBinding { ActionId = id, Motion = ActorMotion.Idle });
            Stage(d, Contact, "STREET", "RESIDENTIAL_EVENING", "Human_Return", "Cat_Street");
            Step(d, Contact, "STREET", 0, Act(ObservationActor.Human, "HUMAN_WALK", "Human_Meet"));
            Step(d, Contact, "STREET", 2, Act(ObservationActor.Cat, "CAT_APPROACH", "Cat_Meet"));
            Stage(d, Entry, "REUNION", "RESIDENTIAL_EVENING", "Human_Meet", "Cat_Street");
            Step(d, Entry, "REUNION", 1, Act(ObservationActor.Cat, "CAT_APPROACH", "Cat_Meet"));
            Step(d, Entry, "REUNION", 2, Act(ObservationActor.Human, "HUMAN_WALK", "Human_Gate"));
            Step(d, Entry, "REUNION", 3, Act(ObservationActor.Cat, "CAT_FOLLOW", "Cat_Gate"));
            Stage(d, Entry, "ENTRANCE", "HOME_ENTRANCE_EVENING", "Human_Threshold", "Cat_Threshold");
            Step(d, Entry, "ENTRANCE", 1, Act(ObservationActor.Human, "HUMAN_WALK", "Human_Inside"));
            Step(d, Entry, "ENTRANCE", 2, Act(ObservationActor.Cat, "CAT_ENTER_HOME", "Cat_Inside"));
            Stage(d, Entry, "EXPLORE", "INTRO_HOME_EVENING", "Human_Inside", "Cat_Inside");
            Step(d, Entry, "EXPLORE", 0, Act(ObservationActor.Cat, "CAT_EXPLORE", "Cat_UnderFurniture"));
            Step(d, Entry, "EXPLORE", 1, Act(ObservationActor.Cat, "CAT_SNIFF", "Cat_UnderFurniture"));
            Step(d, Entry, "EXPLORE", 2, Act(ObservationActor.Cat, "CAT_WALK", "Cat_ExploreBack"));
            Stage(d, Living, "PREPARE", "INTRO_HOME_EVENING", "Human_Supplies", "Cat_Inside");
            Step(d, Living, "PREPARE", 0, Act(ObservationActor.Human, "HUMAN_PLACE"), Show("FOOD_BOWL"), Show("WATER_BOWL"));
            Step(d, Living, "PREPARE", 1, Act(ObservationActor.Human, "HUMAN_PLACE"), Show("CAT_TOILET"), Show("CAT_BED"));
            Stage(d, Living, "USE", "INTRO_HOME_EVENING", "Human_Inside", "Cat_Food", true);
            Step(d, Living, "USE", 1, Act(ObservationActor.Cat, "CAT_WALK", "Cat_Water", .5f), Act(ObservationActor.Cat, "CAT_DRINK"));
            Stage(d, Living, "NIGHT", "INTRO_HOME_NIGHT", "Human_Inside", "Cat_IntroBed", true);
            Step(d, Living, "NIGHT", 1, Act(ObservationActor.Human, "HUMAN_WALK", "Human_PassBed"));
            AddLine(d, Contact, "STREET", 2, "D01_SATO_FRIENDLY_CAT", "……人懐っこいな");
            AddDepartureLine(d);
            D01ProposedLines.Apply(d);
            AddLine(d, Entry, "REUNION", 0, "D02_SATO_RECOGNIZE_CAT", "あ、昨日の猫");
            AddLine(d, Entry, "REUNION", 3, "D03_SATO_FOLLOWING_ME", "……ついてくるの？", PresentationLineType.Spoken);
            AddLine(d, Entry, "ENTRANCE", 2, "D11_SATO_WAIT", "え、ちょっと", PresentationLineType.Spoken);
            AddLine(d, Entry, "EXPLORE", 3, "D12_SATO_WHAT_NOW", "……どうしよう");
            AddLine(d, Living, "PREPARE", 1, "D13_SATO_BASIC_SUPPLIES", "とりあえず、これくらいあれば……");
            AddLine(d, Living, "NIGHT", 3, "D15_SATO_STAYING_HERE", "帰る気、ないのかな");
            AddLine(d, DeskTrouble, "", 2, "L02_SATO_WORKSPACE", "そこは仕事するところ", PresentationLineType.Spoken);
            AddLine(d, DeskTrouble, "", 5, "L03_SATO_BACK_AGAIN", "……また来た");
        }
        /// <summary>既存の確定台詞を保持したまま、退場前の一言だけを追加する。</summary>
        public static void AddDepartureLine(ObservationPresentationDefinition d)
        {
            var binding = d.FindStep(Contact, "STREET", 6);
            if (binding == null)
            {
                binding = new LogStageBinding { EventId = Contact, SceneId = "STREET", StepIndex = 6 };
                d.LogStages.Add(binding);
                binding.Steps.Add(Act(ObservationActor.Human, "HUMAN_WALK", "Human_Out", 3));
            }
            if (!binding.Steps.Any(s => s.Line != null && s.Line.Text == "……そろそろ帰らないと"))
                binding.Steps.Add(new PresentationStep { Line = new PresentationLine {
                    LineId = "D01_SATO_TIME_TO_GO_HOME", Text = "……そろそろ帰らないと", LineType = PresentationLineType.Mutter, DurationSeconds = 2.5f } });
        }
        private static void AddLine(ObservationPresentationDefinition d, string e, string scene, int index, string lineId, string text,
            PresentationLineType type = PresentationLineType.Mutter)
        {
            var binding = d.FindStep(e, scene, index);
            if (binding == null) { binding = new LogStageBinding { EventId = e, SceneId = scene, StepIndex = index }; d.LogStages.Add(binding); }
            // 旧fallbackの動作を保持してから反応を後置。Simulationの事実ログは読むだけ。
            if (binding.Steps.Count == 0)
            {
                var log = CreateRoute().Events.Single(x => x.Id == e).Logs.Where(x => (x.SceneId ?? "") == scene).ElementAt(index);
                binding.Steps.Add(Act(log.Actor, log.ActionId, binding.CatDestination, 1.5f));
            }
            binding.Steps.Add(new PresentationStep { Line = new PresentationLine { LineId = lineId, Text = text, LineType = type, DurationSeconds = 2.5f } });
        }
        private static void Stage(ObservationPresentationDefinition d, string e, string scene, string background, string human, string cat, bool supplies = false)
        {
            var stage = new SceneStageBinding { EventId = e, SceneId = scene, BackgroundId = background, HumanStartPoint = human, CatStartPoint = cat };
            foreach (string id in Supplies) stage.PropSetups.Add(new ScenePropSetup { PropId = id, Visible = supplies });
            d.Stages.Add(stage);
        }
        private static void Step(ObservationPresentationDefinition d, string e, string scene, int index, params PresentationStep[] steps)
            => d.LogStages.Add(new LogStageBinding { EventId = e, SceneId = scene, StepIndex = index, Steps = new List<PresentationStep>(steps) });
        private static PresentationStep Act(ObservationActor actor, string action, string target = null, float duration = 1.2f)
            => new PresentationStep { Actor = actor, ActionId = action, TargetPointId = target, DurationSeconds = duration };
        private static PresentationStep Show(string id) => new PresentationStep { TargetPropId = id, PropState = ScenePropState.Normal, DurationSeconds = .15f };
    }
}
