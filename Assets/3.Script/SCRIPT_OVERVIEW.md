# Script Overview

이 문서는 `Assets/3.Script` 아래의 메인 게임 스크립트를 기준으로 각 파일의 역할, 주요 내부 구성, 다른 스크립트와의 연결을 정리한 문서입니다. `Resources`와 `TutorialInfo` 아래 외부 에셋/샘플 스크립트는 마지막 부록에 따로 정리했습니다.

## 전체 흐름

### 런타임 시작

`GameRuntimeBootstrap`이 씬 로드 후 자동 생성되어 `ItemManager`, `InventoryManager`, `QuestManager`, `TutorialControlsUI`, `TutorialResultUI`를 보장하고, 이어서 `EventSystem`, `PlayerInteractionController`, `PlayerRespawnController`를 준비합니다. 씬에 이미 같은 컴포넌트가 있으면 그것을 사용합니다. UI 오브젝트는 `GameScene`의 `GameHUDCanvas` 하위에 미리 만들어져 있고, UI 스크립트들은 해당 하위 오브젝트를 찾아 활성/비활성 및 텍스트 갱신만 담당합니다. 일부 요소(HP 수치 텍스트, 탄약 아이콘, 보스 보호 잠금 아이콘, 조작키/결과 모달 등)는 `RuntimeUiFactory` 또는 코드로 런타임에 생성합니다.

### 튜토리얼 진행 흐름

1. 게임 시작 직후 `TutorialControlsUI`가 조작키 이미지를 모달로 띄우고 `Time.timeScale`을 0으로 만듭니다. X 버튼으로 처음 닫으면 `FirstClosed` 이벤트가 발생합니다. 게임 중 `ESC`로 같은 UI를 다시 열 수 있습니다.
2. `FirstClosed`를 받은 `NpcQuestMarker`가 상관 NPC 머리 위에 마커를 표시합니다. 대화를 시작하면 숨기고, 퀘스트 처치 수가 완료 조건을 채우면 다시 표시합니다.
3. 퀘스트 수락 전에 퀘스트 구역에 들어가면 `QuestMonsterSpawner`가 상관 통신을 띄우고, 퀘스트 완료 전에는 `BossRoomGate`의 보이지 않는 벽이 보스룸 입구를 막습니다.
4. 퀘스트 구역에서는 `QuestMonsterSpawner`가 웨이브 단계로 몬스터를 생성합니다(1차 1마리, 처치 후 2차 2마리).
5. 퀘스트 완료 후 보스룸에 처음 들어가면 `BossMonsterSpawner`가 인트로 Timeline을 재생합니다. 이 동안 HUD와 퀘스트창이 숨겨지고 입력이 컷씬 잠금으로 막힙니다. Timeline이 끝나면 보스가 생성되고 HUD가 복구됩니다.
6. 보스를 처치하면 `BossMonsterSpawner.BossDefeated` 이벤트가 발생하고, `TutorialResultUI`가 상관 통신 후 결과 화면(소요 시간, 사망 횟수)을 열어 확인 버튼으로 다음 씬(비어 있으면 현재 씬 재시작)으로 이동합니다.

### 사망/재시작 흐름

`Player.TakeDamage()`가 HP 0을 감지하면 `PlayerDeadState`로 전환하고 `Died` 이벤트를 발생시킵니다. `PlayerRespawnController`가 사망 횟수를 올리고, 사망 연출 후 상관 통신 "시뮬레이션 재가동."을 띄운 뒤 현재 `CheckpointZone`으로 이동해 HP/탄약을 최대치로 회복시킵니다. 퀘스트 구역에서 죽으면 살아 있는 몬스터를 스폰 위치로 되돌리고(`QuestMonsterSpawner.ResetMonstersForPlayerRespawn`), 보스전 중 죽으면 `BossMonsterSpawner.ResetForRetry()`가 보스 HP 초기화, 미사일 제거, 퇴로 돌 비활성화, 포션 수량 복원(`InventoryManager.RestoreSnapshot`)을 처리합니다. 다시 보스룸에 들어가면 인트로를 생략하고 돌을 복원한 채 전투를 시작합니다.

### 플레이어 흐름

`PlayerController`가 `PlayerState`들을 등록하고 현재 상태의 `StateUpdate()`를 호출합니다. 기본 이동은 `PlayerMoveState`, 사격은 `PlayerAttackState`, 재장전/회피/수류탄/피격/사망은 각 상태 스크립트가 담당합니다. 총알은 `PlayerBulletPool`에서 꺼내고, 충돌 시 `DamageSubject.BulletDamage`로 데미지 이벤트를 보냅니다. 수류탄 준비 상태는 `Q`를 다시 눌러야 취소되며 `ESC`는 조작키 UI 전용입니다.

### 데미지 흐름

데미지는 `DamageSubject`의 옵저버 방식으로 전달됩니다. 플레이어 총알은 `BulletDamage`를 알리고, 적 공격/미사일은 `EnemyDamage`를 알립니다. `Enemy`와 `MissileBoss`, `Player`는 `IDamageObserver`를 구현해 자신이 타겟일 때만 데미지를 처리합니다.

### 퀘스트 흐름

NPC와 대화하면 `NpcQuestGiver`가 `QuestManager`에 퀘스트 데이터를 물어보고, 수락/진행/완료 보상 지급을 처리합니다. 대사에 `/`가 있으면 페이지로 나눠 F로 넘기며, 마지막 페이지에서 F를 누르면 다음 단계(수락 등)로 진행합니다. 대화 중 상호작용 범위를 벗어나면 대화창을 닫고 같은 단계의 첫 페이지부터 다시 시작합니다. 적이 죽으면 `Enemy.TakeDamage()`에서 `QuestKillNotifier`가 킬 이벤트를 보내고, `QuestManager`가 활성 퀘스트의 조건을 갱신합니다. 보상 수령 후 퀘스트는 활성 목록에서 제거되고 완료 목록에 기록됩니다.

### 아이템/장비창 흐름

`ItemManager`가 CSV와 `ItemDatabase` ScriptableObject를 합쳐 아이템 목록을 만듭니다(`Cooldown` 포함). `InventoryManager`가 수량을 관리하고 아이템 사용(`TryUseItem`)과 아이템 Key별 재사용 대기 시간을 처리합니다. `EquipmentWindowUI`는 `Tab`으로 열리고, 인벤토리 슬롯 버튼을 런타임에 만들어 클릭 시 `InventoryManager.TryUseItem()`을 호출하며 사유별 결과 문구와 남은 대기 시간을 표시합니다.

### 데이터 파일

| 파일 | 위치 | 설명 |
|---|---|---|
| `items.csv` | `Assets/Resources/Data` | UTF-8. 열: `Key,Name,Type,HealAmount,Cooldown,Description`. `Type`은 `ItemType` 열거형 값을 사용합니다. |
| `quests.tsv.txt` | `Assets/Resources/Data` | UTF-8, 탭 구분. 대사에 `/`를 넣으면 대화 페이지 구분자로 사용됩니다. |
| `ItemDatabase.asset`, `items/*.asset` | `Assets/Resources/Data` | `Tools/Game Data/Rebuild Item Database From CSV`로 CSV에서 생성합니다. |
| UI 이미지 | `Assets/4.Sprite/UI` | 이 폴더의 텍스처는 자동으로 Sprite로 임포트됩니다(`UiSpriteImportPostprocessor`). `ammo_icon_white.png`, `tutorial_controls.png` 등. |

## Core

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `GameRuntimeBootstrap.cs` | 런타임 필수 매니저, UI 컨트롤러, 입력/이벤트 시스템을 자동 준비합니다. | `RuntimeInitializeOnLoadMethod`, `EnsureManager`, `EnsureEventSystem`, `EnsurePlayerInteractionController`, `EnsurePlayerRespawnController` | `ItemManager`, `InventoryManager`, `QuestManager`, `TutorialControlsUI`, `TutorialResultUI`, `PlayerInteractionController`, `PlayerRespawnController` |
| `GameInputState.cs` | 메뉴/UI/컷씬이 열려 있을 때 게임플레이 입력을 막는 전역 상태입니다. | `menuBlockers`, `cutsceneBlockers`, `IsGameplayBlocked`, `IsCutsceneActive`, `SetMenuOpen`, `SetCutsceneActive` | `PlayerController`, `PlayerMoveState`, `PlayerGrenadeState`, `EquipmentWindowUI`, `PlayerInteractionController`, `NpcQuestGiver`, `TutorialControlsUI`, `TutorialResultUI`, `BossMonsterSpawner` |
| `DelimitedTextParser.cs` | CSV/TSV 텍스트를 헤더 기반 딕셔너리 목록으로 파싱합니다. | 따옴표 처리, 빈 줄/주석 무시, BOM 제거 | `QuestManager`, `ItemManager`, `ItemDatabaseAssetBuilder` |

## Player

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `Player.cs` | 플레이어의 HP, 탄약, 상태 플래그와 피격/회복을 관리합니다. | `PlayerStatus`, `TakeDamage`, `Heal`, `OnDamageNotified`, `StatusChanged`, `Died` | `DamageSubject.EnemyDamage`, `PlayerController`, `InventoryManager`, `PlayerRespawnController` |
| `PlayerController.cs` | 플레이어 상태 머신, 이동, 조준, 사격, 탄약 재장전을 총괄합니다. | `stateMap`, `ChangeState`, `Move`, `TryFire`, `UpdateAimPointByScreenCenter` | `PlayerState`, `PlayerBulletPool`, `PlayerBullet`, `GameInputState` |
| `PlayerRespawnController.cs` | 사망 후 체크포인트에서 재시작하고 사망 횟수를 집계합니다. | `DeathCount`, `DeathCountChanged`, `SetCheckpoint`, `RespawnRoutine`, `TeleportTo`, `RestorePlayer` | `Player.Died`, `CheckpointZone`, `QuestMonsterSpawner`, `BossMonsterSpawner`, `DialogueUI` |
| `PlayerCamera.cs` | 플레이어를 따라가는 카메라 타겟의 위치/마우스 회전을 갱신합니다. | `yaw`, `pitch`, `LateUpdate`, `FindPlayerIfMissing` | `Player` |
| `PlayerState.cs` | 플레이어 상태들의 공통 베이스 클래스입니다. | `StateName`, `Initialize`, `StateEnter/Update/Exit` | 모든 `Player/States/*` |

## Player States

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `PlayerMoveState.cs` | 기본 이동 상태입니다. 이동/달리기/회피/수류탄/재장전/공격 입력을 분기합니다. | `StateUpdate`, `GameInputState` 체크 | `PlayerController`, `PlayerAttackState`, `PlayerDodgeState`, `PlayerGrenadeState`, `PlayerReloadingState` |
| `PlayerAttackState.cs` | 마우스 좌클릭 사격 상태입니다. 조준 방향으로 플레이어를 돌리고 총알을 발사합니다. | `TryShoot`, `attackTimer`, `Attack` 트리거 | `PlayerController.TryFire`, `PlayerBulletPool` |
| `PlayerReloadingState.cs` | 재장전 애니메이션 시간 후 탄약을 채웁니다. | `ReloadCoroutine`, `Reloading` 트리거 | `PlayerController.ReloadAmmo` |
| `PlayerDodgeState.cs` | 전방 회피 이동과 회피 애니메이션을 처리합니다. | `dodgeDistance`, `dodgeTimer`, `Dodge` 트리거 | `PlayerController.MoveByWorldDirection` |
| `PlayerGrenadeState.cs` | 수류탄 들기, 궤적 표시, 던지기, 수류탄 중 회피를 처리합니다. `Q` 재입력으로 취소하며 입력이 막힌 동안에는 입력을 받지 않습니다. | `heldGrenade`, `trajectoryLine`, `ThrowGrenade`, `DrawTrajectory` | `GrenadeProjectile`, `PlayerController`, `LineRenderer`, `GameInputState` |
| `PlayerDamagedState.cs` | 피격 후 무적 시간과 Get Up 애니메이션 복귀를 처리합니다. | `damagedCoroutine`, `IsInvincible`, `Damaged` 트리거 | `Player`, `PlayerController` |
| `PlayerDeadState.cs` | 플레이어 사망 상태입니다. 사망 애니메이션과 커서 해제를 처리합니다. 재시작은 `PlayerRespawnController`가 담당합니다. | `Dead` 트리거, 커서 표시 | `Player`, `PlayerRespawnController` |

## Player Weapons

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `PlayerBullet.cs` | 플레이어 총알 이동, 충돌, 데미지 이벤트, 풀 반환을 처리합니다. | `Initialize`, `Stop`, `Hit`, `GetDamageTarget`, `ReturnToPool` | `DamageSubject.BulletDamage`, `Enemy`, `MissileBoss`, `PlayerBulletPool` |
| `PlayerBulletPool.cs` | 총알 오브젝트 풀입니다. 부족하면 확장 가능하게 생성합니다. | `Initialize`, `GetBullet`, `ReturnBullet`, `CreateBullet` | `PlayerController`, `PlayerBullet` |
| `GrenadeProjectile.cs` | 수류탄 투척 후 물리 이동, 바운스/구르기, 지연 폭발을 처리합니다. | `SetHeld`, `Throw`, `IgnoreCollisionsWith`, `ExplodeAfterDelay`, `ReduceBounce` | `PlayerGrenadeState` |

## Enemy Common

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `Enemy.cs` | 적 공통 베이스입니다. 상태 머신, 이동, 피격, 플레이어 감지, 태그 탐색을 담당합니다. | `EnemyType`, `stateMap`, `ChangeState`, `MoveTo`, `TakeDamage`, `OnDamageNotified`, `SpawnAt` | `EnemyState`, `DamageSubject.BulletDamage`, `QuestKillNotifier` |
| `EnemyState.cs` | 적 상태들의 공통 베이스 클래스입니다. | `StateName`, `Initialize`, `StateEnter/Update/Exit` | 일반 적 상태, 보스 상태 |
| `DamageSubject.cs` | 데미지 이벤트 옵저버 허브입니다. | `BulletDamage`, `EnemyDamage`, `Register`, `Unregister`, `Notify` | `Player`, `Enemy`, `MissileBoss`, 무기/공격 스크립트 |
| `DamageEventData.cs` | 데미지 이벤트의 타겟, 소스, 데미지량, 피격 위치/방향 데이터입니다. | readonly struct | `DamageSubject` |
| `IDamageObserver.cs` | 데미지 이벤트를 받을 대상의 인터페이스입니다. | `OnDamageNotified` | `Player`, `Enemy`, `MissileBoss` |

## Enemy States

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `EnemyIdleState.cs` | 적 대기 상태입니다. 플레이어 감지 또는 보스 패턴 시작 조건을 검사합니다. | `QuestMonster` 방 활성 체크, `BossMonster.CanStartPattern` | `Enemy`, `QuestMonster`, `BossMonster` |
| `EnemyChaseState.cs` | 플레이어 추적 상태입니다. 공격 거리면 공격, 플레이어를 잃으면 대기로 갑니다. | `MoveTo`, `ShouldAttackPlayer` | `Enemy`, `QuestMonster` |
| `EnemyAttackState.cs` | 일반 적 공격 상태입니다. 공격 애니메이션 후 재공격/추적을 결정합니다. | `Attack` 트리거, `timer` | `Enemy`, `QuestMonster` |
| `EnemyReturnState.cs` | 퀘스트 방 비활성 등으로 적을 스폰 위치로 돌려보냅니다. | `arriveDistance`, `SpawnPosition`, `MovePosition` | `QuestMonster` |
| `EnemyDeadState.cs` | 적 사망 애니메이션 트리거 후 오브젝트를 지연 파괴합니다. | `Dead` 트리거, `Destroy(enemy.gameObject, 5f)` | `Enemy` |

## Quest Enemy

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `QuestMonster.cs` | 퀘스트 방 안에서만 피해/전투가 가능한 적입니다. | `playerInQuestRoom`, `SetQuestRoomActive`, `CanTakeDamage` | `Enemy`, `QuestMonsterSpawner` |
| `QuestMonsterSpawner.cs` | `questKey` 퀘스트가 수락된 상태에서 플레이어가 퀘스트 룸에 들어오면 웨이브 단계(0 미생성, 1 1차, 2 2차)로 몬스터를 생성합니다. 현재 웨이브를 모두 처치하면 이펙트, 상관 통신, 지연 후 다음 웨이브를 생성하고, 구역 밖이면 보류합니다. 퀘스트 수락 전 진입 시 상관 통신 안내와 사망 후 몬스터 복귀도 담당합니다. | `Wave`(스폰 포인트 + 알림 문구), `waveStage`, `SpawnFirstWave`, `TryStartNextWave`, `SpawnNextWaveRoutine`, `OnEnemyKilled`, `ResetMonstersForPlayerRespawn`, `OnPlayerRespawned` | `QuestManager`, `QuestKillNotifier`, `QuestMonster`, `DialogueUI` |
| `EnemyKnifeHitbox.cs` | 적 근접 공격 히트박스입니다. Player 태그 충돌 시 EnemyDamage를 보냅니다. | `damage`, `owner`, `OnTriggerEnter` | `DamageSubject.EnemyDamage`, `Player` |
| `Enemy_HPPosition.cs` | QuestEnemy HP UI가 적 머리 위 화면 좌표를 따라가게 합니다. | `WorldToScreenPoint`, `Initialize`, `LateUpdate` | `EnemyHealthBarSpawner`, `GameHUDCanvas` |
| `Enemy_HPviewer.cs` | QuestEnemy HP 슬라이더 값을 `Enemy.CurrentHp / Enemy.MaxHp`로 갱신합니다. | `Initialize`, `Update`, `Slider.value` | `Enemy`, `EnemyHealthBarSpawner` |
| `EnemyHealthBarSpawner.cs` | QuestEnemy용 스크린 공간 HP 슬라이더를 `GameHUDCanvas`에 생성합니다. | `CreateHealthBar`, `FindHudCanvas`, `CreateSlider` | `QuestMonster`, `Enemy_HPPosition`, `Enemy_HPviewer` |

## Boss Enemy

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `BossMonster.cs` | 보스 전체 제어입니다. 방 활성화, 패턴 선택, 미사일 생성, 도발 경고/충격, 방어 상태를 관리합니다. 보호 상태가 바뀌면 `BossStateChanged`를 발생시킵니다. | `SelectNextPattern`, `TryBeginPattern`, `SpawnShotMissile`, `SpawnBigShotMissile`, `SetBigShotShieldActive`, `ShowTauntWarning`, `DealTauntImpactDamage` | `Enemy`, 보스 상태 스크립트, `Missile`, `MissileBoss`, `DamageSubject`, `BossHealthUI` |
| `BossMonsterSpawner.cs` | `requiredQuestKey` 퀘스트가 완료된 뒤 보스 방에 진입하면 인트로 Timeline 후 보스를 한 번 생성합니다. 컷씬 동안 HUD/퀘스트창을 숨기고 입력을 막으며, 보스전 사망 시 재시작(`ResetForRetry`), 처치 시 `BossDefeated` 이벤트를 담당합니다. 보스룸 최초 진입 시 포션 수량을 스냅샷으로 저장합니다. | `TryActivateBossRoom`, `SpawnOnce`, `BeginCutsceneUi`, `EndCutsceneUi`, `IsBossFightActive`, `ResetForRetry`, `HideRetreatBlockers`, `RestoreRetreatBlockers`, `BossDefeated` | `QuestManager`, `BossMonster`, `PlayableDirector`, `PlayerStatusHUD`, `QuestLogUI`, `GameInputState`, `InventoryManager`, `TutorialResultUI` |
| `BossRoomGate.cs` | `requiredQuestKey` 퀘스트를 완료하기 전까지 보스룸 입구를 보이지 않는 벽으로 막고, 가까이 가면 상관 통신으로 안내합니다. 완료하면 벽을 비활성화합니다. | `wallCollider`, `Refresh`, 접근 거리 판정, `OnDrawGizmos` | `QuestManager`, `DialogueUI` |
| `Missile.cs` | 보스 일반 미사일입니다. 고정 지점까지 베지어 곡선으로 날아가며 플레이어 타격 시 데미지를 줍니다. | `InitializeFixed`, `MoveAlongBezier`, `HandleHit` | `BossMonster`, `DamageSubject.EnemyDamage` |
| `MissileBoss.cs` | 보스 큰 미사일입니다. 플레이어를 추적하고 총알 데미지로 파괴될 수 있으며 `HealthChanged`로 체력 변화를 알립니다. | `InitializeHoming`, `OnDamageNotified`, `MoveTo`, `HandleHit`, `HealthChanged` | `BossMonster`, `PlayerBullet`, `DamageSubject`, `MissileBossHealthBar` |
| `MissileBossHealthBar.cs` | 대형 미사일 위에 월드 공간 체력바를 표시합니다. 카메라를 바라보고 미사일 피해에 맞춰 줄어들며, 미사일이 사라지면 함께 제거됩니다. | `CreateBar`, `Refresh`, `LateUpdate`(빌보드) | `MissileBoss` |
| `BossTauntWarningView.cs` | 도발 패턴의 낙하 경고 범위 표시를 담당합니다. | 경고 표시/해제 | `BossMonster`, `BossTauntState` |

## Boss States

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `BossAttackSelectState.cs` | 보스의 Attack 상태에서 실제 패턴 상태를 선택해 전환합니다. | `SelectNextPattern` 호출 | `BossMonster` |
| `BossShotState.cs` | 여러 발의 일반 미사일을 순차 발사하는 패턴입니다. | `ShotRoutine`, `SpawnShotMissile`, `ShotInterval` | `BossMonster`, `Missile` |
| `BossBigShotState.cs` | 파괴 가능한 큰 미사일을 발사하고 그동안 보스를 무적 처리합니다. | `BigShotRoutine`, `SetBigShotShieldActive` | `BossMonster`, `MissileBoss` |
| `BossTauntState.cs` | 플레이어 위치를 추적해 경고 범위를 표시하고 낙하 충격 데미지를 줍니다. | `TauntRoutine`, `ShowTauntWarning`, `DealTauntImpactDamage` | `BossMonster`, `DamageSubject.EnemyDamage` |

## Interaction

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `PlayerInteractionController.cs` | 주기적으로 가까운 NPC를 찾고, 프롬프트 표시 및 `F` 상호작용을 처리합니다. | `FindNearestNpc`, `scanInterval`, `currentNpc` | `NpcQuestGiver`, `InteractionPromptUI`, `GameInputState` |
| `NpcQuestGiver.cs` | NPC가 항상 플레이어를 바라보고, 클릭/F 상호작용으로 퀘스트 인사/수락/진행/완료 보상을 처리합니다. 대사를 `/` 기준 페이지로 나눠 F로 넘기고, 범위를 벗어나면 대화창을 닫습니다. | `questKey`, `greeted`, `Interact`, `BeginDialogue`, `AdvanceDialogue`, `SplitPages`, `CloseDialogueIfOutOfRange`, `InteractionStarted` | `QuestManager`, `DialogueUI`, `GameInputState`, `NpcQuestMarker` |
| `NpcQuestMarker.cs` | 상관 NPC 머리 위 월드 공간 위치 마커입니다. 조작키 UI 첫 닫기와 퀘스트 완료 가능 시점에 표시하고 대화 시작 시 숨깁니다. 항상 카메라를 바라보며 위아래로 움직입니다. | `OnTutorialControlsFirstClosed`, `OnInteractionStarted`, `OnQuestsChanged`, `BuildMarker` | `NpcQuestGiver`, `TutorialControlsUI`, `QuestManager` |
| `CheckpointZone.cs` | 플레이어가 지나가면 현재 체크포인트로 등록되는 Trigger 구역입니다. 퀘스트 구역/보스룸 두 종류가 있으며 재시작 위치를 씬에서 지정합니다. | `CheckpointType`, `RespawnPosition`, `FindByType`, `OnDrawGizmos` | `PlayerRespawnController` |

## Quest

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `QuestManager.cs` | 퀘스트 데이터 로딩, 활성/완료 목록, 수락/완료/킬 진행도 갱신을 담당합니다. | `questMap`, `activeQuests`, `completedQuests`, `AcceptQuest`, `TryCompleteQuest`, `NotifyEnemyKilled` | `DelimitedTextParser`, `InventoryManager`, `QuestKillNotifier`, `QuestRuntimeState` |
| `QuestRuntimeState.cs` | 수락된 퀘스트의 현재 진행 상태입니다. | `Data`, `Status`, `CurrentCount`, `RequiredCount`, `AddProgress` | `QuestManager`, `QuestCondition` |
| `QuestCondition.cs` | TSV의 `Condition` 문자열을 언더바로 파싱하고 적 처치 조건 매칭을 수행합니다. | `Parse`, `MatchesEnemy`, `Normalize` | `QuestRuntimeState`, `Enemy`, `QuestMonster` |
| `QuestData.cs` | TSV 한 행에 해당하는 퀘스트 정의 데이터입니다. | 대사, 보상 키, 보상 수량, 조건 | `QuestManager`, `NpcQuestGiver` |
| `QuestKillNotifier.cs` | 적 처치 이벤트를 전역으로 전달합니다. | `EnemyKilled` 이벤트, `NotifyEnemyKilled` | `Enemy`, `QuestManager`, `QuestMonsterSpawner` |
| `QuestConditionType.cs` | 퀘스트 조건 타입 enum입니다. 현재는 `Kill`만 있습니다. | `Kill` | `QuestCondition` |
| `QuestStatus.cs` | 런타임 퀘스트 상태 enum입니다. | `Accepted`, `ReadyToComplete` | `QuestRuntimeState`, `QuestLogUI` |

## Item / Inventory

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `ItemManager.cs` | CSV와 ScriptableObject 아이템 DB를 합쳐 런타임 아이템 맵을 만듭니다. `Cooldown` 열을 파싱합니다. | `LoadItems`, `LoadCsv`, `MergeScriptableObjectItems`, `TryGetItem`, `ParseFloat` | `DelimitedTextParser`, `ItemDatabase`, `ItemDefinition` |
| `InventoryManager.cs` | 인벤토리 슬롯 수량, 아이템 추가/사용, HP 회복 적용, 아이템 Key별 재사용 대기 시간, 수량 스냅샷 저장/복원을 담당합니다. | `slots`, `AddItem`, `TryUseItem`, `UseItem`, `GetCooldownRemaining`, `SaveSnapshot`, `RestoreSnapshot`, `InventoryChanged` | `ItemManager`, `Player`, `EquipmentWindowUI`, `QuestManager`, `BossMonsterSpawner` |
| `ItemUseResult.cs` | 아이템 사용 시도의 결과(성공, 미보유, 사용 불가, 대기 중, HP 가득, 실패)와 남은 대기 시간을 담는 데이터입니다. | `ItemUseResultType`, `ItemUseResult` | `InventoryManager`, `EquipmentWindowUI` |
| `ItemDefinition.cs` | 아이템 ScriptableObject 정의입니다. CSV 데이터 위에 아이콘/표시명/회복량/재사용 대기 시간 등을 덮어쓸 수 있습니다. | `MergeWith`, `SetDefaults` | `ItemDatabase`, `ItemManager`, `ItemDatabaseAssetBuilder` |
| `ItemDatabase.cs` | 여러 `ItemDefinition`을 담는 ScriptableObject DB입니다. | `Items`, `Clear`, `AddOrReplace`, `TryGetDefinition` | `ItemManager`, `ItemDatabaseAssetBuilder` |
| `ItemData.cs` | 런타임 아이템 데이터입니다. | `Key`, `DisplayName`, `Description`, `Type`, `HealAmount`, `Cooldown`, `CanUse`, `Clone` | `ItemManager`, `InventoryManager`, `EquipmentWindowUI` |
| `InventorySlot.cs` | 인벤토리 한 칸의 아이템 키와 수량입니다. | `ItemKey`, `Amount` | `InventoryManager`, `EquipmentWindowUI` |
| `ItemType.cs` | 아이템 타입 enum입니다. | `None`, `Consumable`, `Equipment`, `Quest` | `ItemData`, `ItemDefinition`, `ItemManager` |

## UI

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `DialogueUI.cs` | NPC/장비창 메시지를 표시하는 대화 패널입니다. 화자 이름이 "상관"이고 기본 2.5초 뒤 자동으로 사라지는 상관 통신 공용 메서드를 제공합니다. | `Show`, `Hide(speaker)`, `ShowCommanderMessage`, `ShowCommander`(static), `HideAfter`, `ResolveReferences` | `NpcQuestGiver`, `EquipmentWindowUI`, `QuestMonsterSpawner`, `BossRoomGate`, `PlayerRespawnController`, `TutorialResultUI` |
| `InteractionPromptUI.cs` | 가까운 NPC가 있을 때 `F : 대화` 프롬프트를 표시합니다. | `Show`, `Hide`, `ResolveReferences` | `PlayerInteractionController` |
| `QuestLogUI.cs` | 활성 퀘스트 목록과 진행도/클리어 상태를 표시합니다. 컷씬 중에는 숨길 수 있습니다. | `Refresh`, `GetStatusText`, `SetSuppressed`, `QuestManager.QuestsChanged` 구독 | `QuestManager`, `QuestRuntimeState`, `BossMonsterSpawner` |
| `EquipmentWindowUI.cs` | `Tab` 장비창 열기/닫기, 인벤토리 슬롯 표시, 아이템 클릭 사용을 처리합니다. 슬롯별 남은 재사용 대기 시간과 사유별 사용 결과 문구를 표시하며, 컷씬/조작키 UI/결과 화면 중에는 열리지 않습니다. | `SetOpen`, `Refresh`, `CreateSlot`, `UseItem`, `GetResultMessage`, `UpdateCooldownLabels` | `InventoryManager`, `ItemManager`, `RuntimeUiFactory`, `GameInputState`, `DialogueUI` |
| `RuntimeUiFactory.cs` | 런타임에 반복 생성되는 UI 요소를 만드는 헬퍼입니다. | `DefaultFont`, `CreateText`, `CreateButton` | `EquipmentWindowUI`, `PlayerStatusHUD`, `TutorialControlsUI`, `TutorialResultUI` |
| `PlayerStatusHUD.cs` | 좌하단 플레이어 HP 슬라이더, `HP 현재 / 최대` 텍스트, 탄약 아이콘과 탄약 수를 갱신합니다. 컷씬 중에는 숨길 수 있습니다. | `ResolveReferences`, `EnsureRuntimeElements`, `UpdateHealth`, `UpdateBulletCount`, `SetSuppressed` | `Player`, `PlayerStatusPanel`, `PlayerHealthSlider`, `BulletCountText`, `RuntimeUiFactory` |
| `BossHealthUI.cs` | 플레이어가 보스룸에 있을 때 상단 중앙 보스 HP 슬라이더를 표시합니다. BigShot 보호 중에는 채움 색을 회색으로 바꾸고 잠금 아이콘을 표시합니다. | `ResolveReferences`, `UpdateShieldVisual`, `CreateLockIcon`, `BossMonster.PlayerInBossRoom`, `Slider.value` | `BossMonster`, `BossHealthPanel`, `BossHealthSlider` |
| `TutorialControlsUI.cs` | 조작키 이미지 모달(X 버튼)과 하단 중앙 ESC 안내 문구를 표시합니다. 열린 동안 `timeScale`을 0으로 만들고 입력/커서를 제어하며, 처음 닫을 때 `FirstClosed`를 발생시킵니다. | `Open`, `Close`, `Restore`, `FirstClosed`, `HasBeenClosedOnce`, `BuildHint`, `BuildModal` | `GameInputState`, `RuntimeUiFactory`, `NpcQuestMarker`, `TutorialResultUI` |
| `TutorialResultUI.cs` | 보스 처치 후 상관 통신과 결과 화면(소요 시간, 사망 횟수, 탐사 자격 획득)을 표시하고 확인 시 다음 씬으로 이동합니다. | `OnBossDefeated`, `ClearRoutine`, `Open`, `OnConfirm`, `nextSceneName` | `BossMonsterSpawner.BossDefeated`, `TutorialControlsUI`, `PlayerRespawnController`, `DialogueUI` |

## Editor

| Script | 기능 | 주요 내부 구성 | 연결 |
|---|---|---|---|
| `ItemDatabaseAssetBuilder.cs` | Unity 메뉴 `Tools/Game Data/Rebuild Item Database From CSV`로 `items.csv`를 읽어 `ItemDefinition`과 `ItemDatabase` 에셋을 생성/갱신합니다. `Cooldown` 열도 반영합니다. | `Rebuild`, `EnsureFolder`, `MakeSafeFileName`, `ParseFloat` | `DelimitedTextParser`, `ItemDefinition`, `ItemDatabase` |
| `UiSpriteImportPostprocessor.cs` | `Assets/4.Sprite/UI/` 폴더의 텍스처를 자동으로 Sprite(2D and UI) 단일 스프라이트로 임포트합니다. | `OnPreprocessTexture` | `PlayerStatusHUD`, `TutorialControlsUI` |

## 외부/샘플/Readme 스크립트

| Script | 위치 | 기능 | 비고 |
|---|---|---|---|
| `HS_CallBackParent.cs` | `Resources/Hovl Studio/...` | 파티클 종료 콜백에서 부모 복귀 또는 오브젝트 파괴를 처리합니다. | Hovl 이펙트 패키지용 |
| `HS_ProjectileMover.cs` | `Resources/Hovl Studio/...` | 이펙트 샘플 투사체 이동, 충돌 효과, 수명, 풀 재사용 대응을 처리합니다. | Hovl 이펙트 프리팹에 다수 연결 |
| `HS_DemoShooting.cs` | `Resources/Hovl Studio/.../For demo scenes` | Hovl 데모 씬에서 투사체 프리팹을 바꿔가며 발사하는 샘플 컨트롤러입니다. | 실제 게임 메인 흐름과 분리 |
| `Readme.cs` | `TutorialInfo/Scripts` | Unity 튜토리얼 Readme 에셋 데이터입니다. | 에디터 안내용 |
| `ReadmeEditor.cs` | `TutorialInfo/Scripts/Editor` | `Readme` 커스텀 인스펙터와 안내 레이아웃 자동 선택을 제공합니다. | 에디터 전용 |
| `ReadmeBE5.cs` | `Resources/QuarterView 3D Action BE5/...` | BE5 패키지 Readme 에셋 데이터입니다. | 패키지 안내용 |
| `ReadmeEditorBE5.cs` | `Resources/QuarterView 3D Action BE5/.../Editor` | `ReadmeBE5` 커스텀 인스펙터입니다. | 에디터 전용 |

## 빠른 참조

### NPC 퀘스트 수락부터 보상까지

1. `PlayerInteractionController`가 가까운 `NpcQuestGiver`를 찾습니다.
2. `F` 입력 시 `NpcQuestGiver.Interact()`가 실행됩니다. 대사에 `/`가 있으면 페이지 단위로 표시되며 F로 다음 페이지로 넘어갑니다.
3. 인사 대사의 마지막 페이지에서 F를 누르면 `QuestManager.AcceptQuest()`가 활성 퀘스트를 추가하고 수락 대사가 표시됩니다.
4. `Enemy.TakeDamage()`에서 적 사망 시 `QuestKillNotifier.NotifyEnemyKilled()`를 호출합니다.
5. `QuestManager.NotifyEnemyKilled()`가 `QuestRuntimeState.AddProgress()`를 호출합니다. 같은 이벤트를 `QuestMonsterSpawner`가 받아 웨이브 진행도 확인합니다.
6. 조건 달성 후 NPC에게 다시 말을 걸면 `QuestManager.TryCompleteQuest()`가 보상 아이템을 `InventoryManager`에 지급합니다.
7. 퀘스트는 활성 목록에서 제거되고 `QuestLogUI`가 갱신됩니다.

### 장비창 아이템 사용

1. `EquipmentWindowUI`가 `Tab` 입력으로 패널을 열고 `GameInputState`로 게임 입력을 막습니다.
2. `InventoryManager.Slots`를 읽어 슬롯 버튼을 생성하고, 열려 있는 동안 슬롯의 남은 재사용 대기 시간을 갱신합니다.
3. 슬롯 클릭 시 `InventoryManager.TryUseItem()`을 호출합니다.
4. 재사용 대기 시간, HP 가득 여부 등을 확인한 뒤 `ItemManager.TryGetItem()`으로 찾은 데이터의 `HealAmount`가 있으면 `Player.Heal()`을 호출합니다.
5. 사용 성공 시 수량을 줄이고 `Cooldown`만큼 대기 시간을 시작하며, `InventoryChanged` 이벤트로 UI를 갱신합니다.
6. `EquipmentWindowUI`가 결과 사유에 맞는 문구를 2초간 표시합니다.

### 데미지 이벤트

1. 플레이어 총알: `PlayerBullet.Hit()` -> `DamageSubject.BulletDamage.Notify()`.
2. 적/보스/미사일 수신: `Enemy.OnDamageNotified()` 또는 `MissileBoss.OnDamageNotified()`.
3. 적 공격/미사일: `EnemyKnifeHitbox`, `Missile`, `MissileBoss`, `BossMonster.DealTauntImpactDamage()` -> `DamageSubject.EnemyDamage.Notify()`.
4. 플레이어 수신: `Player.OnDamageNotified()` -> `TakeDamage()` -> 필요 시 `PlayerDamagedState` 또는 `PlayerDeadState`. 사망 시 `Player.Died`가 발생해 `PlayerRespawnController`가 재시작을 처리합니다.

### 씬에 직접 배치/연결해야 하는 항목

| 항목 | 설명 |
|---|---|
| `TutorialControlsUI` | 항상 활성인 오브젝트에 붙이고 `Controls Sprite`(`tutorial_controls.png`)를 연결합니다. 없으면 자동 생성되지만 이미지가 비어 있습니다. |
| `BossRoomGate` | `BossRoom` 아래 빈 오브젝트로 만들어 보스룸 입구에 맞춥니다. |
| `CheckpointZone` | 퀘스트 구역 입구(`QuestArea`)와 보스룸 입구 앞(`BossRoom`)에 각각 배치합니다. 재시작 위치가 `BossRoomGate`의 벽 영역과 겹치지 않게 합니다. |
| `QuestMonsterSpawner.Spawn Effect Prefab` | 2차 웨이브 투입 이펙트(선택). |
| `TutorialResultUI.Next Scene Name` | 비워 두면 현재 씬을 다시 시작합니다. 대상 씬은 Build Profiles의 Scene List에 있어야 합니다. |
