using System;

namespace BehaviourTree
{
    /// <summary>
    /// Composite가 활성화된 동안 백그라운드에서 주기적으로 실행되는 서비스.
    /// 사용법: OnTick()을 override하여 주기적 로직 구현.
    /// 용도: 주변 적 탐지, 상태 갱신 등 지속적 모니터링 작업.
    /// </summary>
    public abstract class BTService : BTNode
    {
        /// <summary>OnTick 호출 주기. 1 = 매 Update마다, 3 = 3프레임마다.</summary>
        public int Interval { get; set; } = 1;

        /// <summary>true면 서비스 시작 즉시 OnTick 호출. 초기 상태 설정에 유용.</summary>
        public bool ExecuteOnStart { get; set; } = true;

        int m_tickCount;
        bool m_isRunning;

        public override void Execute()
        {
            if (Interval < 1)
            {
                BTLogger.LogWarning("BTService", $"Invalid Interval ({Interval}), setting to 1");
                Interval = 1;
            }

            m_isRunning = true;
            m_tickCount = 0;

            if (ExecuteOnStart)
            {
                SafeOnTick();
            }
        }

        public override void Stop()
        {
            m_isRunning = false;
        }

        public void Tick()
        {
            if (!m_isRunning)
            {
                return;
            }

            m_tickCount++;

            if (m_tickCount >= Interval)
            {
                m_tickCount = 0;
                SafeOnTick();
            }
        }

        void SafeOnTick()
        {
            try
            {
                OnTick();
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTService", $"OnTick threw exception: {e.Message}");
            }
        }

        protected abstract void OnTick();
    }
}
