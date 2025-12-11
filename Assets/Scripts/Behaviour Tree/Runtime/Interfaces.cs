using System;
using System.Collections.Generic;

namespace BehaviourTree
{
    /// <summary>노드 실행 큐 관리. ISP를 위해 IBTRoot에서 분리.</summary>
    public interface IBTNodeExecutor
    {
        void EnqueueNode(BTNode node);
        void ExecuteParallelNodes(List<BTNode> nodes, Action onAllExecuted);
    }

    /// <summary>서비스 라이프사이클 관리. ISP를 위해 IBTRoot에서 분리.</summary>
    public interface IBTServiceRegistry
    {
        void RegisterService(BTService service);
        void UnregisterService(BTService service);
    }

    /// <summary>BlackBoard 읽기 전용 접근. ISP를 위해 IBTRoot에서 분리.</summary>
    public interface IBTBlackBoardReader
    {
        bool HasBlackBoardValue(string key);
    }

    /// <summary>
    /// 노드가 런타임 리소스에 접근하기 위한 통합 인터페이스.
    /// 필요한 기능만 사용하려면 개별 인터페이스(IBTNodeExecutor 등)로 캐스팅.
    /// </summary>
    public interface IBTRoot : IBTNodeExecutor, IBTServiceRegistry, IBTBlackBoardReader
    {
        IBTOwner Owner { get; }
        bool IsPaused { get; }
    }

    /// <summary>
    /// BT를 소유하는 게임 엔티티(캐릭터, NPC 등).
    /// 구현 시 고유 식별자(Id)를 제공하여 디버깅 로그에서 구분 가능하게 함.
    /// </summary>
    public interface IBTOwner
    {
        string Id { get; }
    }

    /// <summary>
    /// 프레임 기반 업데이트 스케줄러.
    /// Unity: MonoBehaviour.Update에서 Tick 호출하여 구현.
    /// 커스텀 게임 루프: 직접 Update 호출 시점 제어.
    /// </summary>
    public interface IBTScheduler
    {
        void Register(int frameInterval, IBTUpdatable target);
        void Unregister(int frameInterval, IBTUpdatable target);
    }

    public interface IBTUpdatable
    {
        void Update();
    }

    /// <summary>
    /// 문자열 타입명으로 노드 인스턴스 생성.
    /// 용도: JSON 기반 트리 정의에서 런타임 노드 생성.
    /// </summary>
    public interface IBTNodeFactory
    {
        BTNode CreateNode(string typeName);
        T CreateNode<T>() where T : BTNode, new();
    }

    /// <summary>
    /// JSON 파일 로드 추상화.
    /// Unity: Resources.Load, Addressables 등으로 구현.
    /// 테스트: 문자열 직접 반환하는 Mock 구현.
    /// </summary>
    public interface IBTJsonLoader
    {
        string LoadJson(string path);
    }

    public interface IBTLifecycle
    {
        void Start();
        void Stop();
    }

    /// <summary>BTRoot 생성 추상화. 테스트 시 Mock BTRoot 주입 가능.</summary>
    public interface IBTRootFactory
    {
        BTRoot CreateRoot(IBTOwner owner, IBTScheduler scheduler = null, int updateInterval = 1);
    }
}
