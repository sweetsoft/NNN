#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NNN.Editor
{
    /// <summary>説明のないStageに、日本語の観察内容から編集用コメントを補う。手入力済みの説明は保持する。</summary>
    public static class StageCommentSetup
    {
        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.delayCall += Apply;

        [MenuItem("NNN/Playable/Fill Empty Stage Comments")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Fill("Assets/Playable/Kota/SatoKotaPresentation.asset", SatoKotaObservationFactory.CreateRoute());
            Fill("Assets/Playable/SatoHachiPresentation.asset", SatoHachiObservationFactory.CreateRoute());
        }
        private static void Fill(string path, ObservationRouteDefinition route)
        {
            var definition = AssetDatabase.LoadAssetAtPath<ObservationPresentationDefinition>(path);
            if (definition == null) return;
            bool changed = false;
            foreach (var stage in definition.Stages)
            {
                string previous = stage.Comment;
                var observation = route.Events.FirstOrDefault(x => x.Id == stage.EventId);
                var logs = observation?.Logs.Where(x => (x.SceneId ?? "") == (stage.SceneId ?? "")).ToArray();
                if (string.IsNullOrWhiteSpace(stage.Comment))
                {
                if (logs == null || logs.Length == 0)
                {
                    Debug.LogWarning("Stage説明の元となる観察がありません: " + stage.EventId + "/" + stage.SceneId, definition);
                    continue;
                }
                // 冒頭と結末で場面を要約。複数Shotのイベントでも、そのShot内のログだけを使用する。
                stage.Comment = logs[0].Text;
                if (logs.Length > 1 && logs[logs.Length - 1].Text != stage.Comment)
                    stage.Comment += "\n" + logs[logs.Length - 1].Text;
                }
                // 説明本文は保持し、生成した背景注記だけを更新する。再実行しても重複しない。
                string body = System.Text.RegularExpressions.Regex.Replace(stage.Comment, @"\n?\(背景：[^\r\n]*\)$", "");
                stage.Comment = body + "\n(背景：" + StageLocation(stage) + "／時間帯：" + StageTime(logs) + ")";
                changed |= previous != stage.Comment;
            }
            if (!changed) return;
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssetIfDirty(definition);
            Debug.Log("Stage日本語説明を保存: " + path + " / " + definition.Stages.Count + "件");
        }
        // 背景名ではなく、そのShotの観察ログ時刻から算出する。HOME共通背景にも時刻を付けられる。
        private static string StageTime(ObservationLogTemplate[] logs)
        {
            if (logs == null || logs.Length == 0) return "未指定";
            float start = logs.Min(x => x.Time), end = logs.Max(x => x.Time);
            string period = start < 5 ? "深夜" : start < 11 ? "朝" : start < 16 ? "昼" : start < 19 ? "夕方" : "夜";
            string first = Clock(start), last = Clock(end);
            return period + " " + first + (first == last ? "" : "〜" + last);
        }
        private static string Clock(float hour)
        {
            int minutes = Mathf.RoundToInt(hour * 60);
            return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
        }
        private static string StageLocation(SceneStageBinding stage)
        {
            string place;
            switch (stage.EventId)
            {
                case "KOTA_DESK_INTERRUPTION":
                case "KOTA_HUMAN_ADAPT_ENVIRONMENT":
                case "KOTA_NORMAL_DESK_VISIT": place = "自宅の仕事場・作業机"; break;
                case "KOTA_SHARED_DESK_SPACE":
                case "KOTA_NORMAL_NEAR_DESK": place = "自宅の仕事場・机横の猫スペース"; break;
                case "KOTA_FOLLOW_HUMAN": place = "自宅の仕事場・作業机から部屋の反対側"; break;
                case "KOTA_VERTICAL_EXPLORATION":
                case "KOTA_ALLOWED_ROUTE_RESPONSE": place = stage.SceneId == "DESK" ? "自宅の仕事場・作業机" : "自宅のリビング・棚／高所"; break;
                case "KOTA_PLAY_ROUTINE_RESPONSE": place = stage.SceneId == "DESK" ? "自宅の仕事場・作業机" : "自宅のリビング・遊び場"; break;
                case "KOTA_ENTER_HOME":
                    place = stage.SceneId == "REUNION" ? "住宅街・自宅までの帰り道" :
                        stage.SceneId == "ENTRANCE" ? "自宅の玄関" : "自宅のリビング・家具の周辺"; break;
                case "KOTA_START_COHABITATION":
                    place = stage.SceneId == "PREPARE" ? "自宅のリビング・猫用品の設置場所" :
                        stage.SceneId == "USE" ? "自宅のリビング・食事／水飲み場" : "自宅のリビング・猫の寝床"; break;
                case "KOTA_FIRST_CONTACT": place = "住宅街・自宅近くの路上"; break;
                case "REL_OUTSIDE_REQUEST":
                case "NORMAL_OUTSIDE_REQUEST": place = "自宅の玄関・ドア前"; break;
                case "REL_ENTER_HOME": place = "自宅の玄関からリビング"; break;
                case "REL_USE_TOWER_AND_RETURN_TO_DOOR": place = "自宅のリビング・タワーから玄関"; break;
                case "NORMAL_USE_TOWER":
                case "KOTA_NORMAL_TOWER_JUMP": place = "自宅のリビング・キャットタワー"; break;
                case "NORMAL_VERTICAL_PATROL": place = "自宅のリビング・棚から窓辺"; break;
                case "NORMAL_LOOK_WINDOW": place = "自宅のリビング・窓辺"; break;
                case "NORMAL_HOME_REST":
                case "KOTA_NORMAL_REST": place = "自宅のリビング・猫の寝床"; break;
                case "REL_SHOPPING_STREET_SHORT_TRIP":
                    place = stage.SceneId == "DEPARTURE" ? "自宅の玄関・出発準備" :
                        stage.SceneId == "RETURN" ? "自宅のリビング・帰宅後" : "商店街"; break;
                default: place = stage.BackgroundId.StartsWith("HOME") || stage.BackgroundId.StartsWith("INTRO_HOME")
                        ? "自宅のリビング" : BackgroundLabel(stage.BackgroundId); break;
            }
            if (stage.BackgroundId.EndsWith("EVENING")) place += "・夕方";
            else if (stage.BackgroundId.EndsWith("NIGHT")) place += "・夜";
            else if (stage.BackgroundId.EndsWith("DAY")) place += "・昼";
            return place;
        }
        private static string BackgroundLabel(string id)
        {
            switch (id)
            {
                case "HOME": return "自宅";
                case "HOME_DAY": return "自宅・昼";
                case "HOME_EVENING": return "自宅・夕方";
                case "HOME_NIGHT": return "自宅・夜";
                case "HOME_ENTRANCE_EVENING": return "自宅の玄関・夕方";
                case "INTRO_HOME_EVENING": return "導入用の室内・夕方";
                case "INTRO_HOME_NIGHT": return "導入用の室内・夜";
                case "RESIDENTIAL_EVENING": return "住宅街・夕方";
                case "SHOPPING_STREET": return "商店街";
                default: return string.IsNullOrEmpty(id) ? "未指定" : id;
            }
        }
    }
}
#endif
