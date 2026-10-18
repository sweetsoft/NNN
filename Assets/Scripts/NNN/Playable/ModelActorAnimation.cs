using System;
using System.Collections.Generic;
using UnityEngine;

namespace NNN
{
    /// <summary>Actionを人間の専用再生APIまたは単体モデルのAnimatorへ接続する。Simulationは変更しない。</summary>
    [DefaultExecutionOrder(900)] // SteppedAnimator(1000)のIK評価前に視線位置を更新する。
    public sealed class ModelActorAnimation : MonoBehaviour
    {
        [Serializable] public sealed class ActionState
        {
            public string ActionId;
            public string State;
            public bool OverrideFacing;
            public Vector3 FacingEuler;
        }
        public SteppedAnimator Stepped;
        /// <summary>単体の3Dモデル用。HumanView/Steppedがある場合は従来の同期再生を優先する。</summary>
        public Animator Animator;
        public List<string> MovementStates = new List<string> { "HUMAN_WALK" };
        public List<string> OneShotStates = new List<string>();
        public HumanActorView HumanView;
        private Transform gazeTarget;
        private Vector3 defaultLookPosition;
        private Quaternion defaultLookRotation;
        private bool lookCaptured;
        private IKLookAt[] lookControllers;
        private float[] defaultLookWeights;
        private void Awake() => ResetLook();
        private void CaptureLook()
        {
            if (lookCaptured || HumanView == null || HumanView.LookTarget == null) return;
            defaultLookPosition = HumanView.LookTarget.localPosition;
            defaultLookRotation = HumanView.LookTarget.localRotation;
            lookControllers = HumanView.GetComponentsInChildren<IKLookAt>(true);
            defaultLookWeights = new float[lookControllers.Length];
            for (int i = 0; i < lookControllers.Length; i++) defaultLookWeights[i] = lookControllers[i].LookAtWeight;
            lookCaptured = true;
        }
        private void SetLookEnabled(bool active)
        {
            if (lookControllers == null) return;
            for (int i = 0; i < lookControllers.Length; i++)
                if (lookControllers[i] != null) lookControllers[i].LookAtWeight = active ? defaultLookWeights[i] : 0f;
        }
        /// <summary>所有権はPrefabに残し、移動するTarget/Anchorの位置だけを追従する。</summary>
        public void LookAt(Transform target)
        {
            CaptureLook(); gazeTarget = target;
            if (target == null) ResetLook();
            else if (HumanView != null && HumanView.LookTarget != null)
            {
                HumanView.LookTarget.position = target.position;
                SetLookEnabled(true);
            }
        }
        public void ResetLook()
        {
            CaptureLook(); gazeTarget = null;
            SetLookEnabled(false);
            if (!lookCaptured || HumanView == null || HumanView.LookTarget == null) return;
            HumanView.LookTarget.localPosition = defaultLookPosition;
            HumanView.LookTarget.localRotation = defaultLookRotation;
        }
        private void LateUpdate()
        {
            if (Animator != null && OneShotStates.Contains(CurrentState))
            {
                var state = Animator.GetCurrentAnimatorStateInfo(0);
                if (state.IsName(CurrentState) && state.normalizedTime >= 1f) Play(IdleState);
            }
            if (gazeTarget != null && HumanView != null && HumanView.LookTarget != null)
                HumanView.LookTarget.position = gazeTarget.position;
            else ResetLook(); // Stageの破棄・対象消失でも前の位置を残さない。
        }
        public string IdleState = "HUMAN_IDLE_STAND";
        public Vector3 DefaultEuler = new Vector3(0, 180, 0);
        public List<ActionState> Actions = new List<ActionState>();
        public Animator MasterAnimator => Stepped != null ? Stepped.MasterAnimator : Animator;
        public string CurrentState { get; private set; }

        public void Play(string actionId)
        {
            var master = MasterAnimator;
            if (master == null) return;
            var binding = Actions.Find(x => x.ActionId == actionId);
            string state = binding?.State ?? actionId;
            // 机などに向きを合わせるActionは、前の姿勢より定義された向きを優先する。
            if (binding != null && binding.OverrideFacing) transform.localRotation = Quaternion.Euler(binding.FacingEuler);
            if (string.IsNullOrEmpty(state) || !master.HasState(0, Animator.StringToHash(state))) state = IdleState;
            CurrentState = state;
            // MasterだけにPlayを送ると服や髪が旧ステートに残る。既存APIでMasterを含む全パーツへ送る。
            if (HumanView != null && HumanView.isActiveAndEnabled) HumanView.Play(state);
            else if (HumanView == null && Stepped != null && Stepped.isActiveAndEnabled) Stepped.Play(state); // 旧Scene互換
            else if (HumanView == null && Stepped == null && Animator != null && Animator.isActiveAndEnabled)
                Animator.Play(state, 0, 0f);
        }
        public void ResetPose()
        {
            ResetLook();
            transform.localRotation = Quaternion.Euler(DefaultEuler);
            Play(IdleState);
        }
        public void Face(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
        public void MovementCompleted()
        {
            if (MovementStates.Contains(CurrentState)) Play(IdleState);
        }
    }
}
