using System;
using System.Collections.Generic;
using K = NNN.SatoKotaObservationFactory;
namespace NNN
{
    /// <summary>固定列・条件・結果のデータ。空Shotの明示枝を含め、各枠は必ず一つだけ一致する。</summary>
    public static class KotaScenarioData
    {
        public static readonly Dictionary<string, string> Labels = new Dictionary<string, string> {
            { KotaScenarioRunner.Layout, "室内の家具・用品の配置" }, { KotaScenarioRunner.Risk, "机上の落としやすい小物" },
            { KotaScenarioRunner.Work, "佐藤は仕事中に休憩を取りにくい" }, { KotaScenarioRunner.Deadline, "仕事の締め切りが前倒しされた" },
            { K.ProximityKnowledge, "コタは佐藤の作業場所へ近づく" }, { K.VerticalKnowledge, "コタは高い場所へ登る" },
            { K.ExplorationKnowledge, "コタは室内を探索する" }, { K.EveningKnowledge, "夕方から夜に活動が増える" },
            { K.PlayKnowledge, "動く玩具に強く反応する" }, { K.PlayRoutine, "遊ぶ習慣" }, { K.VerticalRoute, "登ってよい高所動線" },
            { K.Tower, "猫タワー" }, { K.DeskSpot, "机横の猫用スペース" }, { K.DeskCleared, "危険な机上小物の収納" },
            { KotaScenarioRunner.Break, "仕事と休憩の区切り" }, { "K_SATO_DAILY_ROUTINE", "佐藤の生活時間" },
            { "K_SATO_STRESS_RESPONSE", "仕事中のトラブルへの反応" }, { "K_SATO_LIFE_CHANGE", "遊び・休憩による生活の変化" }
        };
        public static readonly string[] Guided = { "", "", "", KotaScenarioRunner.HumanResearch, KotaScenarioRunner.HomeResearch,
            KotaScenarioRunner.CatResearch, "S_OP02", "S_OP04", KotaScenarioRunner.Watch, KotaScenarioRunner.Watch, "" };
        public static void Build(KotaScenarioRunner r)
        {
            r.Actions.Add(new NNNActionDefinition(KotaScenarioRunner.CatResearch, "コタの行動", "観察済みの行動から調べます。", NNNActionKind.Investigation));
            r.Actions.Add(new NNNActionDefinition(KotaScenarioRunner.HumanResearch, "佐藤の生活", "仕事と生活の状況を調べます。", NNNActionKind.Investigation));
            r.Actions.Add(new NNNActionDefinition(KotaScenarioRunner.HomeResearch, "室内環境", "配置や小物を調べます。", NNNActionKind.Investigation));
            r.AddOperation("S_OP01", "机の小物整理", 5, 7, "SATO_DESK_TROUBLE_SEEN", new[] { KotaScenarioRunner.Risk }, K.DeskCleared);
            r.AddOperation("S_OP02", "遊び習慣", 5, 7, "KOTA_NIGHT_ACTIVITY_SEEN", new[] { K.EveningKnowledge, K.PlayKnowledge }, K.PlayRoutine);
            r.AddOperation("S_OP03", "高所動線", 6, 8, "SATO_DESK_TROUBLE_SEEN", new[] { K.VerticalKnowledge, K.ExplorationKnowledge, KotaScenarioRunner.Layout }, K.VerticalRoute, K.Tower);
            r.AddOperation("S_OP04", "仕事と休憩の区切り", 7, 9, "SATO_DESK_TROUBLE_SEEN", new[] { KotaScenarioRunner.Work }, KotaScenarioRunner.Break);
            r.AddOperation("S_OP05", "机横スペース", 8, 10, "SATO_DESK_TROUBLE_SEEN", new[] { K.ProximityKnowledge, KotaScenarioRunner.Layout }, K.DeskSpot);
            r.Actions.Add(new NNNActionDefinition(KotaScenarioRunner.Watch, "見守る", "今日の二人に任せます。変化がないこともあります。", NNNActionKind.Skip));
            string[] texts = {
                "佐藤とコタが住宅街で初めて出会った。", "佐藤は昨日の猫と再会した。", "コタは帰宅する佐藤を追った。",
                "公園で初接触", "公園で交流", "公園で再会", "公園から追従", "マンションで初接触", "マンションで再会", "玄関前で接近",
                "コタが自分から家へ入った。", "コタは初めての室内を探索した。", "佐藤は食事・水・トイレ・寝床を準備した。", "コタは食事と水を利用した。", "コタはこの家で初めての夜を過ごした。",
                "コタは佐藤の仕事机へ近づいた。", "コタは仕事机に登った。", "コタが机のペンを落とした。", "夜、コタが室内を走り回った。", "佐藤は夜遅くまで仕事を続け、疲れた様子を見せた。",
                "佐藤が自分から玩具を取り出して遊んだ。", "佐藤は帰宅後に遊ぶ時間を取った。", "コタは高い場所を探索した。", "遊んだあとのコタは休んだ。", "コタは夜も活動を続けた。",
                "コタが高所動線を利用した。", "コタは再び仕事机へ近づいた。", "佐藤の仕事の締め切りが前倒しになった。", "佐藤は仕事と休憩の時間を調整した。", "佐藤は自分から机上の危険な小物を収納した。",
                "佐藤が締め切り前の仕事に集中した。", "机上の小物が倒れ、仕事に影響した。", "小物が収納されていたため大きな事故はなかった。", "佐藤が強く反応し、コタは離れた。", "コタは窓辺で佐藤から距離を取った。",
                "佐藤が移動するとコタが追った。", "コタが佐藤の近くで休んだ。", "佐藤が床に座って待つとコタが近づいた。", "コタが机横の専用スペースで休んだ。",
                "佐藤は締め切り前夜の仕事を進めた。", "危険な机上の小物は収納されたままだ。", "二人は再び近づいて過ごした。", "二人は少し距離を残して過ごした。", "佐藤は仕事を提出した。",
                "佐藤は仕事を区切り、コタと過ごす自分の時間を取り戻した。", "コタは整えられた高い場所で休んだ。", "コタは机横で休み、二人は仕事場を共有した。", "佐藤は自分で始めた習慣を続けた。", "課題を残しながら、二人は暮らし方を探している。" };
            int n = 0;
            foreach (var group in new[] { "D:15", "L:15", "M:9", "E:10" })
            {
                var parts = group.Split(':');
                for (int i = 1; i <= int.Parse(parts[1]); i++)
                {
                    string id = parts[0] + i.ToString("00");
                    r.Shots.Add(id, new KotaScenarioShot { Id = id, EventId = "KOTA_SCENARIO_" + id, SceneId = "PLACEHOLDER", Text = texts[n++], Placeholder = true });
                }
            }
            Map(r,"D01",K.Contact,"STREET"); Map(r,"D02",K.Entry,"REUNION"); Map(r,"D03",K.Entry,"REUNION");
            Map(r,"D11",K.Entry,"ENTRANCE"); Map(r,"D12",K.Entry,"EXPLORE");
            Map(r,"D13",K.Living,"PREPARE"); Map(r,"D14",K.Living,"USE"); Map(r,"D15",K.Living,"NIGHT");
            Map(r,"L01",K.DeskTrouble,""); Map(r,"L02",K.DeskTrouble,""); Map(r,"L03",K.DeskTrouble,"");
            Map(r,"L04",K.Night,""); Map(r,"L08",K.VerticalInterest,"LIVING"); Map(r,"L10",K.NightRun,"");
            Map(r,"L11",K.VerticalResponse,"LIVING"); Map(r,"L12",K.VerticalInterest,"DESK"); Map(r,"M06",K.Proximity,"");
            // 他のShotは部分的に似た素材があっても別の事実なので、まず明示Placeholderとする。
            for (int day = 1; day <= 11; day++) r.Days.Add(day,new List<KotaScenarioSlot>());
            Common(r,1,"CONTACT","D01","SATO_FIRST_CONTACT");
            Common(r,2,"ENTRY","D02,D03,D11,D12","KOTA_ENTERED_HOME");
            Common(r,3,"LIVING","D13,D14,D15","KOTA_COHABITATION_STARTED");
            Common(r,4,"DESK","L01,L02,L03","SATO_DESK_TROUBLE_SEEN");
            Optional(r,4,"NOTICE","WATCH","","","WATCH_NOTICED,SATO_NOTICED_DESK_RISK");
            Common(r,5,"NIGHT","L04,L05","KOTA_NIGHT_ACTIVITY_SEEN");
            Optional(r,5,"SELF_DESK","WATCH,SATO_NOTICED_DESK_RISK",K.DeskCleared,"L15","WATCH_ACTED,SATO_SELF_CLEARED_DESK,W:"+K.DeskCleared);
            Optional(r,5,"NOTICE_PLAY","WATCH","","","WATCH_NOTICED,SATO_NOTICED_PLAY");
            Optional(r,6,"SELF_PLAY","WATCH,SATO_NOTICED_PLAY",K.PlayRoutine,"L06","WATCH_ACTED,SATO_SELF_STARTED_PLAY,W:"+K.PlayRoutine);
            Common(r,6,"EXPLORE","L08","SATO_NOTICED_VERTICAL_NEED");
            Either(r,6,"NIGHT_RESPONSE",K.PlayRoutine,"L07,L09","L10");
            Optional(r,6,"ROUTE",K.VerticalRoute,"","L11",""); Common(r,6,"REAPPROACH","L12","");
            Common(r,7,"DEADLINE","L13","SATO_DEADLINE_MOVED_EARLIER");
            Common(r,7,"WORK","L14","");
            Optional(r,7,"PLAY_ROUTINE",K.PlayRoutine,"","L07,L09","");
            Optional(r,7,"NOTICE_BREAK","WATCH","","","WATCH_NOTICED,SATO_NOTICED_BREAK");
            Optional(r,7,"ROUTE",K.VerticalRoute,"","L11","");
            Optional(r,8,"SELF_BREAK","WATCH,SATO_NOTICED_BREAK,"+K.PlayRoutine,KotaScenarioRunner.Break,"L14","WATCH_ACTED,SATO_SELF_TOOK_BREAK,W:"+KotaScenarioRunner.Break);
            Common(r,8,"CRISIS","M01","SATO_WORK_CRISIS_STARTED");
            Slot(r,8,"INCIDENT", B(K.DeskCleared,"","M03","AVOIDED"), B("",K.DeskCleared,"M02","ACCIDENT"));
            Optional(r,8,"REACTION","ACCIDENT",KotaScenarioRunner.Break,"M04","CONFLICT");
            Optional(r,8,"DISTANCE","CONFLICT","","M05","");
            Optional(r,8,"REFLECT","WATCH,CONFLICT","","","WATCH_NOTICED,SATO_REFLECTED_ON_CONFLICT");
            Optional(r,8,"ROUTE",K.VerticalRoute,"","L11","");
            Optional(r,8,"DESK_SPOT",K.DeskSpot,"","M09","");
            Common(r,9,"REVIEW","","SATO_RELATIONSHIP_REVIEW");
            Slot(r,9,"PROXIMITY",B("CONFLICT","","M05",""),B("","CONFLICT","M06,M07",""));
            Optional(r,9,"RECONCILE","WATCH,CONFLICT,SATO_REFLECTED_ON_CONFLICT","","M08","REPAIRED,WATCH_ACTED,SATO_SELF_RECONCILED");
            Optional(r,9,"REFLECT","WATCH,CONFLICT","","","WATCH_NOTICED,SATO_REFLECTED_ON_CONFLICT");
            Optional(r,9,"DESK_SPOT",K.DeskSpot,"","M09","");
            Common(r,10,"EVE","E01","SATO_DEADLINE_EVE");
            Optional(r,10,"SELF_RECONCILE","WATCH,CONFLICT,SATO_REFLECTED_ON_CONFLICT","","M08","REPAIRED,WATCH_ACTED,SATO_SELF_RECONCILED");
            // 工作で生活が変わった場合の自然な修復。WATCHを選ぶことを必須にしない。
            Optional(r,10,"NATURAL_REPAIR","CONFLICT,"+K.DeskSpot+","+KotaScenarioRunner.Break,"","E03","REPAIRED");
            Optional(r,10,"STORED",K.DeskCleared,"","E02","");
            Slot(r,10,"RELATIONSHIP",B("CONFLICT","","E04",""),B("REPAIRED","","E03",""),B("","CONFLICT,REPAIRED","",""));
            Optional(r,10,"DESK_SPOT",K.DeskSpot,"","M09","");
            Optional(r,10,"END_WORK","WATCH,"+KotaScenarioRunner.Break,"CONFLICT","","WATCH_ACTED,SATO_SELF_ENDED_WORK");
            Common(r,11,"SUBMIT","E05","SATO_WORK_SUBMITTED");
            Slot(r,11,"ENDING",B("CONFLICT","","E10","ENDING_C"),
                B(K.PlayRoutine+","+KotaScenarioRunner.Break,"CONFLICT","E06","ENDING_A"),
                B(K.DeskSpot,"CONFLICT,"+K.PlayRoutine,"E08","ENDING_B"),
                B(K.DeskSpot+","+K.PlayRoutine,"CONFLICT,"+KotaScenarioRunner.Break,"E08","ENDING_B"),
                B("","CONFLICT,"+K.PlayRoutine+","+K.DeskSpot,"E10","ENDING_C"),
                B(K.PlayRoutine,"CONFLICT,"+KotaScenarioRunner.Break+","+K.DeskSpot,"E10","ENDING_C"));
            Optional(r,11,"HIGH",K.VerticalRoute,"","E07","");
            Optional(r,11,"SELF","SATO_SELF_STARTED_PLAY","CONFLICT","E09","");
        }
        static string[] Split(string s) => string.IsNullOrEmpty(s) ? Array.Empty<string>() : s.Split(',');
        static KotaScenarioBranch B(string required,string excluded,string shots,string results) => new KotaScenarioBranch { Required=Split(required),Excluded=Split(excluded),Shots=Split(shots),Results=Split(results) };
        static void Slot(KotaScenarioRunner r,int d,string id,params KotaScenarioBranch[] branches) => r.Days[d].Add(new KotaScenarioSlot { Id=d+"/"+id,Branches=new List<KotaScenarioBranch>(branches) });
        static void Common(KotaScenarioRunner r,int d,string id,string shots,string results) => Slot(r,d,id,B("","",shots,results));
        static void Either(KotaScenarioRunner r,int d,string id,string flag,string yes,string no) => Slot(r,d,id,B(flag,"",yes,""),B("",flag,no,""));
        static void Optional(KotaScenarioRunner r,int d,string id,string required,string excluded,string shots,string results)
        {
            // AND条件の否定を排他的な最初の不一致へ展開。複数条件が欠けても重複一致しない。
            var branches = new List<KotaScenarioBranch> { B(required,excluded,shots,results) };
            var seenYes = new List<string>(); var seenNo = new List<string>();
            foreach (var token in Split(required)) { branches.Add(B(string.Join(",",seenYes),string.Join(",",seenNo)+ (seenNo.Count>0?",":"")+token,"","")); seenYes.Add(token); }
            foreach (var token in Split(excluded)) { branches.Add(B(string.Join(",",seenYes)+ (seenYes.Count>0?",":"")+token,string.Join(",",seenNo),"","")); seenNo.Add(token); }
            Slot(r,d,id,branches.ToArray());
        }
        static void Map(KotaScenarioRunner r,string id,string e,string scene) { r.Shots[id].EventId=e; r.Shots[id].SceneId=scene; r.Shots[id].Placeholder=false; }
    }
}
