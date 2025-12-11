using System;
using System.Collections.Generic;

namespace BehaviourTree
{
    /// <summary>BlackBoard 추상화. 테스트 시 Mock 구현 주입 가능.</summary>
    public interface IBlackBoard<TKey>
    {
        void SetValue(TKey key, object value, bool save = false);
        T GetValue<T>(TKey key);
        bool TryGetValue<T>(TKey key, out T result);
        bool HasValue(TKey key);
        void RemoveValue(TKey key, bool removeSaved = false);
        void Clear();
        void ClearAll();
        void RestoreSavedValues();
    }

    /// <summary>
    /// 노드 간 데이터 공유를 위한 키-값 저장소.
    /// 트리 사이클 완료 시 Clear()로 초기화됨.
    /// save=true로 저장된 값은 Restart 후에도 유지되어 지속적 상태 관리에 사용.
    /// </summary>
    public class BlackBoard<TKey> : IBlackBoard<TKey>
    {
        readonly Dictionary<TKey, object> m_values = new Dictionary<TKey, object>();

        /// <summary>Restart 후에도 유지되는 값. 캐릭터 설정, 목표 위치 등 지속 데이터용.</summary>
        readonly Dictionary<TKey, object> m_savedValues = new Dictionary<TKey, object>();

        bool IsKeyValid(TKey key)
        {
            if (key == null)
            {
                BTLogger.LogError("BlackBoard", "Key cannot be null");
                return false;
            }

            return true;
        }

        public void SetValue(TKey key, object value, bool save = false)
        {
            if (!IsKeyValid(key)) return;

            m_values[key] = value;

            if (save)
            {
                m_savedValues[key] = value;
            }
        }

        public T GetValue<T>(TKey key)
        {
            if (!IsKeyValid(key)) return default;

            if (m_values.TryGetValue(key, out object value))
            {
                if (value == null)
                {
                    return default;
                }

                if (value is T typedValue)
                {
                    return typedValue;
                }

                BTLogger.LogWarning("BlackBoard", $"Type mismatch for key '{key}': expected {typeof(T)}, got {value.GetType()}");
            }

            return default;
        }

        public bool TryGetValue<T>(TKey key, out T result)
        {
            result = default;

            if (!IsKeyValid(key)) return false;

            if (m_values.TryGetValue(key, out object value))
            {
                if (value == null)
                {
                    return false;
                }

                if (value is T typedValue)
                {
                    result = typedValue;
                    return true;
                }

                BTLogger.LogWarning("BlackBoard", $"Type mismatch for key '{key}': expected {typeof(T)}, got {value.GetType()}");
            }

            return false;
        }

        public bool HasValue(TKey key)
        {
            if (!IsKeyValid(key)) return false;

            return m_values.ContainsKey(key);
        }

        public void RemoveValue(TKey key, bool removeSaved = false)
        {
            if (!IsKeyValid(key)) return;

            m_values.Remove(key);

            if (removeSaved)
            {
                m_savedValues.Remove(key);
            }
        }

        public void Clear()
        {
            m_values.Clear();
        }

        public void ClearAll()
        {
            m_values.Clear();
            m_savedValues.Clear();
        }

        public void RestoreSavedValues()
        {
            foreach (var pair in m_savedValues)
            {
                m_values[pair.Key] = pair.Value;
            }
        }
    }
}
