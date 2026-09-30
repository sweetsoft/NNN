#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace NNN.Editor
{
    public static class EventShotVerification
    {
        public static List<string> Errors(GameObject prefab, SceneStageBinding shot, ObservationPresentationDefinition definition, ObservationStageTarget[] actors)
        {
            var errors = new List<string>();
            var stage = prefab == null ? null : prefab.GetComponent<ObservationStageView>();
            if (stage == null) { errors.Add("Missing StageView on root"); return errors; }
            Duplicate(stage.StagePoints.Select(x => x.Id), "Point", errors);
            Duplicate(stage.StageTargets.Select(x => x.Id).Concat(actors.Select(x => x.Id)), "Target", errors);
            Duplicate(stage.StageProps.Select(x => x.Id), "Prop", errors);
            foreach (var target in stage.StageTargets.Concat(actors)) Duplicate(target.Anchors.Select(x => x.Id), target.Id + " Anchor", errors);
            Action<string> point = id => { if (!string.IsNullOrEmpty(id) && stage.ResolvePoint(id) == null) errors.Add("Missing Point " + id); };
            Action<string> prop = id => { if (!string.IsNullOrEmpty(id) && !stage.StageProps.Any(x => x.Id == id)) errors.Add("Missing Prop " + id); };
            point(shot.HumanStartPoint); point(shot.CatStartPoint); point(shot.CatDestination);
            foreach (var setup in shot.PropSetups.Concat(definition.WorldPropSetups)) { point(setup.PointId); prop(setup.PropId); }
            foreach (var binding in definition.LogStages.Where(x => x.EventId == shot.EventId && (x.SceneId ?? "") == (shot.SceneId ?? "")))
            {
                point(binding.HumanMarker); point(binding.CatMarker); point(binding.CatDestination); point(binding.PropDestination); prop(binding.PropId);
                foreach (var step in binding.Steps)
                {
                    point(step.StartPointId); point(step.DestinationPointId); point(step.TargetPointId); prop(step.TargetPropId);
                    if (string.IsNullOrEmpty(step.TargetId)) continue;
                    var target = stage.StageTargets.Concat(actors).FirstOrDefault(x => x.Id == step.TargetId && x.TargetType == step.TargetType);
                    if (target == null || target.ResolveAnchor(step.TargetAnchorId) == null) errors.Add("Missing Target/Anchor " + step.TargetId + "." + step.TargetAnchorId);
                }
            }
            if (stage.GetComponentInChildren<CharacterActorView>(true) != null) errors.Add("Actor embedded in stage");
            return errors;
        }
        private static void Duplicate(IEnumerable<string> ids, string kind, List<string> errors)
        {
            foreach (var id in ids.GroupBy(x => x)) if (string.IsNullOrEmpty(id.Key) || id.Count() > 1) errors.Add("Invalid/duplicate " + kind + ": " + id.Key);
        }
        public static void Validate(SatoHachiPlayableController c)
        {
            var actors = new[] { c.Presentation.Actions.Human.GetComponent<ObservationStageTarget>(), c.Presentation.Actions.Cat.GetComponent<ObservationStageTarget>() };
            if (actors.Any(x => x == null)) throw new Exception("Missing actor target");
            foreach (var shot in c.Definition.Stages.Where(x => x.StagePrefab != null))
            {
                var errors = Errors(shot.StagePrefab, shot, c.Definition, actors);
                if (errors.Count > 0) throw new Exception(shot.StagePrefab.name + ": " + string.Join("; ", errors));
            }
            // Negative fixtures: broken data must fail before runtime fallback is needed.
            var first = c.Definition.Stages.First(x => x.StagePrefab != null);
            var clone = UnityEngine.Object.Instantiate(first.StagePrefab);
            try
            {
                var stage = clone.GetComponent<ObservationStageView>();
                var point = new GameObject("Duplicate").AddComponent<ObservationStagePoint>(); point.transform.SetParent(clone.transform); point.Id = stage.StagePoints[0].Id;
                if (!Errors(clone, first, c.Definition, actors).Any(x => x.Contains("duplicate"))) throw new Exception("Duplicate not detected");
                UnityEngine.Object.DestroyImmediate(point.gameObject);
                var def = UnityEngine.Object.Instantiate(c.Definition);
                try
                {
                    def.LogStages.Add(new LogStageBinding { EventId = first.EventId, SceneId = first.SceneId, Steps = new List<PresentationStep> {
                        new PresentationStep { DestinationPointId = "MISSING", TargetId = "HUMAN", TargetAnchorId = "MISSING", TargetPropId = "MISSING" } } });
                    var errors = Errors(clone, first, def, actors);
                    if (!errors.Any(x => x.Contains("Missing Point")) || !errors.Any(x => x.Contains("Missing Target")) || !errors.Any(x => x.Contains("Missing Prop"))) throw new Exception("Missing reference not detected");
                }
                finally { UnityEngine.Object.DestroyImmediate(def); }
                UnityEngine.Object.DestroyImmediate(stage);
                if (!Errors(clone, first, c.Definition, actors).Contains("Missing StageView on root")) throw new Exception("Missing root not detected");
            }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
            Debug.Log("EVENT SHOT PREFABS: PASS / IDs / points / targets / anchors / props / root / actors external");
        }
    }
}
#endif
