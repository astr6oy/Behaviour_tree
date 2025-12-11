using System;
using System.Collections.Generic;

namespace BehaviourTree
{
    /// <summary>
    /// 활성 서비스의 라이프사이클 관리. SRP를 위해 BTRoot에서 분리.
    /// BTRoot.Update() 시 TickAll()로 모든 등록된 서비스의 Tick 호출.
    /// </summary>
    public class BTServiceManager : IBTServiceRegistry
    {
        readonly List<BTService> m_activeServices = new List<BTService>();

        public void RegisterService(BTService service)
        {
            if (service == null || m_activeServices.Contains(service))
            {
                return;
            }

#if BT_DEBUG
            BTLogger.Log("BTServiceManager", $"RegisterService: {service.GetType()}");
#endif
            m_activeServices.Add(service);
        }

        public void UnregisterService(BTService service)
        {
            if (service == null)
            {
                return;
            }

#if BT_DEBUG
            BTLogger.Log("BTServiceManager", $"UnregisterService: {service.GetType()}");
#endif
            m_activeServices.Remove(service);
        }

        public void TickAll()
        {
            for (int i = 0; i < m_activeServices.Count; i++)
            {
                try
                {
                    m_activeServices[i].Tick();
                }
                catch (Exception e)
                {
                    BTLogger.LogError("BTServiceManager", $"Service Tick threw exception: {e.Message}");
                }
            }
        }

        public void Clear()
        {
            m_activeServices.Clear();
        }
    }
}
