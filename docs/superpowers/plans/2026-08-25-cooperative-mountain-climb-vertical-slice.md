# 협동 등반 게임 — 검증용 세그먼트 1개 (Vertical Slice) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 체크포인트 통과 시 키 재배정, 수직 시야 카메라, 경사면 물리 튜닝을 갖춘 산악 지형 세그먼트 1개(약 10~12분 분량)를 만들어, 1시간짜리 전체 맵을 만들기 전에 "작은 실수는 미끄러져 내려가고, 큰 사고만 체크포인트로 복귀한다"는 핵심 재미를 실제로 검증한다.

**Architecture:** 기존 `KeyAssigner`/`Checkpoint`/`CheckpointManager`/`BoulderRespawn`/`GoalZone`/`GameFlowManager` 구조를 그대로 재사용한다. `KeyAssigner`에 다른 매니저들과 동일한 Awake 싱글톤 패턴을 추가하고, `Checkpoint`가 통과 시 이를 호출하도록 연결한다. `CameraFollow`는 위치 추적에 더해 바위를 항상 바라보도록(LookAt) 개선한다. 나머지는 Unity Editor에서의 지형/물리 재질 작업이다.

**Tech Stack:** Unity (URP), Netcode for GameObjects 2.13.1, C#, Unity Terrain, PhysicMaterial

## Global Constraints
- 4인 전용, 별도 능동적 방해 도구 없음 (키 분배 자체가 트롤링 원천) — `docs/superpowers/specs/2026-08-25-cooperative-mountain-climb-design.md` 참고
- 정식 스코어/타이머/세이브 시스템은 이번 스코프에 포함하지 않음
- 이번 계획은 **전체 산이 아니라 세그먼트 1개짜리 검증판**만 만든다. 전체 맵 확장은 이 계획의 플레이테스트(Task E)가 통과한 뒤 별도 계획으로 진행한다

## 테스트 전략 (중요)
이 프로젝트에는 자동화된 테스트 스위트가 없고(`com.unity.test-framework` 패키지만 설치되어 있고 실제 Test Runner 어셈블리는 없음), Netcode 멀티플레이어 동작을 자동 테스트하려면 별도의 테스트 인프라 구축이 필요해 이번 스코프에서는 하지 않는다. 대신 각 코드 작업은 **`GameNetworkManager`에 이미 구현된 로컬 모드(호스트+로컬 클라이언트)를 이용한 수동 플레이테스트**로 검증한다. 각 작업(Task)마다 정확히 무엇을 확인해야 하는지 구체적인 체크리스트를 제공한다.

---

### Task A: 체크포인트 통과 시 키 재배정 연동

**Files:**
- Modify: `Assets/Scripts/KeyAssigner.cs`
- Modify: `Assets/Scripts/Checkpoint.cs`

**Interfaces:**
- Consumes: 없음 (기존 `NetworkManager.Singleton.ConnectedClientsList`, `PlayerController.AssignedKeyMask`)
- Produces: `public static KeyAssigner Instance` — 이후 다른 스크립트가 `KeyAssigner.Instance.AssignKeys()`를 호출할 수 있게 됨

- [ ] **Step 1: `KeyAssigner`에 다른 매니저들(`CheckpointManager`, `GameFlowManager`, `BoulderSwapper`)과 동일한 Awake 싱글톤 패턴 추가**

`Assets/Scripts/KeyAssigner.cs`의 클래스 선언 바로 아래에 추가:

```csharp
public class KeyAssigner : NetworkBehaviour
{
    public static KeyAssigner Instance { get; private set; }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        // 서버에서만, 잠깐 기다린 뒤 자동 배정
        if (IsServer)
            StartCoroutine(AutoAssignWhenReady());
    }
    // ... 이하 기존 코드 그대로
```

- [ ] **Step 2: 유니티 에디터에서 컴파일 에러 없는지 확인**

Unity Editor 하단 Console에 빨간 에러가 없어야 한다. (Awake 중복 정의 등 흔한 실수 확인)

- [ ] **Step 3: `Checkpoint`가 체크포인트 통과 시 키를 재배정하도록 연결**

`Assets/Scripts/Checkpoint.cs`의 `OnTriggerEnter` 안, `CheckpointManager.Instance.SetCheckpoint(...)` 호출 다음 줄에 추가:

```csharp
        if (other.CompareTag(boulderTag))
        {
            activated = true;

            // 체크포인트 갱신
            CheckpointManager.Instance.SetCheckpoint(transform.position, transform.rotation);

            // 체크포인트 통과 시 키 재배정 (매 구간마다 다시 섞어서 긴장감 유지)
            if (KeyAssigner.Instance != null)
                KeyAssigner.Instance.AssignKeys();

            // 바위 교체 옵션이 켜져 있으면 교체
            if (swapBoulder && BoulderSwapper.Instance != null)
                BoulderSwapper.Instance.SwapBoulder(boulderType, transform.position);
        }
```

- [ ] **Step 4: 로컬 4인 플레이테스트로 동작 확인**

1. `GameNetworkManager`의 `mode`를 `Local`로 설정한 씬(또는 인스펙터)에서 하나는 Editor Play로 "로컬 방 만들기(호스트)", 나머지 3개는 Development Build(또는 두 번째/세 번째 Editor 인스턴스, 사용 가능하다면 Window > Multiplayer Play Mode의 가상 플레이어)로 "로컬 접속"
2. 4명 모두 접속 후 콘솔에 `키 배정 완료! (인원: 4)` 로그가 한 번 출력되는지 확인
3. 각 클라이언트 콘솔에 `[내 키 배정] → ...` 로그로 서로 다른 키 1개씩 배정됐는지 확인 (4인이므로 1인 1키)
4. 바위를 굴려 체크포인트 트리거를 통과시키고, 콘솔에 `체크포인트 갱신: ...` 다음에 `키 배정 완료!` 로그가 다시 찍히는지, 그리고 각자 배정된 키가 이전과 달라졌는지 확인

Expected: 체크포인트를 지날 때마다 키 배정이 바뀐다.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/KeyAssigner.cs Assets/Scripts/Checkpoint.cs
git commit -m "feat: reshuffle player keys on checkpoint pass"
```

---

### Task B: 카메라가 바위를 항상 바라보도록 개선

**Files:**
- Modify: `Assets/Scripts/CameraFollow.cs`

**Interfaces:**
- Consumes: 없음 (기존 `target` 필드, 기존 `FindCurrentBoulder()`)
- Produces: `[SerializeField] bool lookAtTarget` — 인스펙터에서 켜고 끌 수 있는 옵션 (기본값 true)

- [ ] **Step 1: `LateUpdate`에서 위치 보간 뒤 바위를 바라보도록 추가**

`Assets/Scripts/CameraFollow.cs`를 아래와 같이 수정:

```csharp
public class CameraFollow : MonoBehaviour
{
    [Header("따라갈 대상 (자동으로 현재 바위를 찾음)")]
    [SerializeField] Transform target;

    [Header("카메라 위치")]
    [SerializeField] Vector3 offset = new Vector3(0f, 3f, -10f);
    [SerializeField] float followSpeed = 5f;

    [Header("수직 등반 시야")]
    [SerializeField] bool lookAtTarget = true;   // 켜면 카메라가 항상 바위를 바라봄 (가파른 지형에서 시야 확보용)

    [Header("바위 자동 추적")]
    [SerializeField] bool autoFindBoulder = true;
    [SerializeField] float findInterval = 0.5f;

    float findTimer;

    void LateUpdate()
    {
        if (autoFindBoulder)
        {
            findTimer -= Time.deltaTime;
            if (target == null || findTimer <= 0f)
            {
                FindCurrentBoulder();
                findTimer = findInterval;
            }
        }

        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSpeed * Time.deltaTime);

        if (lookAtTarget)
            transform.LookAt(target);
    }

    void FindCurrentBoulder()
    {
        var boulder = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .OfType<IRollable>()
            .FirstOrDefault();

        if (boulder != null)
            target = ((MonoBehaviour)boulder).transform;
    }
}
```

(`FindCurrentBoulder`, 필드 목록 이외의 나머지 로직은 기존과 동일 — 변경분은 `lookAtTarget` 필드와 `LateUpdate` 안의 `if (lookAtTarget) transform.LookAt(target);` 한 줄이다.)

- [ ] **Step 2: 유니티 에디터에서 컴파일 에러 없는지 확인**

- [ ] **Step 3: Play Mode에서 확인**

1. Play Mode 진입 후 바위를 경사면 위아래로 굴려본다
2. 카메라가 위치를 따라가면서 항상 바위 쪽을 바라보는지(화면 중앙에서 바위가 벗어나지 않는지) 확인
3. `lookAtTarget`을 인스펙터에서 꺼봤을 때 기존처럼 고정 각도로만 따라가는지 확인 (되돌리기 가능한지 검증)

Expected: `lookAtTarget = true`일 때 가파른 경사에서도 바위가 화면 밖으로 벗어나지 않는다.

- [ ] **Step 4: Commit**

```bash
git add Assets/Scripts/CameraFollow.cs
git commit -m "feat: camera looks at boulder for steep vertical terrain"
```

---

### Task C: 경사면 마찰 물리 재질(PhysicMaterial) 제작 및 적용

**Files:**
- Create: `Assets/Settings/BoulderSlope.physicMaterial` (Unity PhysicMaterial 애셋)
- Modify: `Boulder.prefab`, `Sphere.prefab`의 콜라이더에 위 머티리얼 할당 (Unity Editor에서 수동)

**Interfaces:**
- Consumes: 없음
- Produces: 마찰이 적용된 PhysicMaterial 애셋 (경로: `Assets/Settings/BoulderSlope.physicMaterial`), Task D/E에서 이 값을 기준으로 튜닝

- [ ] **Step 1: PhysicMaterial 애셋 생성**

Unity Editor에서: `Assets/Settings` 폴더 우클릭 → Create → Physic Material → 이름을 `BoulderSlope`로 지정

- [ ] **Step 2: 초기 마찰값 설정**

인스펙터에서 아래 값으로 시작 (경사면에서 힘을 주지 않으면 서서히 미끄러지고, 힘을 주면 버틸 수 있는 정도가 목표):
- Dynamic Friction: `0.6`
- Static Friction: `0.6`
- Bounciness: `0`
- Friction Combine: `Average`
- Bounce Combine: `Average`

- [ ] **Step 3: Boulder/Sphere 프리팹의 콜라이더에 머티리얼 할당**

`Assets/Boulder.prefab`, `Assets/Sphere.prefab`을 각각 열어 Collider 컴포넌트의 Material 슬롯에 `BoulderSlope`를 드래그해 할당

- [ ] **Step 4: Commit**

```bash
git add "Assets/Settings/BoulderSlope.physicMaterial" "Assets/Settings/BoulderSlope.physicMaterial.meta" Assets/Boulder.prefab Assets/Sphere.prefab
git commit -m "feat: add tunable slope friction material for boulder/sphere"
```

(주의: 정확한 마찰값은 Task E 플레이테스트에서 실제 지형 경사각에 맞춰 다시 조정한다. 이 Step은 시작점을 만드는 것이다.)

---

### Task D: 검증용 산악 지형 세그먼트 1개 그레이박스 제작

**Files:**
- Modify: `Assets/Scenes/Game.unity` (Unity Terrain 지형 + 체크포인트 + 임시 GoalZone 배치)

**Interfaces:**
- Consumes: Task A의 `Checkpoint`, Task C의 `BoulderSlope` 머티리얼
- Produces: 플레이테스트 가능한 세그먼트 1개 (Task E에서 사용)

- [ ] **Step 1: 기존 `Assets/New Terrain.asset`을 활용해 세그먼트 지형 조각**

`Game.unity`를 열고 Terrain 오브젝트를 아래 기준으로 조각한다:
- 시작 지점(y=0 부근)에서 위로 약 80m 상승하는 하나의 오르막 구간
- 평균 경사각 35~45도, 군데군데 60도 이상의 급경사 구간 포함
- 폭은 대부분 5~8m, 가장 좁은 구간은 2~3m까지 줄여서 "옆으로 떨어질 수 있는" 긴장감을 준다
- Terrain의 Physics 설정(Terrain 컴포넌트 → Terrain Collider의 Material 슬롯)에도 Task C의 `BoulderSlope`를 할당

- [ ] **Step 2: 시작 지점에 `CheckpointManager`의 `startPoint` 배치**

씬에 있는 `CheckpointManager` 오브젝트의 `Start Point` 필드가 세그먼트 시작 지점(바닥, y=0 부근)을 가리키도록 설정

- [ ] **Step 3: 세그먼트 정상에 `Checkpoint` 1개 배치**

빈 GameObject에 `Checkpoint.cs`를 붙이고 Box Collider(Is Trigger 체크)를 추가해 세그먼트 정상(약 y=80 지점)에 배치. `Boulder Tag`는 기존 기본값(`Boulder`) 그대로 사용

- [ ] **Step 4: 세그먼트 정상에 임시 `GoalZone` 배치**

같은 위치(또는 바로 위)에 `GoalZone.cs`를 붙인 트리거 콜라이더를 배치. 이건 전체 맵의 진짜 정상이 아니라, 이번 세그먼트 하나만으로 클리어 흐름(`GameFlowManager.GameClear()`)을 끝까지 테스트하기 위한 임시 배치다. 나중에 세그먼트를 이어붙일 때 제거하고 다음 세그먼트로 연결한다

- [ ] **Step 5: `BoulderRespawn`의 `fallThreshold`를 이 세그먼트 기준으로 설정**

`Boulder.prefab`, `Sphere.prefab`의 `BoulderRespawn` 컴포넌트에서 `Fall Threshold`를 세그먼트 바닥(y=0)보다 한참 아래(예: `y = -15`)로 설정. 목표는 "지형 위에서의 미끄러짐"으로는 절대 발동하지 않고, 지형을 완전히 벗어나 떨어졌을 때만 발동하는 것

- [ ] **Step 6: Commit**

```bash
git add Assets/Scenes/Game.unity
git commit -m "feat: build first vertical-slice mountain segment"
```

---

### Task E: 로컬 4인 플레이테스트로 핵심 재미 검증 (Go/No-Go 게이트)

**Files:**
- 없음 (플레이 검증 및 필요 시 Task C 값 재조정)

**Interfaces:**
- Consumes: Task A~D의 결과물 전체
- Produces: 다음 단계(전체 맵 확장 계획) 진행 여부 판단 근거

- [ ] **Step 1: 4개의 로컬 인스턴스로 접속**

Task A Step 4와 동일한 방식으로 호스트 1 + 로컬 클라이언트 3, 총 4명 접속

- [ ] **Step 2: 아래 체크리스트를 실제로 플레이하며 하나씩 확인**

- [ ] 4명이 각자 다른 키 1개씩 배정받는다 (콘솔 로그로 확인)
- [ ] 경사면에서 아무도 힘을 주지 않으면 바위가 서서히 미끄러져 내려간다 (즉시 멈추거나, 반대로 끝없이 미끄러지지 않는다)
- [ ] 좁은 구간에서 방향이 서로 안 맞으면 바위가 옆으로 빠져 굴러떨어질 수 있다
- [ ] 지형 위에서의 미끄러짐만으로는 체크포인트 순간이동이 발동하지 않는다 (Task D Step 5 확인)
- [ ] 지형을 완전히 벗어나 떨어지면 마지막 체크포인트로 순간이동 복귀한다
- [ ] 체크포인트를 통과하면 각자 배정된 키가 바뀐다 (Task A 확인)
- [ ] 정상(임시 GoalZone)에 도달하면 클리어 로그가 뜨고, 일정 시간 후 로비로 복귀한다
- [ ] (주관적) 플레이 중 팀원들이 실제로 웃거나 "야 뭐야" 하는 반응이 나온다

- [ ] **Step 3: 체크리스트 중 물리 관련 항목이 실패하면 Task C 값 재조정**

- 바위가 거의 미끄러지지 않고 그냥 눌러붙어 있다 → `Dynamic Friction`을 `0.4` 방향으로 낮춰서 재시도
- 바위가 너무 빨리/걷잡을 수 없이 미끄러져 회복이 불가능하다 → `Dynamic Friction`을 `0.75` 방향으로 높이거나, 경사각을 완만하게(Task D Step 1 지형을 일부 조정)

- [ ] **Step 4: 결과 기록**

체크리스트 통과 여부와, 실패한 항목이 있었다면 어떻게 조정했는지를 커밋 메시지 또는 `docs/superpowers/specs/2026-08-25-cooperative-mountain-climb-design.md`의 "리스크 및 열린 질문" 섹션에 짧게 추가 기록한다. 전체 체크리스트가 통과하면 이 계획은 완료된 것이고, 나머지 4개 구간(총 5개, 약 1시간) 확장은 별도의 새 구현 계획으로 진행한다.

- [ ] **Step 5: (선택) 조정 사항이 있었다면 Commit**

```bash
git add Assets/Boulder.prefab Assets/Sphere.prefab "Assets/Settings/BoulderSlope.physicMaterial"
git commit -m "tune: adjust slope friction after vertical-slice playtest"
```

---

## Self-Review 결과 (계획 작성자 기록)

- **스펙 커버리지**: 스펙의 "게임 루프"(체크포인트마다 키 재배정), "레벨 디자인 & 낙하 페널티"(미끄러짐 vs 순간이동 구분, 체크포인트 간격), "기술적 구현 범위"(BoulderRespawn/Checkpoint/CameraFollow 변경, 물리 재질 튜닝)는 모두 Task A~E에서 다룬다. 스펙의 "1시간 전체 맵" 자체와 "정식 스코어" 등은 명시적으로 비목표/차기 계획으로 분리했다.
- **플레이스홀더 스캔**: "적절히 처리" 류의 모호한 문구 없음. 모든 수치(친화값, 경사각, 높이)는 시작값을 명시하고 조정 기준까지 Step 3에 적어뒀다.
- **타입/네이밍 일관성**: `KeyAssigner.Instance`, `CameraFollow.lookAtTarget`, `BoulderSlope.physicMaterial` 이름이 Task 전체에서 동일하게 쓰인다.
