using System.Collections.Generic;

namespace BehaviourTree.Examples
{
    #region Sample Owner Implementation

    /// <summary>
    /// IBTOwner 구현 예제. 실제 게임에서는 캐릭터/NPC 클래스에 구현.
    /// Id는 디버그 로그에서 어떤 엔티티의 BT인지 식별하는 데 사용됨.
    /// </summary>
    public class SampleCharacter : IBTOwner
    {
        public string Id { get; private set; }

        public SampleCharacter(string id)
        {
            Id = id;
        }
    }

    #endregion

    #region Sample Scheduler Implementation

    /// <summary>
    /// 테스트/프로토타이핑용 간단한 스케줄러.
    /// 실제 게임: Unity MonoBehaviour.Update에서 Tick() 호출하거나 커스텀 게임 루프에 통합.
    /// </summary>
    public class SimpleScheduler : IBTScheduler
    {
        struct ScheduledTarget
        {
            public IBTUpdatable Target { get; set; }
            public int FrameInterval { get; set; }
            public int TickCount { get; set; }
        }

        readonly List<ScheduledTarget> m_targets = new List<ScheduledTarget>();

        public void Register(int frameInterval, IBTUpdatable target)
        {
            for (int i = 0; i < m_targets.Count; i++)
            {
                if (m_targets[i].Target == target)
                {
                    return;
                }
            }

            m_targets.Add(new ScheduledTarget
            {
                Target = target,
                FrameInterval = frameInterval > 0 ? frameInterval : 1,
                TickCount = 0
            });
        }

        public void Unregister(int frameInterval, IBTUpdatable target)
        {
            for (int i = m_targets.Count - 1; i >= 0; i--)
            {
                if (m_targets[i].Target == target)
                {
                    m_targets.RemoveAt(i);
                    return;
                }
            }
        }

        public void Tick()
        {
            for (int i = 0; i < m_targets.Count; i++)
            {
                var scheduled = m_targets[i];
                scheduled.TickCount++;

                if (scheduled.TickCount >= scheduled.FrameInterval)
                {
                    scheduled.TickCount = 0;
                    scheduled.Target.Update();
                }

                m_targets[i] = scheduled;
            }
        }
    }

    #endregion

    #region Sample Tasks

    // 비동기 Task 구현 가이드:
    // 1. Execute()에서 비동기 작업 시작 (코루틴, 타이머 등)
    // 2. 작업 완료 시 Succeed() 또는 Fail() 호출
    // 3. Stop() override하여 작업 중단 처리
    // 4. OnRelease() override하여 리소스 정리

    /// <summary>즉시 완료되는 동기 Task 예제. 메시지 출력 후 바로 Succeed().</summary>
    public class LogTask : BTTask
    {
        public string Message { get; set; } = "Hello";

        public override void Execute()
        {
            base.Execute();
            BTLogger.Log("LogTask", $"[{Root?.Owner?.Id}] {Message}");
            Succeed();
        }
    }

    /// <summary>항상 성공. 테스트용 또는 Sequence에서 다음 노드로 진행 보장.</summary>
    public class SucceedTask : BTTask
    {
        public override void Execute()
        {
            base.Execute();
            Succeed();
        }
    }

    /// <summary>항상 실패. 테스트용 또는 Selector에서 다음 대안으로 진행.</summary>
    public class FailTask : BTTask
    {
        public override void Execute()
        {
            base.Execute();
            Fail();
        }
    }

    #endregion

    #region Sample Decorators

    /// <summary>테스트용. 조건 항상 통과.</summary>
    public class AlwaysTrueDecorator : BTDecorator
    {
        public override bool CheckCondition()
        {
            return true;
        }
    }

    /// <summary>테스트용. 조건 항상 실패.</summary>
    public class AlwaysFalseDecorator : BTDecorator
    {
        public override bool CheckCondition()
        {
            return false;
        }
    }

    /// <summary>
    /// BlackBoard 기반 조건 검사 예제.
    /// 용도: "타겟이 설정되어 있는가?", "아이템을 보유하고 있는가?" 같은 상태 확인.
    /// </summary>
    public class BlackBoardCondition : BTDecorator
    {
        public string Key { get; set; } = "";

        public override bool CheckCondition()
        {
            return Root.HasBlackBoardValue(Key);
        }
    }

    #endregion

    #region Sample Services

    /// <summary>
    /// 주기적 로깅 서비스 예제.
    /// 실제 사용: 주변 적 탐지, 상태 갱신, 센서 데이터 수집 등.
    /// </summary>
    public class LogService : BTService
    {
        public string Message { get; set; } = "Service tick";

        protected override void OnTick()
        {
            BTLogger.Log("LogService", $"[{Root?.Owner?.Id}] {Message}");
        }
    }

    #endregion

    #region Usage Examples

    /// <summary>
    /// 행동 트리 설정 및 실행 예제 모음.
    /// </summary>
    public static class UsageExamples
    {
        /// <summary>기본 Sequence 예제: 순차적으로 모든 자식 실행.</summary>
        public static void RunSequenceExample()
        {
            BTLogger.SetLogger(new ConsoleBTLogger());

            var character = new SampleCharacter("Player1");
            var scheduler = new SimpleScheduler();
            var root = new BTRoot(character, scheduler);

            var sequence = new BTSequence();
            sequence.AddService(new LogService { Message = "Monitoring...", Interval = 3 });
            sequence.AddChild(new LogTask { Message = "Step 1" });
            sequence.AddChild(new LogTask { Message = "Step 2" });
            sequence.AddChild(new LogTask { Message = "Step 3 - Complete!" });

            root.SetRootChild(sequence);
            root.Start();

            for (int i = 0; i < 10; i++)
            {
                scheduler.Tick();
            }

            root.Dispose();
        }

        /// <summary>Selector 예제: 첫 번째 성공하는 자식에서 중단.</summary>
        public static void RunSelectorExample()
        {
            BTLogger.SetLogger(new ConsoleBTLogger());

            var character = new SampleCharacter("NPC1");
            var scheduler = new SimpleScheduler();
            var root = new BTRoot(character, scheduler);

            // Selector: 첫 번째 성공하는 노드에서 중단
            var selector = new BTSelector();
            selector.AddChild(new FailTask());                    // 실패 → 다음으로
            selector.AddChild(new FailTask());                    // 실패 → 다음으로
            selector.AddChild(new LogTask { Message = "Found!" }); // 성공 → 중단

            root.SetRootChild(selector);
            root.Start();

            for (int i = 0; i < 5; i++)
            {
                scheduler.Tick();
            }

            root.Dispose();
        }

        /// <summary>Decorator 예제: 조건에 따라 서브트리 실행 제어.</summary>
        public static void RunDecoratorExample()
        {
            BTLogger.SetLogger(new ConsoleBTLogger());

            var character = new SampleCharacter("Guard1");
            var scheduler = new SimpleScheduler();
            var root = new BTRoot(character, scheduler);

            // BlackBoard에 조건 값 설정
            root.SetBlackBoardValue("HasTarget", true, save: true);

            var sequence = new BTSequence();
            sequence.AddDecorator(new BlackBoardCondition { Key = "HasTarget" });
            sequence.AddChild(new LogTask { Message = "Target acquired, attacking!" });

            root.SetRootChild(sequence);
            root.Start();

            for (int i = 0; i < 5; i++)
            {
                scheduler.Tick();
            }

            root.Dispose();
        }

        /// <summary>Parallel 예제: 모든 자식을 동시에 실행.</summary>
        public static void RunParallelExample()
        {
            BTLogger.SetLogger(new ConsoleBTLogger());

            var character = new SampleCharacter("Scout1");
            var scheduler = new SimpleScheduler();
            var root = new BTRoot(character, scheduler);

            // Parallel: 모든 자식을 같은 프레임에 실행
            var parallel = new BTParallel();
            parallel.AddChild(new LogTask { Message = "Moving..." });
            parallel.AddChild(new LogTask { Message = "Scanning..." });
            parallel.AddChild(new LogTask { Message = "Reporting..." });

            root.SetRootChild(parallel);
            root.Start();

            for (int i = 0; i < 5; i++)
            {
                scheduler.Tick();
            }

            root.Dispose();
        }
    }

    #endregion
}
