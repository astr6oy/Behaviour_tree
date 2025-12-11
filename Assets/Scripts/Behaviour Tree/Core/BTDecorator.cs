using System;

namespace BehaviourTree
{
    /// <summary>
    /// Composite 실행 전 조건을 검사하는 게이트 역할.
    /// 사용법: CheckCondition()을 override하여 true/false 반환.
    /// 용도: "적이 범위 내에 있는가?", "체력이 50% 이하인가?" 같은 조건 분기.
    /// </summary>
    public abstract class BTDecorator : BTNode
    {
        public BTComposite Target { get; set; }

        /// <summary>
        /// 프레임워크 내부용. 예외 발생 시 false 반환하여 안전하게 처리.
        /// 직접 호출하지 말고 CheckCondition()만 override할 것.
        /// </summary>
        public bool SafeCheckCondition()
        {
            if (Root == null)
            {
                BTLogger.LogWarning("BTDecorator", "CheckCondition called but Root is null");
                return false;
            }

            try
            {
                return CheckCondition();
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTDecorator", $"CheckCondition threw exception: {e.Message}");
                return false;
            }
        }

        public abstract bool CheckCondition();

        public override void Execute()
        {
        }
    }
}
