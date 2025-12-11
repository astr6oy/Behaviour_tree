using System;

namespace BehaviourTree
{
    /// <summary>
    /// 실제 게임 로직을 수행하는 리프 노드.
    /// 사용법: Execute()를 override하고 작업 완료 시 반드시 Succeed() 또는 Fail() 호출.
    /// 호출하지 않으면 트리 실행이 멈추므로 주의.
    /// </summary>
    public abstract class BTTask : BTNode
    {
        /// <summary>
        /// 태스크 종료 시 리소스 정리 훅. Succeed/Fail 호출 시 자동 실행.
        /// 용도: 코루틴 중단, 이벤트 구독 해제 등.
        /// </summary>
        protected virtual void OnRelease() { }

        public virtual void Succeed()
        {
            try
            {
                OnRelease();
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTTask", $"OnRelease threw exception: {e.Message}");
            }

            Complete(true);
        }

        public virtual void Fail()
        {
            try
            {
                OnRelease();
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTTask", $"OnRelease threw exception: {e.Message}");
            }

            Complete(false);
        }

        /// <summary>
        /// 서브클래스에서 override 시 반드시 base.Execute() 먼저 호출.
        /// 이유: Root/Owner null 체크 및 디버그 로깅을 base에서 처리.
        /// </summary>
        public override void Execute()
        {
            if (Root == null)
            {
                BTLogger.LogError("BTTask", $"Execute failed: Root is null at {NodeLocation}");
                Complete(false);
                return;
            }

            if (Root.Owner == null)
            {
                BTLogger.LogWarning("BTTask", $"Owner is null at {NodeLocation}");
            }
        }

        void Complete(bool success)
        {
#if BT_DEBUG
            BTLogger.Log("BTTask", $"[{Root?.Owner?.Id}] Task complete: {this} at {NodeLocation} (success: {success})");
#endif

            try
            {
                Callback.OnComplete?.Invoke(success);
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTTask", $"OnComplete callback threw exception: {e.Message}");
            }
        }
    }
}
