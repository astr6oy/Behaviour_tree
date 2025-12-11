using System;
using System.Collections.Generic;

namespace BehaviourTree
{
    /// <summary>
    /// 행동 트리의 실행 컨트롤러.
    /// 사용법: SetRootChild()로 트리 구성 → Start() 호출 → 게임 루프에서 Update() 호출.
    /// 트리는 매 사이클 루트부터 재실행되며, BlackBoard는 사이클 완료 시 초기화됨.
    /// </summary>
    public class BTRoot : IBTRoot, IBTUpdatable, IBTLifecycle, IDisposable
    {
        BTNode m_rootChild;

        /// <summary>true면 다음 Update에서 루트부터 새 사이클 시작. 트리 실행 흐름 제어용.</summary>
        bool m_isCycleComplete;
        bool m_isStopped = true;
        bool m_isPaused;
        int m_updateInterval;
        List<Action> m_restartCallbacks = new List<Action>();

        readonly BTNodeQueue m_nodeQueue;
        readonly BTServiceManager m_serviceManager;
        BTNode m_currentNode;

        public IBTOwner Owner { get; private set; }
        public IBTScheduler Scheduler { get; private set; }
        public IBlackBoard<string> BlackBoard { get; private set; }

        public Action OnResume { get; private set; }
        public bool IsStopped => m_isStopped;
        public bool IsPaused => m_isPaused;

        /// <summary>
        /// BTRoot 생성. blackBoard 파라미터로 커스텀 BlackBoard 주입 가능 (테스트/특수 용도).
        /// </summary>
        /// <param name="owner">BT 소유 엔티티. 디버깅 로그에 Id가 표시됨.</param>
        /// <param name="scheduler">null이면 수동으로 Update() 호출 필요.</param>
        /// <param name="updateInterval">스케줄러 등록 시 Update 호출 주기.</param>
        /// <param name="blackBoard">null이면 기본 BlackBoard 생성.</param>
        public BTRoot(IBTOwner owner, IBTScheduler scheduler = null, int updateInterval = 1, IBlackBoard<string> blackBoard = null)
        {
            if (owner == null)
            {
                BTLogger.LogWarning("BTRoot", "Owner is null");
            }

            Owner = owner;
            Scheduler = scheduler;
            BlackBoard = blackBoard ?? new BlackBoard<string>();
            m_updateInterval = updateInterval;

            m_serviceManager = new BTServiceManager();
            m_nodeQueue = new BTNodeQueue(() => m_isPaused, action => OnResume = action);
        }

        public void Start()
        {
            Start(true);
        }

        public void Stop()
        {
            Stop(true);
        }

        public void Dispose()
        {
            Stop();

            if (m_rootChild != null)
            {
                m_rootChild.Dispose();
                m_rootChild = null;
            }

            m_restartCallbacks.Clear();
            BlackBoard.ClearAll();
        }

        public void Start(bool registerUpdate)
        {
            if (!m_isStopped)
            {
                return;
            }

            m_isStopped = false;

#if BT_DEBUG
            BTLogger.Log("BTRoot", $"[{Owner?.Id}] Start (registerUpdate: {registerUpdate})");
#endif

            OnResume = null;
            m_isCycleComplete = true;

            if (registerUpdate && Scheduler != null)
            {
                Scheduler.Register(m_updateInterval, this);
            }
        }

        public void Stop(bool unregisterUpdate)
        {
            if (m_isStopped)
            {
                return;
            }

            m_isStopped = true;

#if BT_DEBUG
            BTLogger.Log("BTRoot", $"[{Owner?.Id}] Stop");
#endif

            if (m_currentNode != null)
            {
                m_currentNode.Stop();
                m_currentNode = null;
            }

            m_nodeQueue.Clear();
            m_serviceManager.Clear();
            BlackBoard.Clear();

            if (unregisterUpdate && Scheduler != null)
            {
                Scheduler.Unregister(m_updateInterval, this);
            }
        }

        public void Execute()
        {
            m_isStopped = true;
            Start();
            ExecuteRootChild();
        }

        public void Update()
        {
            if (m_isStopped)
            {
                return;
            }

            m_serviceManager.TickAll();

            if (m_isCycleComplete)
            {
                ExecuteRootChild();
            }
            else
            {
                if (m_nodeQueue.TryDequeue(out BTNode node))
                {
                    m_currentNode = node;
                    ExecuteNode(m_currentNode);
                }
            }
        }

        public void SetRootChild(BTNode node)
        {
            if (node == null)
            {
                BTLogger.LogError("BTRoot", "SetRootChild failed: node is null");
                return;
            }

            m_rootChild = node;
            m_rootChild.Root = this;
            m_rootChild.SetCallback(OnRootChildComplete, null);

#if BT_DEBUG
            BTLogger.Log("BTRoot", $"SetRootChild: {node.GetType()}");
#endif
        }

        public void Restart(Action<BlackBoard<string>> initializeBlackBoard = null, bool executeRestartCallbacks = true)
        {
#if BT_DEBUG
            BTLogger.Log("BTRoot", $"[{Owner?.Id}] Restart");
#endif
            Stop(false);

            BlackBoard.Clear();

            if (initializeBlackBoard != null)
            {
                try
                {
                    initializeBlackBoard.Invoke(BlackBoard as BlackBoard<string>);
                }
                catch (Exception e)
                {
                    BTLogger.LogError("BTRoot", $"initializeBlackBoard callback threw exception: {e.Message}");
                }
            }

            if (executeRestartCallbacks)
            {
                foreach (var callback in m_restartCallbacks)
                {
                    if (callback == null) continue;

                    try
                    {
                        callback.Invoke();
                    }
                    catch (Exception e)
                    {
                        BTLogger.LogError("BTRoot", $"Restart callback threw exception: {e.Message}");
                    }
                }
            }

            Start(false);
        }

        public void AddRestartCallback(Action callback)
        {
            if (callback == null)
            {
                BTLogger.LogWarning("BTRoot", "AddRestartCallback: callback is null");
                return;
            }

            m_restartCallbacks.Add(callback);
        }

        public void EnqueueNode(BTNode node)
        {
            m_nodeQueue.EnqueueNode(node);
        }

        public void RegisterService(BTService service)
        {
            m_serviceManager.RegisterService(service);
        }

        public void UnregisterService(BTService service)
        {
            m_serviceManager.UnregisterService(service);
        }

        public void ExecuteParallelNodes(List<BTNode> nodes, Action onAllExecuted)
        {
            m_nodeQueue.ExecuteParallelNodes(nodes, onAllExecuted);
        }

        public void SetBlackBoardValue(string key, object value, bool save = false)
        {
            BlackBoard.SetValue(key, value, save);
        }

        public T GetBlackBoardValue<T>(string key)
        {
            return BlackBoard.GetValue<T>(key);
        }

        public void RemoveBlackBoardValue(string key, bool removeSaved = false)
        {
            BlackBoard.RemoveValue(key, removeSaved);
        }

        public bool HasBlackBoardValue(string key)
        {
            return BlackBoard.HasValue(key);
        }

        void ExecuteRootChild()
        {
            m_isCycleComplete = false;
            ExecuteNode(m_rootChild);
        }

        void ExecuteNode(BTNode node)
        {
            if (node == null)
            {
                return;
            }

            if (m_isPaused)
            {
                OnResume = node.Execute;
            }
            else
            {
                try
                {
                    node.Execute();
                }
                catch (Exception e)
                {
                    BTLogger.LogError("BTRoot", $"ExecuteNode threw exception: {e.Message}");
                }
            }
        }

        void OnRootChildComplete(bool success)
        {
#if BT_DEBUG
            BTLogger.Log("BTRoot", $"[{Owner?.Id}] Cycle complete");
#endif

            m_isCycleComplete = true;
            BlackBoard.Clear();
        }

    }
}
