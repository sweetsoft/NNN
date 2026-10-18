#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NNN.Editor
{
    /// <summary>CatActorの位置・Stage Targetを保ち、Visualだけを指定の3D猫Prefabへ交換する。</summary>
    public static class CatModelSceneSetup
    {
        public const string PrefabPath = "Assets/NekoLegends/Nekos/NekoMew/Prefab/CatView.prefab";
        private const string Idle = "Neko - standing idle";
        private static GameObject Load()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var animator = prefab != null ? prefab.GetComponent<Animator>() : null;
            var controller = animator != null ? animator.runtimeAnimatorController as AnimatorController : null;
            if (controller == null || !controller.layers[0].stateMachine.states.Any(x => x.state.name == Idle))
                throw new InvalidOperationException("CatView requires Animator and standing idle state.");
            return prefab;
        }
        internal static void Attach(CharacterActorView actor)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load(), actor.Visual);
            instance.transform.localPosition = Vector3.zero;
            var model = instance.AddComponent<ModelActorAnimation>();
            model.Animator = instance.GetComponent<Animator>();
            model.Animator.applyRootMotion = false;
            model.Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            model.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            model.IdleState = Idle;
            model.DefaultEuler = new Vector3(0, 180, 0);
            instance.transform.localRotation = Quaternion.Euler(model.DefaultEuler);
            model.MovementStates.Clear();
            model.MovementStates.AddRange(new[] { "Neko - walk", "Neko - run" });
            model.OneShotStates.Add("Neko - jump");
            Bind(model, "walk", "CAT_WALK", "CAT_APPROACH", "CAT_ENTER_HOME", "CAT_EXPLORE", "CAT_FOLLOW", "HARNESS_LOW_WALK");
            Bind(model, "run", "CAT_RUN");
            Bind(model, "jump", "CAT_JUMP", "CAT_JUMP_DOWN");
            Bind(model, "sitting idle", "CAT_SIT");
            Bind(model, "loaf", "CAT_REST");
            Bind(model, "nap idle", "CAT_SLEEP");
            Bind(model, "grooming", "CAT_GROOM");
            Bind(model, "drink milk", "CAT_DRINK", "CAT_EAT");
            Bind(model, "punch", "CAT_PAW", "CAT_PLAY");
            Bind(model, "headButting", "CAT_RUB");
            Bind(model, "standing idle", "CAT_LOOK", "CAT_SNIFF", "CAT_MEOW", "HARNESS_FREEZE");
            actor.ModelAnimation = model; actor.SpriteAnimation = null; actor.Head = null; actor.Gesture = null;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.Animator);
        }
        private static void Bind(ModelActorAnimation model, string state, params string[] actions)
        {
            foreach (var action in actions) model.Actions.Add(new ModelActorAnimation.ActionState { ActionId = action, State = "Neko - " + state });
        }
        [InitializeOnLoadMethod]
        private static void Pending() => EditorApplication.delayCall += () =>
        {
            const string request = "Temp/ApplyCatModel.request";
            if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(request);
            try { Apply(); File.WriteAllText("Temp/ApplyCatModel.result", "PASS"); }
            catch (Exception e) { File.WriteAllText("Temp/ApplyCatModel.result", e.ToString()); Debug.LogException(e); }
        };
        [MenuItem("NNN/Playable/Apply Cat 3D Model")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            Load();
            foreach (string path in new[] { SatoKotaPlayableSceneBuilder.KotaScenePath, SatoHachiPlayableSceneBuilder.ScenePath })
            {
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var actor = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<ObservationActionPresenter>(true)).Single().Cat;
                    if (actor.ModelAnimation == null || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(actor.ModelAnimation.gameObject) != PrefabPath)
                    {
                        Undo.RegisterFullObjectHierarchyUndo(actor.gameObject, "Replace Cat Sprite with CatView");
                        foreach (Transform child in actor.Visual.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
                        Attach(actor);
                    }
                    Verify(actor);
                    EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }
            Debug.Log("CAT MODEL: PASS / Kota and Hachi / prefab / action states / root motion off / no sprite");
        }
        public static void Verify(CharacterActorView actor)
        {
            var model = actor.ModelAnimation;
            if (actor.SpriteAnimation != null || actor.Visual.GetComponentInChildren<SpriteRenderer>(true) != null || model == null || model.Animator == null)
                throw new InvalidOperationException("Cat must use 3D model only.");
            var controller = (AnimatorController)model.Animator.runtimeAnimatorController;
            var states = controller.layers[0].stateMachine.states.Select(x => x.state.name).ToArray();
            if (model.Animator.applyRootMotion || model.Actions.Any(x => !states.Contains(x.State)))
                throw new InvalidOperationException("Invalid cat animation mapping/root motion.");
            if (Application.isPlaying)
            {
                foreach (var action in model.Actions)
                {
                    model.Play(action.ActionId); model.Animator.Update(.05f);
                    if (!model.Animator.GetCurrentAnimatorStateInfo(0).IsName(action.State)) throw new Exception("Cat animation: " + action.ActionId);
                }
                model.Play("UNKNOWN");
                if (model.CurrentState != Idle) throw new Exception("Cat fallback");
                actor.Face(Vector3.right);
                if (Vector3.Dot(model.transform.forward, Vector3.right) < .99f) throw new Exception("Cat facing");
                actor.ResetPose();
            }
        }
        /// <summary>保存済みActorの複製上でAnimatorを評価し、Sceneや元Prefabを変更せず検証する。</summary>
        public static void VerifyAnimationBatch()
        {
            EditorSceneManager.OpenScene(SatoKotaPlayableSceneBuilder.KotaScenePath);
            var source = UnityEngine.Object.FindFirstObjectByType<ObservationActionPresenter>().Cat;
            var actor = UnityEngine.Object.Instantiate(source);
            try
            {
                actor.gameObject.SetActive(true);
                actor.Visual.gameObject.SetActive(true);
                Verify(actor);
                var model = actor.ModelAnimation;
                model.Animator.Rebind();
                foreach (var action in model.Actions)
                {
                    model.Play(action.ActionId); model.Animator.Update(0f); model.Animator.Update(.1f);
                    var state = model.Animator.GetCurrentAnimatorStateInfo(0);
                    if (!state.IsName(action.State) || state.normalizedTime <= 0f)
                        throw new Exception("Cat playback failed: " + action.ActionId + " / active=" + model.Animator.isActiveAndEnabled + " / hash=" + state.shortNameHash + " / time=" + state.normalizedTime);
                }
                model.Play("UNKNOWN");
                if (model.CurrentState != model.IdleState) throw new Exception("Cat fallback failed");
                model.Face(Vector3.left);
                if (Vector3.Dot(model.transform.forward, Vector3.left) < .99f) throw new Exception("Cat facing failed");
                model.Play("CAT_WALK"); model.MovementCompleted();
                if (model.CurrentState != model.IdleState) throw new Exception("Cat movement idle failed");
                model.Play("CAT_JUMP"); model.Animator.Update(0);
                model.Animator.Update(model.Animator.GetCurrentAnimatorStateInfo(0).length + .1f);
                model.SendMessage("LateUpdate");
                if (model.CurrentState != model.IdleState) throw new Exception("Cat one shot idle failed");
                model.ResetPose();
                SatoKotaVerification.Verify(); SatoHachiVerification.Verify();
                Debug.Log("CAT MODEL PLAYBACK: PASS / all mappings / time advancement / fallback / facing / movement stop / jump return / Kota and Hachi regression");
            }
            finally { UnityEngine.Object.DestroyImmediate(actor.gameObject); }
        }
    }
}
#endif
