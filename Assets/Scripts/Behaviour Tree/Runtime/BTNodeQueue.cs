using System;
using System.Collections.Generic;

namespace BehaviourTree
{
    /// <summary>
    /// 노드 실행 큐 관리. SRP를 위해 BTRoot에서 분리.
    /// 프레임당 하나씩 노드를 Dequeue하여 실행함으로써 게임 루프 블로킹 방지.
    /// </summary>
    public class BTNodeQueue : IBTNodeExecutor
    {
        readonly Queue<BTNode> m_pendingNodes = new Queue<BTNode>();
        Func<bool> m_isPausedChecker;
        Action<Action> m_onPausedHandler;

        public BTNodeQueue(Func<bool> isPausedChecker = null, Action<Action> onPausedHandler = null)
        {
            m_isPausedChecker = isPausedChecker;
            m_onPausedHandler = onPausedHandler;
        }

        public void SetPauseHandlers(Func<bool> isPausedChecker, Action<Action> onPausedHandler)
        {
            m_isPausedChecker = isPausedChecker;
            m_onPausedHandler = onPausedHandler;
        }

        public void EnqueueNode(BTNode node)
        {
            if (node == null)
            {
                BTLogger.LogWarning("BTNodeQueue", "EnqueueNode: node is null");
                return;
            }

            m_pendingNodes.Enqueue(node);
        }

        public void ExecuteParallelNodes(List<BTNode> nodes, Action onAllExecuted)
        {
            if (nodes == null || nodes.Count == 0)
            {
                onAllExecuted?.Invoke();
                return;
            }

            bool isPaused = m_isPausedChecker?.Invoke() ?? false;
            if (isPaused)
            {
                m_onPausedHandler?.Invoke(() => ExecuteParallelNodesInternal(nodes, onAllExecuted));
                return;
            }

            ExecuteParallelNodesInternal(nodes, onAllExecuted);
        }

        void ExecuteParallelNodesInternal(List<BTNode> nodes, Action onAllExecuted)
        {
#if BT_DEBUG
            BTLogger.Log("BTNodeQueue", $"ExecuteParallelNodes: {nodes.Count} nodes");
#endif

            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] == null)
                {
                    BTLogger.LogWarning("BTNodeQueue", $"ExecuteParallelNodes: node at index {i} is null");
                    continue;
                }

                try
                {
                    nodes[i].Execute();
                }
                catch (Exception e)
                {
                    BTLogger.LogError("BTNodeQueue", $"ExecuteParallelNodes: node execution threw exception: {e.Message}");
                }
            }

            try
            {
                onAllExecuted?.Invoke();
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTNodeQueue", $"ExecuteParallelNodes: onAllExecuted callback threw exception: {e.Message}");
            }
        }

        public bool TryDequeue(out BTNode node)
        {
            if (m_pendingNodes.Count > 0)
            {
                node = m_pendingNodes.Dequeue();
                return true;
            }

            node = null;
            return false;
        }

        public int Count => m_pendingNodes.Count;

        public void Clear()
        {
            m_pendingNodes.Clear();
        }
    }
}
