using System;
using System.Collections.Generic;

namespace BehaviourTree
{
    /// <summary>
    /// 문자열 타입명으로 노드 인스턴스 생성. JSON 기반 트리 로딩에 사용.
    /// 성능 최적화: RegisterType()으로 미리 타입 등록하면 리플렉션 탐색 비용 절감.
    /// 런타임 중 동적 로딩이 잦으면 초기화 시 모든 노드 타입 등록 권장.
    /// </summary>
    public class BTNodeFactory : IBTNodeFactory
    {
        readonly Dictionary<string, Type> m_typeCache = new Dictionary<string, Type>();
        readonly string m_defaultNamespace;

        public BTNodeFactory(string defaultNamespace = "BehaviourTree")
        {
            m_defaultNamespace = defaultNamespace ?? "BehaviourTree";
        }

        public void RegisterType<T>(string name) where T : BTNode
        {
            if (string.IsNullOrEmpty(name))
            {
                BTLogger.LogError("BTNodeFactory", "RegisterType failed: name is null or empty");
                return;
            }

            m_typeCache[name] = typeof(T);
        }

        public void RegisterType(string name, Type type)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name), "Type name cannot be null or empty");
            }

            if (type == null)
            {
                throw new ArgumentNullException(nameof(type), "Type cannot be null");
            }

            if (!typeof(BTNode).IsAssignableFrom(type))
            {
                throw new ArgumentException($"Type {type} must inherit from BTNode", nameof(type));
            }

            m_typeCache[name] = type;
        }

        public BTNode CreateNode(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                BTLogger.LogError("BTNodeFactory", "CreateNode failed: typeName is null or empty");
                return null;
            }

            Type type = ResolveType(typeName);

            if (type == null)
            {
                BTLogger.LogError("BTNodeFactory", $"Type not found: {typeName}");
                return null;
            }

            try
            {
                object instance = Activator.CreateInstance(type);

                if (instance is BTNode node)
                {
                    return node;
                }

                BTLogger.LogError("BTNodeFactory", $"Created instance is not BTNode: {typeName}");
                return null;
            }
            catch (MissingMethodException)
            {
                BTLogger.LogError("BTNodeFactory", $"Type '{typeName}' does not have a parameterless constructor");
                return null;
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTNodeFactory", $"Failed to create node '{typeName}': {e.Message}");
                return null;
            }
        }

        public T CreateNode<T>() where T : BTNode, new()
        {
            try
            {
                return new T();
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTNodeFactory", $"Failed to create node of type {typeof(T)}: {e.Message}");
                return null;
            }
        }

        Type ResolveType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                return null;
            }

            if (m_typeCache.TryGetValue(typeName, out Type cachedType))
            {
                return cachedType;
            }

            string fullName = $"{m_defaultNamespace}.{typeName}";

            try
            {
                Type type = Type.GetType(fullName);

                if (type != null)
                {
                    m_typeCache[typeName] = type;
                    return type;
                }

                type = Type.GetType(typeName);

                if (type != null)
                {
                    m_typeCache[typeName] = type;
                    return type;
                }

                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    type = assembly.GetType(fullName) ?? assembly.GetType(typeName);

                    if (type != null)
                    {
                        m_typeCache[typeName] = type;
                        return type;
                    }
                }
            }
            catch (Exception e)
            {
                BTLogger.LogError("BTNodeFactory", $"Error resolving type '{typeName}': {e.Message}");
            }

            return null;
        }
    }
}
