# Behaviour Tree

인디 게임 개발에서 실제 사용했던 Behaviour Tree 시스템을 개선/보완하여 공개

## Features

- **프레임 기반 실행**: 콜백 패턴으로 스택 오버플로우 방지, 프레임 단위 노드 실행
- **BlackBoard**: 트리 내 데이터 공유, 사이클 완료 시 자동 초기화
- **Service**: 주기적 백그라운드 작업 (적 탐지, 상태 갱신 등)
- **Decorator**: 조건 게이트로 서브트리 실행 제어
- **JSON 기반 트리 정의**: 런타임 트리 로드 및 모듈화 지원

## Code Structure

```
Scripts/Behaviour Tree/
├── Core/
│   ├── BTNode.cs        # 기본 노드 + Composite (Sequence, Selector, Parallel)
│   ├── BTTask.cs        # 리프 노드 (실제 로직 수행)
│   ├── BTDecorator.cs   # 조건 게이트
│   └── BTService.cs     # 주기적 백그라운드 작업
├── Runtime/
│   ├── BTRoot.cs        # 트리 실행 컨트롤러
│   ├── BlackBoard.cs    # 키-값 데이터 저장소
│   ├── Interfaces.cs    # IBTOwner, IBTScheduler 등
│   └── ...
├── Util/
│   ├── BTLogger.cs      # 로깅 추상화
│   ├── BTNodeFactory.cs # 리플렉션 기반 노드 생성
│   └── BTJsonReader.cs  # JSON 트리 파싱
└── Examples/
    ├── Examples.cs       # 콘솔 기반 예제
    └── ExamplesUnity.cs  # Unity 시각화 예제
```

### Node Types

| 노드 | 역할 |
|------|------|
| BTSequence | AND 로직 - 모든 자식 성공 시 성공 |
| BTSelector | OR 로직 - 첫 번째 성공 시 성공 |
| BTParallel | 동시 실행 - 하나라도 성공 시 성공 |
| BTTask | 리프 노드 - Succeed()/Fail() 호출 필수 |
| BTDecorator | 조건 검사 - CheckCondition() override |
| BTService | 주기적 실행 - OnTick() override |

## Unity Example 사용법

### 1. Scene 설정

1. 빈 GameObject 생성
2. `BehaviourTreeRunner` 컴포넌트 추가
3. Scene에 Cube 생성 → `Target Object`에 할당

### 2. Inspector 설정

| 필드 | 설명 |
|------|------|
| Selected Example | 실행할 예제 선택 |
| Target Object | 조작 대상 (Cube 등) |

### 3. 예제 종류

| Example | 동작 |
|---------|------|
| Sequence | 빨강 → 초록 → 파랑 순차 색상 변경 |
| Selector | 실패 → 실패 → 노랑 (첫 성공에서 중단) |
| Decorator | BlackBoard 조건 충족 시 시안색 |
| Parallel | 마젠타 색상 + 1.5배 스케일 동시 변경 |
| Patrol | 시작점 ↔ +3 위치 왕복 이동 |

### 4. 실행

Play 버튼 클릭 → Console 로그와 함께 Cube 동작 확인

## 커스텀 Task 구현 예제

```csharp
public class AttackTask : BTTask
{
    public override void Execute()
    {
        base.Execute();

        // 게임 로직 수행
        var target = Root.GetBlackBoardValue<Enemy>("Target");
        if (target != null)
        {
            target.TakeDamage(10);
            Succeed();
        }
        else
        {
            Fail();
        }
    }
}
```

### 비동기 Task (코루틴)

```csharp
public class WaitTask : BTTask
{
    public float Duration { get; set; }
    public MonoBehaviour Runner { get; set; }

    Coroutine m_coroutine;

    public override void Execute()
    {
        base.Execute();
        m_coroutine = Runner.StartCoroutine(WaitCoroutine());
    }

    IEnumerator WaitCoroutine()
    {
        yield return new WaitForSeconds(Duration);
        Succeed();
    }

    protected override void OnRelease()
    {
        if (m_coroutine != null)
            Runner.StopCoroutine(m_coroutine);
    }
}
```

## Code Style

[Unity Code Style Guide](https://github.com/thomasjacobsen-unity/Unity-Code-Style-Guide) 참고

- 멤버 변수: `m_camelCase`
- 정적 변수: `s_camelCase`
- 프로퍼티: `PascalCase`
- 메서드: `PascalCase`

## Environment

- Unity 6.x

## License

MIT
