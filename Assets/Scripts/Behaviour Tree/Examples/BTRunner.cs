using System.Collections.Generic;
using UnityEngine;

namespace BehaviourTree.Examples
{

    #region Behaviour Tree Runner

    public class BehaviourTreeRunner : MonoBehaviour, IBTOwner, IBTScheduler
    {
        [Header("Example Settings")]
        [SerializeField] ExampleType m_selectedExample = ExampleType.Sequence;
        [SerializeField] GameObject m_targetObject;

        [Header("Runtime Info")]
        [SerializeField] bool m_isRunning;

        BTRoot m_root;
        readonly List<ScheduledTarget> m_scheduledTargets = new List<ScheduledTarget>();

        struct ScheduledTarget
        {
            public IBTUpdatable Target;
            public int FrameInterval;
            public int TickCount;
        }

        public string Id => gameObject.name;

        void Start()
        {
            BTLogger.SetLogger(new UnityBTLogger());

            if (m_targetObject == null)
            {
                Debug.LogError("BehaviourTreeRunner: Target object is not assigned!");
                return;
            }

            m_root = new BTRoot(this, this);
            BTNode rootChild = BuildTree(m_selectedExample);

            if (rootChild != null)
            {
                m_root.SetRootChild(rootChild);
                m_root.Start();
                m_isRunning = true;
            }
        }

        void Update()
        {
            for (int i = 0; i < m_scheduledTargets.Count; i++)
            {
                var scheduled = m_scheduledTargets[i];
                scheduled.TickCount++;

                if (scheduled.TickCount >= scheduled.FrameInterval)
                {
                    scheduled.TickCount = 0;
                    scheduled.Target.Update();
                }

                m_scheduledTargets[i] = scheduled;
            }
        }

        void OnDestroy()
        {
            m_root?.Dispose();
            m_scheduledTargets.Clear();
            m_isRunning = false;
        }

        public void Register(int frameInterval, IBTUpdatable target)
        {
            for (int i = 0; i < m_scheduledTargets.Count; i++)
            {
                if (m_scheduledTargets[i].Target == target)
                    return;
            }

            m_scheduledTargets.Add(new ScheduledTarget
            {
                Target = target,
                FrameInterval = frameInterval > 0 ? frameInterval : 1,
                TickCount = 0
            });
        }

        public void Unregister(int frameInterval, IBTUpdatable target)
        {
            for (int i = m_scheduledTargets.Count - 1; i >= 0; i--)
            {
                if (m_scheduledTargets[i].Target == target)
                {
                    m_scheduledTargets.RemoveAt(i);
                    return;
                }
            }
        }

        BTNode BuildTree(ExampleType type)
        {
            return type switch
            {
                ExampleType.Sequence => BuildSequenceExample(),
                ExampleType.Selector => BuildSelectorExample(),
                ExampleType.Decorator => BuildDecoratorExample(),
                ExampleType.Parallel => BuildParallelExample(),
                ExampleType.Patrol => BuildPatrolExample(),
                _ => null
            };
        }

        BTNode BuildSequenceExample()
        {
            var renderer = m_targetObject.GetComponent<Renderer>();
            var sequence = new BTSequence();

            sequence.AddChild(new ChangeColorTask { TargetRenderer = renderer, TargetColor = Color.red, Runner = this });
            sequence.AddChild(new WaitTask { Duration = 0.5f, Runner = this });
            sequence.AddChild(new ChangeColorTask { TargetRenderer = renderer, TargetColor = Color.green, Runner = this });
            sequence.AddChild(new WaitTask { Duration = 0.5f, Runner = this });
            sequence.AddChild(new ChangeColorTask { TargetRenderer = renderer, TargetColor = Color.blue, Runner = this });

            return sequence;
        }

        BTNode BuildSelectorExample()
        {
            var renderer = m_targetObject.GetComponent<Renderer>();
            var selector = new BTSelector();

            selector.AddChild(new FailTask());
            selector.AddChild(new FailTask());
            selector.AddChild(new ChangeColorTask { TargetRenderer = renderer, TargetColor = Color.yellow, Runner = this });

            return selector;
        }

        BTNode BuildDecoratorExample()
        {
            var renderer = m_targetObject.GetComponent<Renderer>();
            var sequence = new BTSequence();

            sequence.AddDecorator(new BlackBoardCondition { Key = "CanChangeColor" });
            sequence.AddChild(new ChangeColorTask { TargetRenderer = renderer, TargetColor = Color.cyan, Runner = this });

            m_root.SetBlackBoardValue("CanChangeColor", true, save: true);

            return sequence;
        }

        BTNode BuildParallelExample()
        {
            var renderer = m_targetObject.GetComponent<Renderer>();
            var transform = m_targetObject.transform;
            var parallel = new BTParallel();

            parallel.AddChild(new ChangeColorTask { TargetRenderer = renderer, TargetColor = Color.magenta, Runner = this });
            parallel.AddChild(new ChangeScaleTask { Target = transform, TargetScale = new Vector3(1.5f, 1.5f, 1.5f), Runner = this });

            return parallel;
        }

        BTNode BuildPatrolExample()
        {
            var transform = m_targetObject.transform;
            var startPos = transform.position;
            var endPos = startPos + new Vector3(3f, 0f, 0f);

            var sequence = new BTSequence();

            sequence.AddChild(new MoveToTask { Target = transform, Destination = endPos, Speed = 2f, Runner = this });
            sequence.AddChild(new WaitTask { Duration = 0.5f, Runner = this });
            sequence.AddChild(new MoveToTask { Target = transform, Destination = startPos, Speed = 2f, Runner = this });
            sequence.AddChild(new WaitTask { Duration = 0.5f, Runner = this });

            return sequence;
        }
    }

    #endregion
}
