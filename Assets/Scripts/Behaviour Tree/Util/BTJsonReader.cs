using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace BehaviourTree
{
    /// <summary>기본 BTRoot 생성. 특수 설정 없이 표준 BTRoot 반환.</summary>
    public class DefaultBTRootFactory : IBTRootFactory
    {
        public BTRoot CreateRoot(IBTOwner owner, IBTScheduler scheduler = null, int updateInterval = 1)
        {
            return new BTRoot(owner, scheduler, updateInterval);
        }
    }

    /// <summary>
    /// JSON 파일에서 행동 트리 구조를 파싱하여 런타임 객체 생성.
    /// 사용법: ParseJson()을 override하여 플랫폼별 JSON 파서 연결.
    /// "module" 키로 다른 JSON 파일을 서브트리로 참조 가능 (트리 모듈화).
    /// </summary>
    public class BTJsonReader
    {
        readonly IBTJsonLoader m_jsonLoader;
        readonly IBTNodeFactory m_nodeFactory;
        readonly IBTRootFactory m_rootFactory;
        readonly Dictionary<string, Dictionary<string, object>> m_cache = new Dictionary<string, Dictionary<string, object>>();

        public BTJsonReader(IBTJsonLoader jsonLoader, IBTNodeFactory nodeFactory, IBTRootFactory rootFactory = null)
        {
            m_jsonLoader = jsonLoader ?? throw new ArgumentNullException(nameof(jsonLoader));
            m_nodeFactory = nodeFactory ?? throw new ArgumentNullException(nameof(nodeFactory));
            m_rootFactory = rootFactory ?? new DefaultBTRootFactory();
        }

        public BTRoot LoadTree(string path, IBTOwner owner, IBTScheduler scheduler = null)
        {
#if BT_DEBUG
            BTLogger.Log("BTJsonReader", $"LoadTree: {path}");
#endif

            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var root = m_rootFactory.CreateRoot(owner, scheduler);
            BTNode rootChild = LoadRootChild(path, root);

            if (rootChild == null)
            {
#if BT_DEBUG
                BTLogger.LogError("BTJsonReader", $"LoadTree failed: no root child for path '{path}'");
#endif
                root.Dispose();
                return null;
            }

            root.SetRootChild(rootChild);

            return root;
        }

        public BTNode LoadRootChild(string path, BTRoot root)
        {
            if (string.IsNullOrEmpty(path))
            {
                BTLogger.LogError("BTJsonReader", "LoadRootChild failed: path is null or empty");
                return null;
            }

            if (root == null)
            {
                BTLogger.LogError("BTJsonReader", "LoadRootChild failed: root is null");
                return null;
            }

            Dictionary<string, object> dict;

            if (m_cache.TryGetValue(path, out dict))
            {
#if BT_DEBUG
                BTLogger.Log("BTJsonReader", $"Load from cache: {path}");
#endif
            }
            else
            {
                string jsonString;

                try
                {
                    jsonString = m_jsonLoader.LoadJson(path);
                }
                catch (Exception e)
                {
                    BTLogger.LogError("BTJsonReader", $"I/O error loading JSON from '{path}': {e.Message}");
                    return null;
                }

                if (string.IsNullOrEmpty(jsonString))
                {
                    BTLogger.LogError("BTJsonReader", $"JSON load failed for path: {path}");
                    return null;
                }

                try
                {
                    dict = ParseJson(jsonString);
                }
                catch (Exception e)
                {
                    BTLogger.LogError("BTJsonReader", $"JSON parse error for '{path}': {e.Message}");
                    return null;
                }
            }

            if (dict == null || !dict.ContainsKey("root"))
            {
                BTLogger.LogError("BTJsonReader", $"No 'root' key found in: {path}");
                return null;
            }

            var rootData = dict["root"] as Dictionary<string, object>;

            if (rootData != null)
            {
                m_cache[path] = dict;
                return ParseNode(rootData, root);
            }

            return null;
        }

        BTNode ParseNode(Dictionary<string, object> data, BTRoot root, int depth = 0, int order = 0)
        {
            if (data == null)
            {
                BTLogger.LogWarning("BTJsonReader", "ParseNode: data is null");
                return null;
            }

            // 트리 모듈화: 공통 서브트리를 별도 JSON으로 분리하여 재사용
            if (data.ContainsKey("module"))
            {
                if (data["module"] == null)
                {
                    return null;
                }

                string modulePath = data["module"] as string;

#if BT_DEBUG
                BTLogger.Log("BTJsonReader", $"LoadModule: {modulePath}");
#endif
                return LoadRootChild(modulePath, root);
            }

            if (!data.ContainsKey("type") || data["type"] == null)
            {
#if BT_DEBUG
                BTLogger.LogError("BTJsonReader", "ParseNode failed: 'type' key is missing or null");
#endif
                return null;
            }

            string typeName = data["type"] as string;
            BTNode node = m_nodeFactory.CreateNode(typeName);

            if (node == null)
            {
#if BT_DEBUG
                BTLogger.LogError("BTJsonReader", $"Failed to create node: {typeName}");
#endif
                return null;
            }

            node.Root = root;
            node.NodeLocation = $"{depth}_{order}";

            if (data.ContainsKey("values") && data["values"] != null)
            {
                ApplyFieldValues(data["values"] as Dictionary<string, object>, node);
            }

            var composite = node as BTComposite;
            if (composite == null)
            {
                return node;
            }

            if (data.ContainsKey("decorator") && data["decorator"] != null)
            {
                AddDecorators(data["decorator"] as List<object>, composite, root);
            }

            if (data.ContainsKey("service") && data["service"] != null)
            {
                AddServices(data["service"] as List<object>, composite, root);
            }

            if (!data.ContainsKey("children") || data["children"] == null)
            {
                return composite;
            }

            var children = data["children"] as List<object>;

            if (children == null)
            {
                BTLogger.LogWarning("BTJsonReader", "ParseNode: 'children' is not a valid list");
                return composite;
            }

            for (int i = 0; i < children.Count; i++)
            {
                var childData = children[i] as Dictionary<string, object>;

                if (childData == null)
                {
                    BTLogger.LogWarning("BTJsonReader", $"ParseNode: child at index {i} is not a valid dictionary");
                    continue;
                }

                BTNode child = ParseNode(childData, root, depth + 1, i);

                if (child != null)
                {
                    composite.AddChild(child);
                }
            }

            return composite;
        }

        void AddDecorators(List<object> decorators, BTComposite node, BTRoot root)
        {
            if (decorators == null || node == null)
            {
                return;
            }

            for (int i = 0; i < decorators.Count; i++)
            {
                var decoratorData = decorators[i] as Dictionary<string, object>;

                if (decoratorData == null || !decoratorData.ContainsKey("type") || decoratorData["type"] == null)
                {
#if BT_DEBUG
                    BTLogger.LogWarning("BTJsonReader", "AddDecorators: decorator data is null or missing 'type'");
#endif
                    continue;
                }

                var decorator = m_nodeFactory.CreateNode(decoratorData["type"] as string) as BTDecorator;

                if (decorator == null)
                {
#if BT_DEBUG
                    BTLogger.LogWarning("BTJsonReader", $"AddDecorators: failed to create decorator '{decoratorData["type"]}'");
#endif
                    continue;
                }

                decorator.Root = root;
                node.AddDecorator(decorator);

                if (decoratorData.ContainsKey("values") && decoratorData["values"] != null)
                {
                    ApplyFieldValues(decoratorData["values"] as Dictionary<string, object>, decorator);
                }
            }
        }

        void AddServices(List<object> services, BTComposite node, BTRoot root)
        {
            if (services == null || node == null)
            {
                return;
            }

            for (int i = 0; i < services.Count; i++)
            {
                var serviceData = services[i] as Dictionary<string, object>;

                if (serviceData == null || !serviceData.ContainsKey("type") || serviceData["type"] == null)
                {
#if BT_DEBUG
                    BTLogger.LogWarning("BTJsonReader", "AddServices: service data is null or missing 'type'");
#endif
                    continue;
                }

                var service = m_nodeFactory.CreateNode(serviceData["type"] as string) as BTService;

                if (service == null)
                {
#if BT_DEBUG
                    BTLogger.LogWarning("BTJsonReader", $"AddServices: failed to create service '{serviceData["type"]}'");
#endif
                    continue;
                }

                service.Root = root;
                node.AddService(service);

                if (serviceData.ContainsKey("values") && serviceData["values"] != null)
                {
                    ApplyFieldValues(serviceData["values"] as Dictionary<string, object>, service);
                }
            }
        }

        void ApplyFieldValues(Dictionary<string, object> values, BTNode node)
        {
            if (values == null || node == null)
            {
                return;
            }

            Type type = node.GetType();
            FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);

            if (fields == null || fields.Length == 0)
            {
                return;
            }

            for (int i = 0; i < fields.Length; i++)
            {
                string fieldName = fields[i].Name;

                if (!values.ContainsKey(fieldName))
                {
                    continue;
                }

                object fieldValue = values[fieldName];

                if (fieldValue == null)
                {
                    continue;
                }

                try
                {
                    bool isArray = fields[i].FieldType.IsArray;

                    if (isArray)
                    {
                        object arrayValue = ConvertToArray(fieldValue, fields[i].FieldType.GetElementType());
                        fields[i].SetValue(node, arrayValue);
                    }
                    else
                    {
                        object convertedValue = ConvertValue(fieldValue, fields[i].FieldType);
                        fields[i].SetValue(node, convertedValue);
                    }
                }
                catch (Exception e)
                {
                    BTLogger.LogWarning("BTJsonReader", $"Failed to set field '{fieldName}' on {type.Name}: {e.Message}");
                }
            }
        }

        object ConvertValue(object value, Type targetType)
        {
            if (value == null)
            {
                return null;
            }

            if (targetType.IsAssignableFrom(value.GetType()))
            {
                return value;
            }

            if (targetType.IsEnum)
            {
                if (value is string strValue)
                {
                    return Enum.Parse(targetType, strValue);
                }

                return Enum.ToObject(targetType, value);
            }

            return Convert.ChangeType(value, targetType);
        }

        object ConvertToArray(object value, Type elementType)
        {
            if (value == null || elementType == null)
            {
                return null;
            }

            var enumerable = value as IEnumerable;

            if (enumerable == null)
            {
                BTLogger.LogWarning("BTJsonReader", $"ConvertToArray: value is not IEnumerable");
                return null;
            }

            var list = new List<object>();

            foreach (object element in enumerable)
            {
                list.Add(element);
            }

            Array array = Array.CreateInstance(elementType, list.Count);

            for (int i = 0; i < list.Count; i++)
            {
                try
                {
                    object convertedElement = ConvertValue(list[i], elementType);
                    array.SetValue(convertedElement, i);
                }
                catch (Exception e)
                {
                    BTLogger.LogWarning("BTJsonReader", $"ConvertToArray: failed to convert element at index {i}: {e.Message}");
                    array.SetValue(elementType.IsValueType ? Activator.CreateInstance(elementType) : null, i);
                }
            }

            return array;
        }

        /// <summary>
        /// JSON 문자열을 Dictionary로 파싱. 서브클래스에서 반드시 구현.
        /// Unity: JsonUtility 또는 Newtonsoft.Json, .NET: System.Text.Json.
        /// 반환 형식: { "root": { "type": "BTSequence", "children": [...] } }
        /// </summary>
        protected virtual Dictionary<string, object> ParseJson(string json)
        {
            throw new NotImplementedException(
                "JSON parsing not implemented. Override ParseJson() or use a JSON library.");
        }
    }
}
