using System;
using System.Collections.Generic;

namespace BehaviourTree
{
    public delegate void OnNodeCompleteDelegate(bool success);

    /// <summary>
    /// 행동 트리의 모든 노드가 상속하는 기반 클래스.
    /// 트리 구조에서 부모-자식 간 실행 결과 전파를 위한 콜백 메커니즘을 제공한다.
    /// </summary>
    public abstract class BTNode : IDisposable
    {
        /// <summary>
        /// 비동기 실행 완료 시 부모에게 결과를 전달하기 위한 콜백 구조.
        /// 재귀 호출 대신 콜백을 사용하는 이유: 프레임 단위 실행을 지원하고 스택 오버플로우를 방지하기 위함.
        /// </summary>
        public struct CallbackInfo
        {
            public OnNodeCompleteDelegate OnComplete { get; private set; }
            public BTComposite Parent { get; private set; }

            public void Set(OnNodeCompleteDelegate onComplete, BTComposite parent)
            {
                OnComplete = onComplete;
                Parent = parent;
            }
        }

        CallbackInfo m_callback;
        public CallbackInfo Callback => m_callback;

        /// <summary>트리 내 위치 (형식: depth_order). 디버깅 시 노드 식별에 사용.</summary>
        public string NodeLocation { get; set; }

        public void SetCallback(OnNodeCompleteDelegate onComplete, BTComposite parent)
        {
            m_callback.Set(onComplete, parent);
        }

        protected IBTRoot m_root;
        public virtual IBTRoot Root
        {
            get => m_root;
            set => m_root = value;
        }

        public abstract void Execute();
        public virtual void Pause() { }
        public virtual void Resume() { }
        public virtual void Stop() { }

        public virtual void Dispose()
        {
        }
    }

    /// <summary>
    /// 자식 노드를 관리하는 Composite 노드의 기반 클래스.
    /// Sequence, Selector, Parallel 등이 이를 상속하여 자식 실행 전략을 구현한다.
    /// </summary>
    public abstract class BTComposite : BTNode
    {
        protected List<BTNode> m_children = new List<BTNode>();
        protected List<BTDecorator> m_decorators = new List<BTDecorator>();
        protected List<BTService> m_services = new List<BTService>();
        protected int m_currentChildIndex;

        /// <summary>
        /// Root 설정 시 자식/데코레이터/서비스에 자동 전파.
        /// 이유: 모든 하위 노드가 BlackBoard 등 Root 리소스에 접근할 수 있도록 보장.
        /// </summary>
        public override IBTRoot Root
        {
            get => m_root;
            set
            {
                m_root = value;
                PropagateRoot(value);
            }
        }

        void PropagateRoot(IBTRoot root)
        {
            for (int i = 0; i < m_children.Count; i++)
            {
                m_children[i].Root = root;
            }

            for (int i = 0; i < m_decorators.Count; i++)
            {
                m_decorators[i].Root = root;
            }

            for (int i = 0; i < m_services.Count; i++)
            {
                m_services[i].Root = root;
            }
        }

        protected virtual void OnChildComplete(bool success)
        {
        }

        public void AddChild(BTNode node)
        {
            if (node == null)
            {
                BTLogger.LogError("BTComposite", "AddChild failed: node is null");
                return;
            }

#if BT_DEBUG
            BTLogger.Log("BTComposite", $"AddChild: {node.GetType()}");
#endif

            node.SetCallback(OnChildComplete, this);
            node.Root = m_root;
            m_children.Add(node);
        }

        public override void Execute()
        {
            if (!CheckDecoratorConditions())
            {
                Complete(false);
                return;
            }

            ExecuteServices();
            ExecuteFirstChild();
        }

        public override void Dispose()
        {
            base.Dispose();

            for (int i = 0; i < m_decorators.Count; i++)
            {
                m_decorators[i].Dispose();
            }

            for (int i = 0; i < m_services.Count; i++)
            {
                m_services[i].Dispose();
            }

            for (int i = 0; i < m_children.Count; i++)
            {
                m_children[i].Dispose();
            }

            m_decorators.Clear();
            m_services.Clear();
            m_children.Clear();
        }

        public void ExecuteFirstChild()
        {
            m_currentChildIndex = 0;
#if BT_DEBUG
            BTLogger.Log("BTComposite", $"[{Root?.Owner?.Id}] ExecuteFirstChild: {this} at {NodeLocation}");
#endif
            ExecuteNode(GetNextChild(), true);
        }

        public void AddDecorator(BTDecorator decorator)
        {
            if (decorator == null)
            {
                BTLogger.LogError("BTComposite", "AddDecorator failed: decorator is null");
                return;
            }

#if BT_DEBUG
            BTLogger.Log("BTComposite", $"AddDecorator: {decorator}");
#endif

            m_decorators.Add(decorator);
            decorator.Target = this;
            decorator.Root = Root;
        }

        public void AddService(BTService service)
        {
            if (service == null)
            {
                BTLogger.LogError("BTComposite", "AddService failed: service is null");
                return;
            }

#if BT_DEBUG
            BTLogger.Log("BTComposite", $"AddService: {service}");
#endif

            service.Root = Root;
            m_services.Add(service);
        }

        public void ClearChildren()
        {
            for (int i = 0; i < m_children.Count; i++)
            {
                m_children[i].Dispose();
            }

            m_children.Clear();
        }

        /// <summary>
        /// 다음 자식 노드를 실행 큐에 등록하거나, 없으면 완료 처리.
        /// </summary>
        /// <param name="node">실행할 노드 (null이면 모든 자식 처리 완료)</param>
        /// <param name="completeOnNull">자식이 없을 때의 성공/실패 결과. Sequence=true(모두 성공), Selector=false(모두 실패)</param>
        protected void ExecuteNode(BTNode node, bool completeOnNull)
        {
            if (node == null)
            {
#if BT_DEBUG
                BTLogger.Log("BTComposite", $"[{Root?.Owner?.Id}] Composite complete at {NodeLocation}");
#endif
                Complete(completeOnNull);
            }
            else
            {
                if (Root == null)
                {
                    BTLogger.LogError("BTComposite", $"ExecuteNode failed: Root is null at {NodeLocation}");
                    Complete(false);
                    return;
                }

#if BT_DEBUG
                BTLogger.Log("BTComposite", $"[{Root.Owner?.Id}] Execute next: {node} at {node.NodeLocation}");
#endif
                Root.EnqueueNode(node);
            }
        }

        protected bool CheckDecoratorConditions()
        {
            for (int i = 0; i < m_decorators.Count; i++)
            {
                if (m_decorators[i] == null)
                {
                    BTLogger.LogWarning("BTComposite", $"Decorator at index {i} is null");
                    continue;
                }

                if (!m_decorators[i].SafeCheckCondition())
                {
#if BT_DEBUG
                    BTLogger.Log("BTComposite", $"Decorator condition failed: {m_decorators[i]}");
#endif
                    return false;
                }
            }

            return true;
        }

        protected BTNode GetNextChild()
        {
            if (m_children.Count <= m_currentChildIndex)
            {
                return null;
            }

            return m_children[m_currentChildIndex++];
        }

        protected void ExecuteServices()
        {
            for (int i = 0; i < m_services.Count; i++)
            {
#if BT_DEBUG
                BTLogger.Log("BTComposite", $"ExecuteService: {m_services[i]}");
#endif
                m_services[i].Execute();
                m_root?.RegisterService(m_services[i]);
            }
        }

        protected void Complete(bool success)
        {
#if BT_DEBUG
            BTLogger.Log("BTComposite", $"[{Root?.Owner?.Id}] Complete: {this} at {NodeLocation}");
#endif

            try
            {
                Callback.OnComplete?.Invoke(success);
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTComposite", $"OnComplete callback threw exception: {e.Message}");
            }

            StopServices();
        }

        void StopServices()
        {
            for (int i = 0; i < m_services.Count; i++)
            {
                m_services[i].Stop();
                m_root?.UnregisterService(m_services[i]);
            }
        }
    }

    /// <summary>
    /// AND 로직 구현. 모든 자식이 성공해야 성공.
    /// 용도: "순찰하고 AND 공격하고 AND 복귀" 같은 순차적 행동 체인.
    /// </summary>
    public class BTSequence : BTComposite
    {
        protected override void OnChildComplete(bool success)
        {
            if (!success)
            {
#if BT_DEBUG
                BTLogger.Log("BTSequence", $"[{Root?.Owner?.Id}] Sequence failed at {NodeLocation}");
#endif
                Complete(false);
                return;
            }

            ExecuteNode(GetNextChild(), true);
        }
    }

    /// <summary>
    /// OR 로직 구현. 하나라도 성공하면 성공.
    /// 용도: "공격 OR 도주 OR 대기" 같은 우선순위 기반 행동 선택.
    /// </summary>
    public class BTSelector : BTComposite
    {
        protected override void OnChildComplete(bool success)
        {
            if (success)
            {
#if BT_DEBUG
                BTLogger.Log("BTSelector", $"[{Root?.Owner?.Id}] Selector success at {NodeLocation}");
#endif
                Complete(true);
                return;
            }

            ExecuteNode(GetNextChild(), false);
        }
    }

    /// <summary>
    /// 모든 자식을 동시에 실행. 하나라도 성공하면 성공.
    /// 용도: "이동하면서 AND 주변 감시" 같은 동시 행동.
    /// 주의: 실제 멀티스레드가 아닌 같은 프레임 내 순차 실행.
    /// </summary>
    public class BTParallel : BTComposite
    {
        bool m_hasAnySuccess;
        int m_completeCount;

        protected override void OnChildComplete(bool success)
        {
            m_completeCount++;

#if BT_DEBUG
            BTLogger.Log("BTParallel", $"[{Root?.Owner?.Id}] Parallel child complete ({m_completeCount}/{m_children.Count}), success: {success}");
#endif

            if (success)
            {
                m_hasAnySuccess = true;
            }

            if (m_children.Count == m_completeCount)
            {
                Complete(m_hasAnySuccess);
            }
        }

        public override void Execute()
        {
            if (!CheckDecoratorConditions())
            {
                Complete(false);
                return;
            }

            if (Root == null)
            {
                BTLogger.LogError("BTParallel", $"Execute failed: Root is null at {NodeLocation}");
                Complete(false);
                return;
            }

            m_hasAnySuccess = false;
            m_completeCount = 0;

            ExecuteServices();

#if BT_DEBUG
            BTLogger.Log("BTParallel", $"[{Root.Owner?.Id}] Parallel execute all ({m_children.Count} children) at {NodeLocation}");
#endif

            Root.ExecuteParallelNodes(m_children, null);
        }
    }
}
