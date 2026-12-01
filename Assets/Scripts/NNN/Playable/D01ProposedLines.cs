using System.Linq;
namespace NNN
{
    /// <summary>採用したv1.3のD01追加台詞。既存台詞・Simulation状態は変更しない。</summary>
    public static class D01ProposedLines
    {
        public static readonly string[] Ids = { "D01_SATO_MORE_MESSAGES", "D01_SATO_NOTICE_CAT", "D01_SATO_FRIENDLY_REACTION", "D01_SATO_WHY_SO_CLOSE", "D01_SATO_CAT_REPLIED", "D01_SATO_WORK_REMINDER", "D01_SATO_SORRY_TIME_TO_GO", "D01_SATO_GOODBYE" };
        public static readonly string[] Texts = { "……まだ来るのか、連絡", "ん？ ……猫？", "え、なに。人懐っこいな、お前", "……どうしたの？ そんなにくっついて", "ふふっ。返事した", "……あ、仕事", "ごめんね。そろそろ帰らないと", "……じゃあね" };
        public static readonly double[] Times = { 2.9, 9.9, 14.1, 16.2, 17.4, 18.8, 21.5, 24.0 };
        public static void Apply(ObservationPresentationDefinition d)
        {
            var binding=d.FindStep(SatoKotaObservationFactory.Contact,"STREET",6);
            if(binding==null) {binding=new LogStageBinding{EventId=SatoKotaObservationFactory.Contact,SceneId="STREET",StepIndex=6};d.LogStages.Add(binding);}
            for(int i=0;i<Ids.Length;i++)
                if(!d.LogStages.SelectMany(b=>b.Steps).Any(s=>s.Line?.LineId==Ids[i]))
                    binding.Steps.Add(new PresentationStep{Line=new PresentationLine{LineId=Ids[i],Text=Texts[i],DurationSeconds=2.5f,LineType=PresentationLineType.Spoken}});
        }
    }
}
