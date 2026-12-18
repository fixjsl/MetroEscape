using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 기획_코드_정합_가이드_20261207.md 7장 테스트 시나리오 중 씬·플레이 없이 확인할 수 있는 것
// - 수동으로만 확인: #3(무기방), #4·5(감지 게이지), #6(게이지 UI), #7·8(기습), #10·11(패링), #13(사망 드롭 교체), #17(화로 UI)

// 지운 코드가 남아 있지 않은지 (A단계)
public class RemovedCodeTests
{
    // 게임 어셈블리 전체에서 이름으로 타입을 찾음 (asmdef가 바뀌어도 찾도록)
    static Type FindGameType(string name) =>
        AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name.StartsWith("MetroEscape") && !a.GetName().Name.Contains("Tests"))
            .Select(a => a.GetType(name, false))
            .FirstOrDefault(t => t != null);

    [Test]
    public void A1_시작특성_메타진행_없음([Values("PerkBase", "MetaProgressManager", "PerkSelectUI")] string type)
    {
        Assert.IsNull(FindGameType(type), type + "가 남아 있음");
    }

    [Test]
    public void A2_목숨_Chance_없음()
    {
        Assert.IsNull(typeof(PlayerStatus).GetField("Chance"));
    }

    [Test]
    public void A2_게임오버_없음()
    {
        Assert.IsNull(typeof(GameManager).GetMethod("GameOver"));
        Assert.IsNull(FindGameType("GameOverUI"));
    }

    [Test]
    public void A3_무기카드_없음()
    {
        Assert.IsNull(FindGameType("SelectWeapon"));
    }

    [Test]
    public void A6_사이클_구조_없음([Values("BaseDepartureGate", "BaseReturnExit", "ZoneSelectUI", "IZoneSelectDialog", "ZoneEntry")] string type)
    {
        Assert.IsNull(FindGameType(type), type + "가 남아 있음");
    }

    // A6에서 CycleManager를 통째로 지우지 않았는지 — 사망 리셋은 유지
    [Test]
    public void A6_사망_리셋과_Blockade는_남음()
    {
        Assert.IsNotNull(typeof(CycleManager).GetMethod("ExecuteCycleReset"));
        Assert.IsNotNull(FindGameType("Blockade"));
    }

    [Test]
    public void A7_유니크_아이템_없음()
    {
        Assert.IsNull(typeof(LootTable).GetMethod("IsUniqueItem"));
    }
}

// #1: 지운 스크립트가 프리팹·씬에 Missing Script로 남지 않았는지
public class MissingScriptTests
{
    static int CountMissing(GameObject root) =>
        root.GetComponentsInChildren<Transform>(true)
            .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));

    [Test]
    public void 프리팹에_Missing_Script_없음()
    {
        var bad = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => { var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); return go != null && CountMissing(go) > 0; })
            .ToList();
        Assert.IsEmpty(bad, "Missing Script가 있는 프리팹:\n" + string.Join("\n", bad));
    }

    [Test]
    public void 빌드_씬에_Missing_Script_없음()
    {
        var bad = new System.Collections.Generic.List<string>();
        foreach (var s in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            bool wasOpen = SceneManager.GetSceneByPath(s.path).isLoaded;
            var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive);   // 열려 있던 씬은 그대로 둠
            int n = scene.GetRootGameObjects().Sum(CountMissing);
            if (n > 0) bad.Add($"{s.path} ({n}개)");
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
        Assert.IsEmpty(bad, "Missing Script가 있는 씬:\n" + string.Join("\n", bad));
    }
}

// #9: 그로기 시간은 적과 상관없이 고정 (B4)
public class GroggyTests
{
    // 몬스터 에셋의 stunTime을 같은 값으로 맞추는 방식 (나중에 const로 바꾸면 이 테스트도 바꾸기)
    [Test]
    public void B4_모든_몬스터의_그로기_시간이_같음()
    {
        var times = AssetDatabase.FindAssets("t:MonsterStatus")
            .Select(g => AssetDatabase.LoadAssetAtPath<MonsterStatus>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(m => m != null)
            .ToDictionary(m => m.name, m => m.stunTime);

        Assert.AreEqual(1, times.Values.Distinct().Count(),
            "그로기 시간이 다름: " + string.Join(", ", times.Select(kv => $"{kv.Key}={kv.Value}")));
    }
}

// #12: 사망하면 인벤토리에서 무작위 75%를 잃음 (B6)
public class DeathLossTests : ItemTestBase
{
    Inventory NewInventory()
    {
        status.maxSlots = 20;
        return new Inventory(status);
    }

    [SetUp] public void Seed() => UnityEngine.Random.InitState(1234);

    [Test]
    public void B6_75퍼센트를_잃음()
    {
        var water = NewItem(1, 0, 0.1f);
        var cloth = NewItem(2, 0, 0.1f);
        UseItems(water, cloth);
        var inv = NewInventory();
        inv.AddItem(water, 40);
        inv.AddItem(cloth, 60);

        inv.LoseOnDeath(0.75f);

        int left = inv.slots.Values.Sum();
        Assert.AreEqual(25, left);
    }

    [Test]
    public void B6_키_아이템은_안_잃음()
    {
        var key = NewItem(3, 0, 0.1f);
        key.itemType = ItemType.KeyItem;
        var water = NewItem(1, 0, 0.1f);
        UseItems(key, water);
        var inv = NewInventory();
        inv.AddItem(key, 2);
        inv.AddItem(water, 8);

        inv.LoseOnDeath(0.75f);

        Assert.AreEqual(2, inv.slots[3]);
        Assert.AreEqual(2, inv.slots[1]);               // 8 중 6 잃음
    }

    [Test]
    public void B6_퀵슬롯_아이템도_잃는_대상()
    {
        var bandage = NewItem(4, 0, 0.1f);
        UseItems(bandage);
        var inv = NewInventory();
        inv.AddItem(bandage, 4);
        inv.SetQuickSlot(0, 4);

        inv.LoseOnDeath(0.75f);

        Assert.AreEqual(1, inv.slots[4]);
    }

    // 잃은 목록을 돌려받아 사망 지점에 DeathDrop을 만들 수 있어야 함
    [Test]
    public void B6_잃은_아이템_목록을_돌려줌()
    {
        var water = NewItem(1, 0, 0.1f);
        UseItems(water);
        var inv = NewInventory();
        inv.AddItem(water, 20);

        var lost = inv.LoseOnDeath(0.75f);

        Assert.AreEqual(15, lost.Sum(l => l.count));
        Assert.AreSame(water, lost[0].item);
        Assert.AreEqual(5, inv.slots[1]);
    }
}

// #14: 배고픔·목마름은 60 아래부터 느리게 줄어듦 (B7)
public class HungerThirstTests
{
    [Test]
    public void B7_배고픔은_60_아래에서_느리게_줄어듦()
    {
        var s = new PlayerStatus { MaxStamina = 100, maxCarryWeight = 10f };
        s.Hungry = 100; float fast = s.HungerDecayRate;
        s.Hungry = 50;  float slow = s.HungerDecayRate;
        Assert.Greater(slow, 0f, "60 아래에서도 줄어들어야 함");
        Assert.Less(slow, fast);
    }

    [Test]
    public void B7_목마름은_60_아래에서_느리게_줄어듦()
    {
        var s = new PlayerStatus { MaxStamina = 100, maxCarryWeight = 10f };
        s.Water = 100; float fast = s.ThirstDecayRate;
        s.Water = 50;  float slow = s.ThirstDecayRate;
        Assert.Greater(slow, 0f, "60 아래에서도 줄어들어야 함");
        Assert.Less(slow, fast);
    }
}

// #15: 무게 한도를 넘어도 줍고, 대신 최대 스태미나가 줄어듦 (B8)
public class OverweightTests : ItemTestBase
{
    [Test]
    public void B8_무게를_넘어도_주워짐()
    {
        var rock = NewItem(2, 0, 30f);
        UseItems(rock);
        var inv = new Inventory(status);

        Assert.IsTrue(inv.AddItem(rock, 4));   // 120 / 한도 100
        Assert.AreEqual(120f, inv.currentWeight, 1e-3f);
    }

    [Test]
    public void B8_과적하면_최대_스태미나가_줄어듦()
    {
        status.MaxStamina = 100;
        status.Init();
        var rock = NewItem(2, 0, 30f);
        UseItems(rock);
        var inv = new Inventory(status);

        inv.AddItem(rock, 4);

        Assert.Less(status.curMaxStamina, status.MaxStamina);
        Assert.Less(status.SpeedMultiplier, 1f);
    }

    [Test]
    public void B8_짐을_내려놓으면_페널티가_풀림()
    {
        status.MaxStamina = 100;
        status.Init();
        var rock = NewItem(2, 0, 30f);
        UseItems(rock);
        var inv = new Inventory(status);
        inv.AddItem(rock, 4);

        inv.RemoveItem(rock, 1);                        // 90 / 한도 100

        Assert.AreEqual(status.MaxStamina, status.curMaxStamina);
        Assert.AreEqual(1f, status.SpeedMultiplier);
    }

    [Test]
    public void B8_과적_상한을_넘으면_못_넣음()
    {
        var rock = NewItem(2, 0, 30f);
        UseItems(rock);
        var inv = new Inventory(status);

        Assert.AreEqual(5, inv.AddUpTo(rock, 10));      // 한도 100 × 1.5 = 150 → 5개
    }
}

// #17: 화로 레시피와 제작대 레시피가 섞이지 않음 (B10)
public class CookingRecipeTests : ItemTestBase
{
    RecipeSO NewRecipe(ItemBase result, CraftStation station)
    {
        var r = ScriptableObject.CreateInstance<RecipeSO>();
        created.Add(r);
        r.result = result;
        r.station = station;
        return r;
    }

    [Test]
    public void B10_화로_레시피는_화로에서만_보임()
    {
        var bandage = NewItem(11, 10, 0.1f);
        bandage.itemType = ItemType.Consumable;
        var cooked = NewItem(21, 10, 0.1f);
        cooked.itemType = ItemType.Consumable;
        var craft = NewRecipe(bandage, CraftStation.Workbench);
        var cook = NewRecipe(cooked, CraftStation.Campfire);

        var db = ScriptableObject.CreateInstance<ItemDatabase>();
        created.Add(db);
        var so = new SerializedObject(db);
        var list = so.FindProperty("recipes");
        list.arraySize = 2;
        list.GetArrayElementAtIndex(0).objectReferenceValue = craft;
        list.GetArrayElementAtIndex(1).objectReferenceValue = cook;
        so.ApplyModifiedPropertiesWithoutUndo();

        CollectionAssert.AreEqual(new[] { craft }, db.RecipesFor(ItemType.Consumable).ToArray());
        CollectionAssert.AreEqual(new[] { cook }, db.RecipesAt(CraftStation.Campfire).ToArray());
    }
}

// #16: 키 배치 (B9, A4)
public class KeyBindingTests
{
    InputActionAsset actions;

    [SetUp]
    public void Load()
    {
        actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        Assert.IsNotNull(actions, "InputSystem_Actions.inputactions를 못 찾음");
    }

    static bool BoundTo(InputAction action, string path) =>
        action.bindings.Any(b => string.Equals(b.path, path, StringComparison.OrdinalIgnoreCase));

    [Test]
    public void B9_가방은_E()
    {
        var inventory = actions.FindAction("PlayerAction/Inventory", true);
        Assert.IsTrue(BoundTo(inventory, "<Keyboard>/e"));
    }

    [Test]
    public void B9_웅크리기는_C()
    {
        var crouch = actions.FindAction("PlayerAction/Crouch", true);
        Assert.IsTrue(BoundTo(crouch, "<Keyboard>/c"));
    }

    [Test]
    public void A4_재장전_없음()
    {
        Assert.IsNull(actions.FindAction("PlayerAction/Reload"));
    }
}

// 감지는 비출 때만 (2026-12-08 결정): 손전등(Spot Light) 범위 판정과 HP바 규칙
public class FlashlightSenseTests
{
    static readonly System.Reflection.MethodInfo Cone =
        typeof(MonsterDetection).GetMethod("IsInFlashlightCone",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

    GameObject lightGo;
    Light spot;

    [SetUp]
    public void Setup()
    {
        // 원점에서 +x를 비추는 손전등: 사거리 10, 콘 60도
        lightGo = new GameObject("TestFlashlight");
        lightGo.transform.rotation = Quaternion.LookRotation(Vector3.right);
        spot = lightGo.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.range = 10f;
        spot.spotAngle = 60f;
    }

    [TearDown]
    public void Teardown() => UnityEngine.Object.DestroyImmediate(lightGo);

    bool InCone(Vector3 p) => (bool)Cone.Invoke(null, new object[] { spot, p });

    [Test]
    public void 감지_판정은_MonsterDetection에_있음()
    {
        Assert.IsNotNull(Cone, "MonsterDetection.IsInFlashlightCone(Light, Vector3) 없음");
    }

    [Test]
    public void 감지_비추는_쪽의_적은_범위_안()
    {
        Assert.IsTrue(InCone(new Vector3(5, 1, 0)));
    }

    [Test]
    public void 감지_콘_바깥이나_뒤쪽은_범위_밖()
    {
        Assert.IsFalse(InCone(new Vector3(-5, 0, 0)), "뒤쪽");
        Assert.IsFalse(InCone(new Vector3(1, 3, 0)), "콘 각도 밖");
    }

    [Test]
    public void 감지_사거리_밖은_범위_밖()
    {
        Assert.IsFalse(InCone(new Vector3(11, 0, 0)));
    }

    [Test]
    public void 감지_손전등이_꺼지면_범위_밖()
    {
        spot.enabled = false;
        Assert.IsFalse(InCone(new Vector3(5, 0, 0)));
    }

    [Test]
    public void 감지_손전등_오브젝트가_꺼지면_범위_밖()
    {
        lightGo.SetActive(false);
        Assert.IsFalse(InCone(new Vector3(5, 0, 0)));
    }

    [Test]
    public void 감지_손전등이_없으면_범위_밖()
    {
        Assert.IsFalse((bool)Cone.Invoke(null, new object[] { null, new Vector3(5, 0, 0) }));
    }

    static Type FindType(string name) =>
        AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null);

    [Test]
    public void HP바_비추기_10초_규칙_없음()
    {
        // MonsterUI는 UI 어셈블리라 테스트에서 참조하지 않고 이름으로 찾음
        var ui = FindType("MonsterUI");
        Assert.IsNotNull(ui, "MonsterUI 없음");
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        Assert.IsNull(ui.GetMethod("IsInFlashlightCone", flags));
        Assert.IsNull(ui.GetField("_revealTimer", flags));
        Assert.IsNull(ui.GetField("REVEAL_DURATION", flags));
    }

    [Test]
    public void 화면_손전등_셰이더_방식_없음([Values("Flashlight", "MonsterFlashlightVisibility", "FlashlightRendererFeature", "ScreenPointLight", "ScreenPointLightManager")] string type)
    {
        Assert.IsNull(FindType(type), type + "가 남아 있음");
    }

    [Test]
    public void 화면_손전등_셰이더_파일_없음()
    {
        foreach (var name in new[] { "FlashlightPass", "FlashlightRevealSprite", "FlashlightFogDust" })
            Assert.IsEmpty(AssetDatabase.FindAssets(name + " t:Shader"), name + " 셰이더가 남아 있음");
    }
}

// 손전등 감지 진행도와 윤곽선 (2026-12-08 결정: 비추는 동안 2~3초에 걸쳐 차고, 다 차기 전에 빠지면 0)
public class SenseMeterTests
{
    const float Tick = 0.1f;          // MonsterDetection 간격
    const float SenseTime = 2.45f;    // 틱 경계를 피한 값 (0.1을 더할 때 부동소수 오차로 흔들리지 않게)
    const float Keep = 9.95f;         // 감지된 뒤 안 비춰도 유지되는 시간 (10초, 틱 경계를 피한 값)

    static SenseMeter LitFor(int ticks)
    {
        var s = new SenseMeter();
        for (int i = 0; i < ticks; i++) s.Tick(true, Tick, SenseTime, Keep);
        return s;
    }

    [Test]
    public void 감지_계속_비추면_senseTime에_완료()
    {
        Assert.IsFalse(LitFor(24).IsSensed, "2.4초에 이미 감지됨");
        Assert.IsTrue(LitFor(25).IsSensed, "2.5초에도 감지 안 됨");
    }

    [Test]
    public void 감지_진행도는_비춘_시간에_비례()
    {
        Assert.AreEqual(1.2f / SenseTime, LitFor(12).Progress, 1e-4f);
    }

    [Test]
    public void 감지_다_차기_전에_빛이_빠지면_0()
    {
        var s = LitFor(20);
        s.Tick(false, Tick, SenseTime, Keep);
        Assert.AreEqual(0f, s.Progress);
    }

    [Test]
    public void 감지_완료_뒤에는_빛이_빠져도_유지()
    {
        var s = LitFor(30);
        s.Tick(false, Tick, SenseTime, Keep);
        Assert.IsTrue(s.IsSensed);
    }

    [Test]
    public void 감지_완료_뒤_10초_안_비추면_풀림()
    {
        var s = LitFor(30);
        for (int i = 0; i < 99; i++) s.Tick(false, Tick, SenseTime, Keep);
        Assert.IsTrue(s.IsSensed, "9.9초에 이미 풀림");
        s.Tick(false, Tick, SenseTime, Keep);
        Assert.IsFalse(s.IsSensed, "10초가 지나도 안 풀림");
        Assert.AreEqual(0f, s.Progress);
    }

    [Test]
    public void 감지_완료_뒤_다시_비추면_10초가_처음부터()
    {
        var s = LitFor(30);
        for (int i = 0; i < 90; i++) s.Tick(false, Tick, SenseTime, Keep);
        s.Tick(true, Tick, SenseTime, Keep);
        for (int i = 0; i < 90; i++) s.Tick(false, Tick, SenseTime, Keep);
        Assert.IsTrue(s.IsSensed);
    }

    [Test]
    public void 감지_전투_중엔_안_비춰도_안_풀림()
    {
        var s = LitFor(30);
        for (int i = 0; i < 200; i++) s.Tick(false, Tick, SenseTime, Keep, hold: true);
        Assert.IsTrue(s.IsSensed, "전투 중인데 20초 뒤 풀림");
        for (int i = 0; i < 100; i++) s.Tick(false, Tick, SenseTime, Keep);
        Assert.IsFalse(s.IsSensed, "전투가 끝난 뒤 10초가 지나도 안 풀림");
    }

    [Test]
    public void 감지_몬스터_데이터에_senseKeepTime이_들어_있음()
    {
        foreach (var g in AssetDatabase.FindAssets("t:MonsterStatus"))
        {
            var st = AssetDatabase.LoadAssetAtPath<MonsterStatus>(AssetDatabase.GUIDToAssetPath(g));
            Assert.Greater(st.senseKeepTime, 0f, st.name + "의 senseKeepTime이 0");
        }
    }

    // 감지된 동안 몸 발광 (MonsterReveal)
    [Test]
    public void 감지_일반_몬스터_프리팹에_발광_연결됨()
    {
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Monster" }))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
            var m = go.GetComponent<MonsterStateMachine>();
            if (m == null || m is BossStateMachine) continue;
            var rv = go.GetComponent<MonsterReveal>();
            Assert.IsNotNull(rv, go.name + "에 MonsterReveal 없음");
            var body = new SerializedObject(rv).FindProperty("bodyRenderer").objectReferenceValue as Renderer;
            Assert.IsNotNull(body, go.name + ": 몸 렌더러 비어 있음");
            foreach (var mat in body.sharedMaterials)
                Assert.IsTrue(mat.IsKeywordEnabled("_EMISSION"), go.name + ": 몸 머티리얼 " + mat.name + "의 Emission이 꺼져 있음");
        }
    }

    [Test]
    public void 감지_리스폰하면_초기화()
    {
        var s = LitFor(30);
        s.Reset();
        Assert.IsFalse(s.IsSensed);
        Assert.AreEqual(0f, s.Progress);
    }

    [Test]
    public void 감지_senseTime이_0이어도_오류_없음()
    {
        var s = new SenseMeter();
        s.Tick(true, Tick, 0f, Keep);
        Assert.IsTrue(s.IsSensed);
    }

    [Test]
    public void 감지_몬스터_데이터에_senseTime이_들어_있음()
    {
        foreach (var g in AssetDatabase.FindAssets("t:MonsterStatus"))
        {
            var st = AssetDatabase.LoadAssetAtPath<MonsterStatus>(AssetDatabase.GUIDToAssetPath(g));
            Assert.Greater(st.senseTime, 0f, st.name + "의 senseTime이 0");
        }
    }

    [Test]
    public void 윤곽선_셰이더와_머티리얼_있음()
    {
        Assert.IsNotNull(Shader.Find("MetroEscape/MonsterOutline"), "MonsterOutline 셰이더 없음");
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MonsterOutline.mat");
        Assert.IsNotNull(mat, "MonsterOutline.mat 없음");
        Assert.AreEqual("MetroEscape/MonsterOutline", mat.shader.name);
    }

    // 몸 머티리얼이 깊이를 안 쓰는(Transparent) 경우에도 몸이 윤곽선을 덮도록, 윤곽선은 몸보다 먼저 그려야 함
    [Test]
    public void 윤곽선은_몬스터_몸보다_먼저_그림()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MonsterOutline.mat");
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Monster" }))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
            var outline = go.GetComponent<MonsterOutline>();
            if (outline == null) continue;
            var body = new SerializedObject(outline).FindProperty("bodyRenderer").objectReferenceValue as Renderer;
            foreach (var m in body.sharedMaterials)
                if (m.renderQueue > 2500)   // 불투명 몸은 깊이를 남기므로 순서 상관없음
                    Assert.Less(mat.renderQueue, m.renderQueue, go.name + ": 윤곽선이 몸(" + m.name + ")보다 늦게 그려짐");
        }
    }

    // 감지를 쓰는 몬스터(보스 제외)는 윤곽선이 연결돼 있어야 함
    [Test]
    public void 윤곽선_일반_몬스터_프리팹에_연결됨()
    {
        int checkedCount = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Monster" }))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
            var m = go.GetComponent<MonsterStateMachine>();
            if (m == null || m is BossStateMachine) continue;
            checkedCount++;

            var outline = go.GetComponent<MonsterOutline>();
            Assert.IsNotNull(outline, go.name + "에 MonsterOutline 없음");
            var so = new SerializedObject(outline);
            Assert.IsNotNull(so.FindProperty("outlineMaterial").objectReferenceValue, go.name + ": 윤곽선 머티리얼 비어 있음");
            var body = so.FindProperty("bodyRenderer").objectReferenceValue as Renderer;
            Assert.IsNotNull(body, go.name + ": 몸 렌더러 비어 있음");
            Assert.IsInstanceOf<SkinnedMeshRenderer>(body, go.name + ": 몸 렌더러가 스킨드 메시가 아님");
        }
        Assert.Greater(checkedCount, 0, "확인한 몬스터 프리팹이 없음");
    }
}

// 손전등 켜기·끄기 (2026-12-09: Point Light만 켜고 끄던 것을 헤드램프 Spot Light + 원뿔 + Point Light 함께로)
public class LightToggleTests
{
    GameObject root;
    Light spot;
    GameObject cone, point;
    PlayerEquipment equip;

    [SetUp]
    public void Setup()
    {
        root = new GameObject("TestPlayer");
        spot = new GameObject("Spot").AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.transform.SetParent(root.transform);
        cone = new GameObject("Cone");
        cone.transform.SetParent(root.transform);
        point = new GameObject("Point");
        point.transform.SetParent(root.transform);
        equip = new PlayerEquipment(null, null, null);
        equip.EquipLight(spot, cone, point);
    }

    [TearDown]
    public void Teardown() => UnityEngine.Object.DestroyImmediate(root);

    [Test]
    public void 손전등_끄면_Spot_원뿔_Point_모두_꺼짐()
    {
        equip.ToggleLight();
        Assert.IsFalse(equip.IsLightOn);
        Assert.IsFalse(spot.enabled, "Spot Light");
        Assert.IsFalse(cone.activeSelf, "원뿔");
        Assert.IsFalse(point.activeSelf, "Point Light");
    }

    [Test]
    public void 손전등_다시_켜면_모두_켜짐()
    {
        equip.ToggleLight();
        equip.ToggleLight();
        Assert.IsTrue(equip.IsLightOn);
        Assert.IsTrue(spot.enabled);
        Assert.IsTrue(cone.activeSelf);
        Assert.IsTrue(point.activeSelf);
    }

    [Test]
    public void 손전등_감지는_Spot_Light를_읽음()
    {
        Assert.AreSame(spot, equip.CurrentLight);
    }

    [Test]
    public void 손전등_함께_끌_것이_없어도_오류_없음()
    {
        var e = new PlayerEquipment(null, null, null);
        e.EquipLight(spot);
        Assert.DoesNotThrow(() => e.ToggleLight());
        Assert.IsFalse(spot.enabled);
    }
}

public class ExecutionFacingTests
{
    static readonly Vector3 Right = Vector3.right, Left = Vector3.left;

    [Test] public void 처형_오른쪽_볼때_오른쪽_적은_대상() => Assert.IsTrue(PlayerStateMachine.IsInFront(Vector3.zero, Right, new Vector3(10, 0, 0)));
    [Test] public void 처형_오른쪽_볼때_등뒤_적은_제외() => Assert.IsFalse(PlayerStateMachine.IsInFront(Vector3.zero, Right, new Vector3(-10, 0, 0)));
    [Test] public void 처형_왼쪽_볼때_왼쪽_적은_대상() => Assert.IsTrue(PlayerStateMachine.IsInFront(Vector3.zero, Left, new Vector3(-10, 0, 0)));
    [Test] public void 처형_왼쪽_볼때_등뒤_적은_제외() => Assert.IsFalse(PlayerStateMachine.IsInFront(Vector3.zero, Left, new Vector3(10, 0, 0)));
    [Test] public void 처형_높이_깊이는_무시() => Assert.IsTrue(PlayerStateMachine.IsInFront(Vector3.zero, Right, new Vector3(5, 20, -8)));
}

public class PlayerOutlineTests
{
    [Test]
    public void 플레이어_프리팹에_윤곽선_연결됨()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Idle.prefab");
        var po = go.GetComponent<PlayerOutline>();
        Assert.IsNotNull(po, "Idle 프리팹에 PlayerOutline 없음");
        var so = new SerializedObject(po);
        var mat = so.FindProperty("outlineMaterial").objectReferenceValue as Material;
        Assert.IsNotNull(mat, "윤곽선 머티리얼 비어 있음");
        Assert.IsNotNull(so.FindProperty("bodyRenderer").objectReferenceValue, "몸 렌더러 비어 있음");
        Assert.Greater(mat.GetFloat("_FillHeight"), 1000f, "플레이어 윤곽선은 처음부터 다 차 있어야 함");
        Assert.Greater(mat.GetColor("_OutlineColor").a, 0f, "윤곽선 색이 투명");
    }
}

public class SensedPassThroughTests
{
    [Test]
    public void 감지된_적_몸과_플레이어_몸_충돌_끄고_켬()
    {
        var a = new GameObject("monster").AddComponent<BoxCollider>();
        var b = new GameObject("player").AddComponent<BoxCollider>();
        try
        {
            MonsterStateMachine.IgnoreBodies(a, new Collider[] { b }, true);
            Assert.IsTrue(Physics.GetIgnoreCollision(a, b), "충돌이 안 꺼짐");
            MonsterStateMachine.IgnoreBodies(a, new Collider[] { b }, false);
            Assert.IsFalse(Physics.GetIgnoreCollision(a, b), "충돌이 다시 안 켜짐");
        }
        finally { UnityEngine.Object.DestroyImmediate(a.gameObject); UnityEngine.Object.DestroyImmediate(b.gameObject); }
    }

    [Test]
    public void 감지된_적이라도_트리거_판정은_그대로()
    {
        var a = new GameObject("monster").AddComponent<BoxCollider>();
        var t = new GameObject("hitbox").AddComponent<BoxCollider>();
        t.isTrigger = true;
        try
        {
            MonsterStateMachine.IgnoreBodies(a, new Collider[] { t, null }, true);
            Assert.IsFalse(Physics.GetIgnoreCollision(a, t), "공격 판정(트리거)까지 꺼짐");
        }
        finally { UnityEngine.Object.DestroyImmediate(a.gameObject); UnityEngine.Object.DestroyImmediate(t.gameObject); }
    }
}

public class PauseRuleTests
{
    // 기획: 게임 시간은 ESC 일시정지 때만 멈춤. 가방·상자·제작대·화로·지도 등 다른 창은 시간이 흐름
    [Test]
    public void 시간은_일시정지_메뉴만_멈춤()
    {
        var rig = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Core/GameplayRig.prefab");
        var panels = rig.GetComponentsInChildren<UIPanel>(true);
        Assert.IsNotEmpty(panels);
        // 테스트 어셈블리는 UI 어셈블리를 참조하지 않아서 타입 이름으로 구분
        static bool IsPause(UIPanel p) => p.GetType().Name == "PauseMenuUI";
        Assert.IsTrue(panels.Any(IsPause), "GameplayRig에 일시정지 메뉴가 없음");
        foreach (var p in panels)
        {
            bool pauses = new SerializedObject(p).FindProperty("pausesTime").boolValue;
            Assert.AreEqual(IsPause(p), pauses, p.name + (pauses ? "이 시간을 멈춤" : "(일시정지)이 시간을 안 멈춤"));
        }
    }
}

public class CryTests
{
    // 기획: 감지 게이지가 cryThreshold를 넘으면 한 번만 울고, 리스폰 전까지 다시 안 욺
    [Test]
    public void 게이지가_기준을_넘으면_한_번만_욺()
    {
        var go = new GameObject("monster");
        var m = go.AddComponent<MonsterStateMachine>();
        var st = ScriptableObject.CreateInstance<MonsterStatus>();
        try
        {
            m.status = st;
            st.cryThreshold = 50f;
            int cries = 0;
            m.Cry += () => cries++;

            st.detection_gauge = 50f;
            m.RaiseCried();
            Assert.AreEqual(0, cries, "기준과 같을 때 울면 안 됨");

            st.detection_gauge = 100f;   // 충돌·스턴처럼 한 번에 100이 돼도 잡힘
            m.RaiseCried();
            m.RaiseCried();
            Assert.AreEqual(1, cries, "한 번만 울어야 함");

            m.hasCried = false;          // CycleRespawn에서 되돌림
            m.RaiseCried();
            Assert.AreEqual(2, cries, "리스폰 뒤엔 다시 울어야 함");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(st); }
    }

    [TestCase("Assets/Prefabs/Monster/_mWolf_AllAnimation.prefab")]
    [TestCase("Assets/Prefabs/Monster/_mBear_AnimationFrame.prefab")]
    public void 몬스터_프리팹에_울음_스피커가_있음(string path)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var a = go.GetComponent<AudioSource>();
        Assert.IsNotNull(a, "AudioSource 없음");
        Assert.IsFalse(a.playOnAwake, "Play On Awake가 켜져 있으면 스폰마다 욺");
        Assert.AreEqual(1f, a.spatialBlend, "거리 감쇠(3D)가 아님");
        Assert.IsNotNull(a.outputAudioMixerGroup, "믹서(SE)에 안 연결됨");
    }
}

public class EyeGlowTests
{
    // 기획: 눈빛은 발각 전에만 주기적으로 빛남. 발각(게이지 100)되면 꺼짐
    [Test]
    public void 눈빛은_발각_전에만_켜짐()
    {
        var go = new GameObject("monster");
        var m = go.AddComponent<MonsterStateMachine>();
        var st = ScriptableObject.CreateInstance<MonsterStatus>();
        try
        {
            m.status = st;
            st.detection_gauge = 99f;
            Assert.IsTrue(MonsterEyeGlow.ShouldGlow(m), "발각 전인데 안 켜짐");
            st.detection_gauge = MonsterStateMachine.MaxDetectionGauge;
            Assert.IsFalse(MonsterEyeGlow.ShouldGlow(m), "발각됐는데 켜져 있음");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(st); }
    }

    [Test]
    public void 늑대_프리팹에_눈빛_연결됨()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monster/_mWolf_AllAnimation.prefab");
        var eg = go.GetComponent<MonsterEyeGlow>();
        Assert.IsNotNull(eg, "MonsterEyeGlow 없음");
        var ps = new SerializedObject(eg).FindProperty("glow").objectReferenceValue as ParticleSystem;
        Assert.IsNotNull(ps, "눈빛 파티클 연결 안 됨");
        Assert.IsFalse(ps.main.playOnAwake, "Play On Awake가 켜져 있으면 발각 상태에서도 처음에 빛남");
        Assert.IsTrue(ps.main.loop, "주기적으로 빛나려면 Loop가 켜져 있어야 함");
        var mat = ps.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        Assert.IsNotNull(mat, "머티리얼 없음");
        Assert.Greater(mat.renderQueue, 3000, "늑대 몸(3000)보다 먼저 그리면 가려짐");
    }

    // 기습당하면 발각(게이지 100). 안 그러면 전투 중에도 기습 가능·몸 통과·눈빛이 남음
    [Test]
    public void 기습당하면_발각됨()
    {
        var src = System.IO.File.ReadAllText("Assets/Script/Monster/MonsterStateMachine.cs");
        int i = src.IndexOf("public virtual void OnExeHit");
        Assert.GreaterOrEqual(i, 0, "OnExeHit 없음");
        var body = src.Substring(i, src.IndexOf('}', i) - i);
        StringAssert.Contains("OnAggro()", body, "OnExeHit에서 게이지를 100으로 안 올림");
    }
}

public class CampfireBurnTests
{
    const float GameMinute = 2.5f;   // GameClock: 게임 1분 = 실제 2.5초

    [Test]
    public void 게임_시계_분_합계()
    {
        var c = new GameClock();
        c.Set(2, 3, 4);
        Assert.AreEqual((24 + 3) * 60 + 4, c.TotalMinutes);
    }

    // 기획: 화로는 게임 시간 3시간 뒤 꺼짐
    [Test]
    public void 화로는_게임_시간_3시간_뒤_꺼짐()
    {
        var go = new GameObject("campfire");
        var fire = go.AddComponent<Campfire>();
        var clock = new GameClock();
        try
        {
            clock.Restart();
            clock.Set(1, 23, 30);                      // 자정을 넘어가도 맞는지
            int changed = 0;
            fire.Changed += () => changed++;
            fire.StartBurnTimer(clock);

            for (int i = 0; i < 179; i++) clock.Tick(GameMinute);
            Assert.AreEqual(0, changed, "3시간 전에 꺼짐");

            clock.Tick(GameMinute);
            Assert.AreEqual(1, changed, "3시간이 지났는데 안 꺼짐");

            for (int i = 0; i < 10; i++) clock.Tick(GameMinute);
            Assert.AreEqual(1, changed, "꺼진 뒤에도 또 꺼짐 처리됨 (시계 구독이 안 풀림)");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    [Test]
    public void 시계가_멈추면_화로도_안_꺼짐()
    {
        var go = new GameObject("campfire");
        var fire = go.AddComponent<Campfire>();
        var clock = new GameClock();
        try
        {
            clock.Restart();
            int changed = 0;
            fire.Changed += () => changed++;
            fire.StartBurnTimer(clock);
            clock.Stop();
            for (int i = 0; i < 300; i++) clock.Tick(GameMinute);
            Assert.AreEqual(0, changed, "시계가 멈췄는데 꺼짐");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
}

public class KnockbackTests
{
    // 경직 시간 동안 실제 물리 단계처럼 속도를 더해 밀린 거리를 구함
    static float PushDistance(float knockback, float mass, float duration)
    {
        float v0 = MonsterStates.Hit.KnockbackStartSpeed(knockback, mass);
        float dt = 0.02f, t = 0f, d = 0f;
        while (t < duration) { t += dt; d += MonsterStates.Hit.KnockbackSpeed(v0, t, duration) * dt; }
        return d;
    }

    [Test]
    public void 무거운_적일수록_덜_밀림()
    {
        Assert.Greater(PushDistance(600f, 40f, 0.6f), PushDistance(600f, 300f, 0.6f));
    }

    // 살짝 밀리는 연출: 처음에 대부분 밀리고, 경직이 끝날 때 멈춤
    [Test]
    public void 처음에_확_밀리고_경직_끝에_멈춤()
    {
        float v0 = 10f, dur = 1f;
        Assert.AreEqual(v0, MonsterStates.Hit.KnockbackSpeed(v0, 0f, dur), 1e-4f);
        Assert.AreEqual(0f, MonsterStates.Hit.KnockbackSpeed(v0, dur, dur), 1e-4f, "경직이 끝났는데 아직 밀림");
        Assert.AreEqual(0f, MonsterStates.Hit.KnockbackSpeed(v0, dur * 2f, dur), 1e-4f, "경직 뒤에 반대로 밀림");
        Assert.Less(MonsterStates.Hit.KnockbackSpeed(v0, dur * 0.5f, dur), v0 * 0.5f, "일정하게 줄면 미끄러지는 느낌");
    }

    // 기획: 늑대가 밀리는 정도는 중식도 < 도끼 < 창 < 망치
    [Test]
    public void 무기별_밀리는_정도_순서()
    {
        var wolf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monster/_mWolf_AllAnimation.prefab");
        float mass = wolf.GetComponent<Rigidbody>().mass;
        float Dist(string name)
        {
            var w = AssetDatabase.LoadAssetAtPath<WeaponStatus>("Assets/Data/Weapon/WeaponStatus_" + name + ".asset");
            Assert.Greater(w.knockback, 0f, name + " knockback 값 없음");
            return PushDistance(w.knockback, mass, w.stunStrength);
        }
        float machete = Dist("Machete"), axe = Dist("Axe"), spear = Dist("Spear"), hammer = Dist("Hammer");
        Assert.Less(machete, axe, "중식도 < 도끼");
        Assert.Less(axe, spear, "도끼 < 창");
        Assert.Less(spear, hammer, "창 < 망치");
    }
}

public class HeadlampPrefabTests
{
    // 손전등은 플레이어 프리팹에 하나만. 씬·리그에서 따로 붙이면 FindHeadlamp가 엉뚱한 라이트를 잡음
    [TestCase("Assets/Prefabs/Idle.prefab")]
    [TestCase("Assets/Prefabs/Core/GameplayRig.prefab")]
    public void 플레이어_손전등은_하나만_연결됨(string path)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var p = go.GetComponentInChildren<PlayerStateMachine>(true);
        var spots = p.GetComponentsInChildren<Light>(true).Where(l => l.type == LightType.Spot).ToArray();
        Assert.AreEqual(1, spots.Length, "Spot Light가 하나가 아님");
        var so = new SerializedObject(p);
        Assert.AreSame(spots[0], so.FindProperty("headlamp").objectReferenceValue, "headlamp가 손전등에 연결 안 됨");
        var parts = so.FindProperty("headlampParts");
        for (int i = 0; i < parts.arraySize; i++)
            Assert.IsNotNull(parts.GetArrayElementAtIndex(i).objectReferenceValue, "headlampParts " + i + "번 비어 있음");
    }

    // 빛 원뿔은 ProBuilder 메시. 프리팹엔 메시 연결 대신 꼭짓점·면 데이터가 저장되고, Awake에서 메시를 다시 만듦
    [Test]
    public void 손전등_빛_원뿔_데이터가_프리팹에_있음()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Idle.prefab");
        // 손전등 위치(부모)는 바뀔 수 있으니 이름으로 찾음
        var pivot = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "HeadlampPivot");
        Assert.IsNotNull(pivot, "HeadlampPivot 없음");
        var cone = pivot.Find("Cone");
        Assert.IsNotNull(cone, "HeadlampPivot/Cone 없음");
        var pb = cone.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "ProBuilderMesh");
        Assert.IsNotNull(pb, "빛 원뿔에 ProBuilderMesh 없음");
        var so = new SerializedObject(pb);
        Assert.Greater(so.FindProperty("m_Positions").arraySize, 0, "빛 원뿔 꼭짓점 데이터 없음");
        Assert.Greater(so.FindProperty("m_Faces").arraySize, 0, "빛 원뿔 면 데이터 없음");
    }
}

// 무기 2칸: 줍기·가방에서 장착·휠 교체
public class WeaponSlotTests : ItemTestBase
{
    Inventory bag;
    PlayerEquipment equip;
    readonly System.Collections.Generic.List<GameObject> objs = new();

    [SetUp]
    public void MakeEquip()
    {
        bag = new Inventory(status);
        equip = new PlayerEquipment(null, null, null, bag);
    }

    [TearDown]
    public void DestroyWeapons()
    {
        foreach (var o in objs) if (o != null) UnityEngine.Object.DestroyImmediate(o);
        objs.Clear();
    }

    WeaponItem NewWeaponItem(int code, float weight)
    {
        var item = ScriptableObject.CreateInstance<WeaponItem>();
        item.name = "weapon" + code; item.itemcode = code; item.itemType = ItemType.Weapon;
        item.maxamount = 1; item.weight = weight;
        created.Add(item);
        var prefab = NewWeapon(item);
        prefab.gameObject.SetActive(false);
        item.weaponPrefab = prefab;
        return item;
    }

    Weapon NewWeapon(ItemBase info)
    {
        var go = new GameObject("w" + info.itemcode);
        objs.Add(go);
        var w = go.AddComponent<Weapon>();
        var so = new SerializedObject(w);
        so.FindProperty("_iteminfo").objectReferenceValue = info;
        so.ApplyModifiedPropertiesWithoutUndo();
        return w;
    }

    [Test]
    public void 빈_칸부터_채우고_주운_무기를_듦()
    {
        var a = NewWeaponItem(1, 3); var b = NewWeaponItem(2, 4); UseItems(a, b);
        var wa = NewWeapon(a); var wb = NewWeapon(b);
        Assert.IsTrue(equip.EquipWeapon(wa));
        Assert.IsTrue(equip.EquipWeapon(wb));
        Assert.AreSame(wa, equip.GetWeapon(0));
        Assert.AreSame(wb, equip.GetWeapon(1));
        Assert.AreSame(wb, equip.CurrentWeapon, "방금 주운 무기를 듦");
        Assert.IsFalse(wa.gameObject.activeSelf, "안 든 무기는 숨김");
    }

    [Test]
    public void 두_칸이_차면_손에_든_무기는_가방으로()
    {
        var a = NewWeaponItem(1, 3); var b = NewWeaponItem(2, 4); var c = NewWeaponItem(3, 5); UseItems(a, b, c);
        equip.EquipWeapon(NewWeapon(a));
        equip.EquipWeapon(NewWeapon(b));
        var wc = NewWeapon(c);
        Assert.IsTrue(equip.EquipWeapon(wc));
        Assert.AreSame(wc, equip.CurrentWeapon);
        Assert.IsTrue(bag.slots.ContainsKey(2), "손에 들던 무기(2)가 가방에");
        Assert.AreEqual(4f, bag.currentWeight, 0.001f);
    }

    [Test]
    public void 가방이_꽉_차면_세_번째_무기를_줍지_않음()
    {
        var a = NewWeaponItem(1, 3); var b = NewWeaponItem(2, 4); var c = NewWeaponItem(3, 5); UseItems(a, b, c);
        status.maxSlots = 0;
        var wa = NewWeapon(a); var wb = NewWeapon(b);
        equip.EquipWeapon(wa); equip.EquipWeapon(wb);
        Assert.IsFalse(equip.EquipWeapon(NewWeapon(c)));
        Assert.AreSame(wa, equip.GetWeapon(0));
        Assert.AreSame(wb, equip.GetWeapon(1));
    }

    [Test]
    public void 가방에서_장착하면_그_칸_무기는_가방으로()
    {
        var a = NewWeaponItem(1, 3); var b = NewWeaponItem(2, 4); UseItems(a, b);
        equip.EquipWeapon(NewWeapon(a));
        bag.AddItem(b);
        Assert.IsTrue(equip.EquipFromBag(b, 0));
        Assert.AreSame(b, equip.GetWeapon(0).iteminfo);
        Assert.AreSame(equip.GetWeapon(0), equip.CurrentWeapon, "손에 든 칸에 장착하면 바로 바뀜");
        Assert.IsTrue(bag.slots.ContainsKey(1), "원래 무기(1)는 가방에");
        Assert.IsFalse(bag.slots.ContainsKey(2), "장착한 무기(2)는 가방에서 빠짐");
    }

    [Test]
    public void 가방에서_빈_2번_칸에_장착하면_손에는_그대로()
    {
        var a = NewWeaponItem(1, 3); var b = NewWeaponItem(2, 4); UseItems(a, b);
        var wa = NewWeapon(a);
        equip.EquipWeapon(wa);
        bag.AddItem(b);
        Assert.IsTrue(equip.EquipFromBag(b, 1));
        Assert.AreSame(wa, equip.CurrentWeapon);
        Assert.IsTrue(equip.CanSwitchWeapon);
    }

    [Test]
    public void 가방에_못_돌려놓으면_장착을_되돌림()
    {
        var a = NewWeaponItem(1, 3); var b = NewWeaponItem(2, 4); var other = NewItem(5, 1, 1f); UseItems(a, b, other);
        status.maxSlots = 1;
        var wa = NewWeapon(a);
        equip.EquipWeapon(wa);
        bag.AddItem(other);          // 칸 1개를 다른 아이템이 차지
        bag.RestoreItem(b);          // b는 검사 없이 넣어 둠 → b를 빼도 a가 들어갈 칸이 없음
        Assert.IsFalse(equip.EquipFromBag(b, 0));
        Assert.AreSame(wa, equip.CurrentWeapon);
        Assert.IsTrue(bag.slots.ContainsKey(2), "꺼내려던 무기는 가방에 그대로");
    }

    [Test]
    public void 다른_칸에_무기가_있을_때만_교체()
    {
        var a = NewWeaponItem(1, 3); var b = NewWeaponItem(2, 4); UseItems(a, b);
        var wa = NewWeapon(a); var wb = NewWeapon(b);
        equip.EquipWeapon(wa);
        Assert.IsFalse(equip.CanSwitchWeapon, "무기 하나면 교체 없음");
        equip.EquipWeapon(wb);
        equip.SwitchWeapon();
        Assert.AreSame(wa, equip.CurrentWeapon);
        Assert.IsTrue(wa.gameObject.activeSelf);
        Assert.IsFalse(wb.gameObject.activeSelf);
        equip.SwitchWeapon();
        Assert.AreSame(wb, equip.CurrentWeapon);
    }

    [Test]
    public void 교체_중에_굴린_휠은_무시()
    {
        Assert.IsTrue(PlayerStateMachine.ShouldBufferWeaponSwap(canSwitch: true, isSwapping: false));
        Assert.IsFalse(PlayerStateMachine.ShouldBufferWeaponSwap(canSwitch: true, isSwapping: true), "교체 중 휠이 남으면 끝나자마자 원래 무기로 돌아감");
        Assert.IsFalse(PlayerStateMachine.ShouldBufferWeaponSwap(canSwitch: false, isSwapping: false), "무기 하나면 교체 없음");
    }

    [Test]
    public void 교체는_1초()
    {
        Assert.IsFalse(PlayerStates.WeaponSwap.IsDone(0.99f));
        Assert.IsTrue(PlayerStates.WeaponSwap.IsDone(1f));
    }

    [Test]
    public void 무게_0인_아이템도_가방에_들어감()
    {
        var free = NewItem(9, 0, 0f); UseItems(free);
        Assert.IsTrue(bag.AddItem(free));
    }

    [TestCase("Assets/Prefabs/Weapon/WeaponMachete.prefab")]
    [TestCase("Assets/Prefabs/Weapon/Weapon_Axe.prefab")]
    [TestCase("Assets/Prefabs/Weapon/Weapon_Spear.prefab")]
    [TestCase("Assets/Prefabs/Weapon/WeaponHammer.prefab")]
    public void 무기_아이템과_프리팹이_서로_연결됨(string path)
    {
        var weapon = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Weapon>();
        var item = weapon.iteminfo as WeaponItem;
        Assert.IsNotNull(item, "무기 프리팹의 아이템이 WeaponItem이 아님");
        Assert.AreSame(weapon, item.weaponPrefab, "아이템이 이 프리팹을 가리키지 않음");
        Assert.That(item.weight, Is.InRange(3f, 5f));
    }

    [Test]
    public void 시작할_때_가방에_도끼()
    {
        var flow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Core/GameplayRig.prefab").GetComponentInChildren<GameStartFlow>(true);
        var bagWeapon = new SerializedObject(flow).FindProperty("startBagWeapon").objectReferenceValue;
        Assert.AreEqual("WeaponAxe", bagWeapon != null ? bagWeapon.name : null);
    }
}

// 출혈: 초당 데미지, 다시 걸려도 시간 그대로, 중첩 없음. 수치·확률은 지금 0 (움찔·이펙트는 나중에)
public class BleedTests
{
    class Dummy : IEffectTarget, IDamageable
    {
        public StatModifierSet Modifiers { get; } = new();
        public float hp = 100f;
        public void Heal(float amount) => hp += amount;
        public void TakeDamage(float amount) => hp -= amount;
    }

    [Test]
    public void 출혈은_초당_데미지()
    {
        var target = new Dummy();
        var runner = new EffectRunner(target);
        runner.Apply(new BleedEffect { duration = 5f, damagePerSecond = 2f }, this);
        runner.Tick(1f);
        Assert.AreEqual(98f, target.hp, 0.001f);
    }

    [Test]
    public void 시간이_다_되면_출혈이_끝남()
    {
        var target = new Dummy();
        var runner = new EffectRunner(target);
        runner.Apply(new BleedEffect { duration = 2f, damagePerSecond = 1f }, this);
        runner.Tick(1f); runner.Tick(1f);
        Assert.AreEqual(0, runner.ActiveEffects.Count);
        runner.Tick(1f);
        Assert.AreEqual(98f, target.hp, 0.001f, "끝난 뒤엔 데미지 없음");
    }

    [Test]
    public void 다시_걸려도_남은_시간_그대로()
    {
        var runner = new EffectRunner(new Dummy());
        var bleed = new BleedEffect { duration = 5f };
        runner.Apply(bleed, this);
        runner.Tick(3f);
        runner.Apply(bleed, this);
        Assert.AreEqual(2f, runner.ActiveEffects[0].remaining, 0.001f);
    }

    [Test]
    public void 다른_무기에서_걸려도_출혈은_하나()
    {
        var runner = new EffectRunner(new Dummy());
        runner.Apply(BleedEffect.Shared, "중식도");
        runner.Apply(BleedEffect.Shared, "창");
        Assert.AreEqual(1, runner.ActiveEffects.Count);
    }

    [Test]
    public void 공용_출혈은_무한_지속이_아님()
    {
        Assert.IsFalse(BleedEffect.Shared.IsInfinite, "duration 0이면 영원히 안 끝남");
    }

    [Test]
    public void 확률_판정()
    {
        Assert.IsFalse(BleedEffect.Roll(0f, 0f), "0%면 안 걸림");
        Assert.IsTrue(BleedEffect.Roll(15f, 0.1f));
        Assert.IsFalse(BleedEffect.Roll(15f, 0.2f));
    }

    [Test]
    public void 패링_회피_중엔_안_걸리고_방어는_걸림()
    {
        // 생성자 없이 만듦 (타입만 보면 됨. 생성자는 플레이어가 필요)
        PlayerState Get<T>() where T : PlayerState => (PlayerState)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(T));
        Assert.IsTrue(MonsterWeapon.CanBleedPlayer(Get<PlayerStates.Guard>()));
        Assert.IsTrue(MonsterWeapon.CanBleedPlayer(Get<PlayerStates.Idle>()));
        Assert.IsFalse(MonsterWeapon.CanBleedPlayer(Get<PlayerStates.Parry>()));
        Assert.IsFalse(MonsterWeapon.CanBleedPlayer(Get<PlayerStates.Dodge>()));
    }

    [Test]
    public void 몬스터도_출혈을_받을_수_있음()
    {
        Assert.IsTrue(typeof(IEffectTarget).IsAssignableFrom(typeof(MonsterStateMachine)));
        Assert.IsTrue(typeof(IDamageable).IsAssignableFrom(typeof(MonsterStateMachine)));
    }
}

// 버퍼 입력 → 진입 상태: 상태마다 BufferKey로 자기 입력을 알림 (PlayerStateMachine.stateInit이 자동 등록)
public class BufferTargetTests
{
    static System.Collections.Generic.List<PlayerState> AllStates()
        => typeof(PlayerState).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(PlayerState)) && !t.IsAbstract)
            .Select(t => (PlayerState)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t))   // 생성자 없이 (키만 봄)
            .ToList();

    [TestCase(StateType.Attack, typeof(PlayerStates.Attack))]
    [TestCase(StateType.Parry, typeof(PlayerStates.Parry))]
    [TestCase(StateType.Dodge, typeof(PlayerStates.Dodge))]
    [TestCase(StateType.interact, typeof(PlayerStates.Interact))]
    [TestCase(StateType.WeaponSwap, typeof(PlayerStates.WeaponSwap))]
    public void 버퍼_입력마다_받는_상태가_하나(StateType key, Type expected)
    {
        var owners = AllStates().Where(s => s.BufferKey == key).ToList();
        Assert.AreEqual(1, owners.Count, $"{key}를 받는 상태 수");
        Assert.AreEqual(expected, owners[0].GetType());
    }

    [Test]
    public void 같은_버퍼_키를_가진_상태가_둘이_아님()
    {
        var dup = AllStates().Where(s => s.BufferKey != StateType.None)
            .GroupBy(s => s.BufferKey).Where(g => g.Count() > 1).Select(g => g.Key.ToString()).ToList();
        Assert.IsEmpty(dup, "중복: " + string.Join(", ", dup));
    }
}

// 아이템 무게는 kg. g으로 넣으면(예: 500) 한 개만 주워도 들고 다닐 무게(80)를 넘음
public class ItemWeightUnitTests
{
    [Test]
    public void 아이템_무게는_kg_단위()
    {
        var wrong = AssetDatabase.FindAssets("t:ItemBase")
            .Select(g => AssetDatabase.LoadAssetAtPath<ItemBase>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(i => i != null && (i.weight < 0f || i.weight > 20f))
            .Select(i => $"{i.name}={i.weight}").ToList();
        Assert.IsEmpty(wrong, "g 단위로 보이는 무게: " + string.Join(", ", wrong));
    }
}

// 전투 수치 단위 (2026-12-14 결정): 플레이어 HP 100, 늑대 HP 60·공격 25, 곰 HP 500·공격 40, 무기 공격 25~40 (등급 하·중·상·최상)
public class CombatScaleTests
{
    static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);

    [TestCase("Assets/Data/Monster/Wolf.asset", 60f, 25f)]
    [TestCase("Assets/Data/Monster/Bear.asset", 500f, 40f)]
    public void 적_HP와_공격력(string path, float hp, float atk)
    {
        var s = Load<MonsterStatus>(path);
        Assert.AreEqual(hp, s.Maxhp);
        Assert.AreEqual(atk, s.atk);
    }

    [Test]
    public void 무기_공격력은_25에서_40_등급_순서대로()
    {
        float Atk(string n) => Load<WeaponStatus>($"Assets/Data/Weapon/WeaponStatus_{n}.asset").attack;
        Assert.AreEqual(25f, Atk("Machete"));   // 하
        Assert.AreEqual(30f, Atk("Spear"));     // 중
        Assert.AreEqual(35f, Atk("Axe"));       // 상
        Assert.AreEqual(40f, Atk("Hammer"));    // 최상
    }

    // 처형 데미지 = 공격력 × 처형 배율. 중식도는 기습 특화라 배율이 제일 높음 (늑대를 처형 한 번에 잡음)
    [TestCase("Machete", 3f)]
    [TestCase("Hammer", 2.5f)]
    [TestCase("Spear", 2f)]
    [TestCase("Axe", 2f)]
    public void 무기별_처형_배율(string n, float m)
    {
        Assert.AreEqual(m, Load<WeaponStatus>($"Assets/Data/Weapon/WeaponStatus_{n}.asset").execution_m);
    }

    [TestCase("Machete")]
    [TestCase("Hammer")]
    [TestCase("Spear")]
    [TestCase("Axe")]
    public void 모든_무기는_늑대를_처형_한번에_잡음(string n)
    {
        var w = Load<WeaponStatus>($"Assets/Data/Weapon/WeaponStatus_{n}.asset");
        Assert.GreaterOrEqual(w.attack * w.execution_m, Load<MonsterStatus>("Assets/Data/Monster/Wolf.asset").Maxhp);
    }

    [Test]
    public void 게임플레이_플레이어_HP는_100()
    {
        var rig = Load<GameObject>("Assets/Prefabs/Core/GameplayRig.prefab");
        var player = rig.GetComponentInChildren<PlayerStateMachine>(true);
        Assert.AreEqual(100, player.status.Maxhp);
    }
}

// 방어구 4부위: 방어력(고정값)·데미지 감소(비율), 내구도, 갈림길 한쪽만, 재료로 업그레이드·수리
public class ArmorTests : ItemTestBase
{
    Inventory bag;
    ItemBase iron;

    [SetUp]
    public void MakeBag()
    {
        iron = NewItem(900, 99, 0.1f);
        UseItems(iron);
        bag = new Inventory(status);
    }

    static ArmorNode Node(float defense, params (ArmorEffect e, float v)[] effects)
    {
        var n = new ArmorNode { defense = defense };
        foreach (var (e, v) in effects) n.effects.Add(new ArmorEffectValue { effect = e, value = v });
        return n;
    }

    ArmorPartTree Tree(ArmorPart part, float maxDur = 0f, float loss = 0f, int cost = 0)
    {
        var t = ScriptableObject.CreateInstance<ArmorPartTree>();
        created.Add(t);
        t.part = part; t.maxDurability = maxDur; t.durabilityLossPerHit = loss;
        t.start = Node(1f);
        t.branchA = Node(2f, (ArmorEffect.DamageReduction, 0.5f), (ArmorEffect.MoveSpeed, -0.2f));
        t.branchB = Node(2f, (ArmorEffect.MoveSpeed, 0.2f));
        t.final = Node(3f);
        if (cost > 0)
            foreach (var n in new[] { t.branchA, t.branchB, t.final })
                n.cost.Add(new RecipeSO.Ingredient { item = iron, amount = cost });
        t.repairCost.Add(new RecipeSO.Ingredient { item = iron, amount = 1 });
        return t;
    }

    [Test]
    public void 방어력은_빼고_데미지_감소는_비율_최소_1()
    {
        Assert.AreEqual(15f, PlayerArmor.Reduce(25f, 5f, 0.25f), 1e-4f);   // (25 − 5) × 0.75
        Assert.AreEqual(1f, PlayerArmor.Reduce(25f, 100f, 0f), 1e-4f);     // 방어력이 더 커도 최소 1
        Assert.AreEqual(0.5f, PlayerArmor.Reduce(0.5f, 3f, 0f), 1e-4f);    // 원래 1보다 작으면 그대로
    }

    [Test]
    public void 처음엔_시작_노드만_열려_있음()
    {
        var armor = new PlayerArmor(new[] { Tree(ArmorPart.Torso), Tree(ArmorPart.Leg) });
        Assert.AreEqual(2f, armor.Defense);
        Assert.AreEqual(0f, armor.Get(ArmorEffect.DamageReduction));
    }

    [Test]
    public void 갈림길은_한쪽만_고르고_마지막까지_열림()
    {
        var armor = new PlayerArmor(new[] { Tree(ArmorPart.Torso) });
        Assert.IsTrue(armor.Upgrade(ArmorPart.Torso, PlayerArmor.Branch.A, bag));
        Assert.AreEqual(0.5f, armor.Get(ArmorEffect.DamageReduction));
        Assert.AreEqual(-0.2f, armor.Get(ArmorEffect.MoveSpeed), 1e-4f);
        Assert.IsTrue(armor.Upgrade(ArmorPart.Torso, PlayerArmor.Branch.B, bag));   // 갈림길 다음은 마지막 (B를 골라도 마지막)
        Assert.AreEqual(PlayerArmor.Branch.A, armor.GetPart(ArmorPart.Torso).branch);   // 되돌리기 없음
        Assert.AreEqual(6f, armor.Defense);                                         // 1 + 2 + 3
        Assert.IsFalse(armor.Upgrade(ArmorPart.Torso, PlayerArmor.Branch.A, bag));  // 끝
    }

    [Test]
    public void 일자_트리는_B를_고를_수_없음()
    {
        var head = Tree(ArmorPart.Head);
        head.hasBranch = false;
        var armor = new PlayerArmor(new[] { head });
        Assert.IsFalse(armor.Upgrade(ArmorPart.Head, PlayerArmor.Branch.B, bag));
        Assert.IsTrue(armor.Upgrade(ArmorPart.Head, PlayerArmor.Branch.A, bag));
    }

    [Test]
    public void 재료가_없으면_업그레이드_안_되고_있으면_소모()
    {
        var armor = new PlayerArmor(new[] { Tree(ArmorPart.Arm, cost: 3) });
        Assert.IsFalse(armor.Upgrade(ArmorPart.Arm, PlayerArmor.Branch.A, bag));
        bag.AddItem(iron, 3);
        Assert.IsTrue(armor.Upgrade(ArmorPart.Arm, PlayerArmor.Branch.A, bag));
        Assert.IsFalse(bag.slots.ContainsKey(iron.itemcode));
    }

    [Test]
    public void 맞으면_모든_부위가_닳고_0이면_효과_없음_수리하면_돌아옴()
    {
        var armor = new PlayerArmor(new[] { Tree(ArmorPart.Torso, maxDur: 10f, loss: 5f), Tree(ArmorPart.Leg, maxDur: 10f, loss: 5f) });
        armor.ApplyDefense(10f);
        Assert.AreEqual(5f, armor.GetPart(ArmorPart.Leg).durability);
        armor.ApplyDefense(10f);
        Assert.AreEqual(0f, armor.Defense);                    // 둘 다 0 → 방어력도 없음
        Assert.AreEqual(10f, armor.ApplyDefense(10f));
        bag.AddItem(iron, 1);
        Assert.IsTrue(armor.Repair(ArmorPart.Torso, bag));
        Assert.AreEqual(1f, armor.Defense);
    }

    [Test]
    public void 최대_내구도_0은_미정이라_안_닳음()
    {
        var armor = new PlayerArmor(new[] { Tree(ArmorPart.Torso, maxDur: 0f, loss: 5f) });
        armor.ApplyDefense(10f);
        Assert.AreEqual(1f, armor.Defense);
    }

    [Test]
    public void 상체_이동_속도는_플레이어_속도에_곱해짐()
    {
        var armor = new PlayerArmor(new[] { Tree(ArmorPart.Torso) }, status);
        armor.Upgrade(ArmorPart.Torso, PlayerArmor.Branch.B, bag);   // 가벼움 +20%
        Assert.AreEqual(1.2f, status.SpeedMultiplier, 1e-4f);
    }

    [Test]
    public void 패링_회피_중엔_방어구가_안_닳음()
    {
        PlayerState S<T>() => (PlayerState)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(T));
        Assert.IsFalse(PlayerStateMachine.ArmorTakesHit(S<PlayerStates.Parry>()));
        Assert.IsFalse(PlayerStateMachine.ArmorTakesHit(S<PlayerStates.Dodge>()));
        Assert.IsTrue(PlayerStateMachine.ArmorTakesHit(S<PlayerStates.Guard>()));
    }

    [Test]
    public void 효과_계산()
    {
        Assert.AreEqual(1.3f, PlayerStates.Hit.HitAnimSpeed(0.3f), 1e-4f);          // 강인도
        Assert.AreEqual(7f, MonsterWeapon.ResistedChance(10f, 0.3f), 1e-4f);       // 출혈 저항
        Assert.AreEqual(1.6f, PlayerStates.Dodge.Cooldown(2f, 0.2f), 1e-4f);       // 회피 쿨타임
    }

    [Test]
    public void 방어구_에셋_4부위가_플레이어에_연결됨()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Idle.prefab");
        var p = new SerializedObject(go.GetComponent<PlayerStateMachine>()).FindProperty("armorTrees");
        var parts = new System.Collections.Generic.HashSet<ArmorPart>();
        for (int i = 0; i < p.arraySize; i++)
        {
            var t = p.GetArrayElementAtIndex(i).objectReferenceValue as ArmorPartTree;
            Assert.IsNotNull(t, i + "번 비어 있음");
            parts.Add(t.part);
        }
        Assert.AreEqual(4, parts.Count);
        Assert.IsFalse(AssetDatabase.LoadAssetAtPath<ArmorPartTree>("Assets/Data/Armor/ArmorHead.asset").hasBranch, "머리는 갈림길 없음");
    }
}

// 공격속도: 무기 배율 + 방어구 보너스 (최대 1.8). 높을수록 콤보 구간이 빨리 열리고 3타 후 대기가 짧아짐
public class AttackSpeedTests
{
    [Test]
    public void 공격속도는_최대_1_8()
    {
        Assert.AreEqual(1.3f, PlayerCombat.AttackSpeed(1f, 0.3f), 1e-4f);
        Assert.AreEqual(PlayerCombat.MaxAttackSpeed, PlayerCombat.AttackSpeed(1.5f, 0.6f), 1e-4f);
    }

    [Test]
    public void 공격속도가_높을수록_콤보_구간이_빨리_열림()
    {
        Assert.IsFalse(PlayerStates.Attack.ShouldOpenWindow(0.5f, 0.9f, 1f));
        Assert.IsTrue(PlayerStates.Attack.ShouldOpenWindow(0.5f, 0.9f, 1.8f));   // 0.9 ÷ 1.8 = 0.5
        Assert.AreEqual(0.5f, PlayerCombat.Scaled(0.9f, 1.8f), 1e-4f);
    }

    // 콤보 구간은 그 타 모션이 끝나기 전에 열려야 함 (애니메이터 상태 속도까지 반영: attack1은 1.5배)
    [Test]
    public void 콤보_구간은_모션이_끝나기_전에_열림()
    {
        var anim = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Idle.prefab").GetComponent<Animator>();
        var ctrl = (UnityEditor.Animations.AnimatorController)anim.runtimeAnimatorController;
        var speeds = new float[3];
        foreach (var layer in ctrl.layers)
            foreach (var st in layer.stateMachine.states)
                for (int i = 0; i < 3; i++) if (st.state.name == "attack" + (i + 1)) speeds[i] = st.state.speed;
        foreach (var g in AssetDatabase.FindAssets("t:WeaponStatus"))
        {
            var w = AssetDatabase.LoadAssetAtPath<WeaponStatus>(AssetDatabase.GUIDToAssetPath(g));
            var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            w.WeaponAnimations.GetOverrides(list);
            foreach (var kv in list)
                for (int i = 0; i < 3; i++)
                {
                    if (kv.Key.name != "atk" + (i + 1)) continue;
                    var finish = AnimationUtility.GetAnimationEvents(kv.Value ?? kv.Key).FirstOrDefault(e => e.functionName == "OnAnimationFinishedAt");
                    Assert.IsNotNull(finish, $"{w.name} {i + 1}타 끝 이벤트 없음");
                    Assert.Less(w.comboDelay[i], finish.time / speeds[i], $"{w.name} {i + 1}타: 콤보 구간이 모션 끝보다 늦게 열림");
                }
        }
    }

    [Test]
    public void 무기마다_콤보_시점_3개와_공격속도_1()
    {
        foreach (var g in AssetDatabase.FindAssets("t:WeaponStatus"))
        {
            var w = AssetDatabase.LoadAssetAtPath<WeaponStatus>(AssetDatabase.GUIDToAssetPath(g));
            Assert.AreEqual(3, w.comboDelay.Length, w.name);
            foreach (var d in w.comboDelay) Assert.Greater(d, 0f, w.name);
            Assert.Greater(w.attackSpeed, 0f, w.name);
        }
    }
}

// 플레이어 애니메이션 이벤트는 모두 받는 함수가 있어야 함 (없으면 "has no receiver" 에러)
public class PlayerAnimEventReceiverTests
{
    [Test]
    public void 플레이어_클립_이벤트마다_받는_함수가_있음()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Idle.prefab");
        var methods = new System.Collections.Generic.HashSet<string>(
            go.GetComponents<MonoBehaviour>().Where(m => m != null)
              .SelectMany(m => m.GetType().GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
              .Select(m => m.Name));

        var clips = new System.Collections.Generic.HashSet<AnimationClip>(go.GetComponent<Animator>().runtimeAnimatorController.animationClips);
        foreach (var g in AssetDatabase.FindAssets("t:WeaponStatus"))
        {
            var w = AssetDatabase.LoadAssetAtPath<WeaponStatus>(AssetDatabase.GUIDToAssetPath(g));
            if (w.WeaponAnimations != null) foreach (var c in w.WeaponAnimations.animationClips) clips.Add(c);
        }

        var missing = clips.Where(c => c != null)
            .SelectMany(c => AnimationUtility.GetAnimationEvents(c).Select(e => (c.name, e.functionName)))
            .Where(x => !methods.Contains(x.functionName))
            .Select(x => $"{x.name}: {x.functionName}").Distinct().ToList();
        Assert.IsEmpty(missing, "받는 함수 없는 이벤트: " + string.Join(", ", missing));
    }
}

// 기습은 적이 아직 모를 때만. 전투 상태면 게이지가 낮아져도 기습 불가 (처형이 계속 되던 버그)
public class AmbushCombatStateTests
{
    static MonsterStates.MonsterState S<T>() => (MonsterStates.MonsterState)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(T));

    [Test]
    public void 전투_상태면_기습_불가()
    {
        Assert.IsTrue(MonsterStateMachine.IsCombatState(S<MonsterStates.Battle>()));
        Assert.IsTrue(MonsterStateMachine.IsCombatState(S<MonsterStates.Attack>()));
        Assert.IsTrue(MonsterStateMachine.IsCombatState(S<MonsterStates.Chase>()));
        Assert.IsTrue(MonsterStateMachine.IsCombatState(S<MonsterStates.Hit>()));
        Assert.IsTrue(MonsterStateMachine.IsCombatState(S<MonsterStates.Stun>()));
    }

    [Test]
    public void 대기_순찰_복귀는_기습_가능_상태()
    {
        Assert.IsFalse(MonsterStateMachine.IsCombatState(S<MonsterStates.Idle>()));
        Assert.IsFalse(MonsterStateMachine.IsCombatState(S<MonsterStates.Move>()));
        Assert.IsFalse(MonsterStateMachine.IsCombatState(S<MonsterStates.Return>()));
    }

    [Test]
    public void 보스_특수공격도_전투_상태()
    {
        Assert.IsTrue(MonsterStateMachine.IsCombatState(S<BossStates.BossSpecial>()));
    }

    [Test]
    public void 죽음과_상태없음은_전투_아님()
    {
        Assert.IsFalse(MonsterStateMachine.IsCombatState(S<MonsterStates.Die>()));
        Assert.IsFalse(MonsterStateMachine.IsCombatState(null));
    }
}

// 밤 (20:00 ~ 07:00): 밤 판정·밤 전용 스폰포인트·밤 강화
public class NightTests
{
    [Test]
    public void 밤_판정_경계()
    {
        Assert.IsFalse(GameClock.IsNightHour(19));
        Assert.IsTrue(GameClock.IsNightHour(20));
        Assert.IsTrue(GameClock.IsNightHour(6));
        Assert.IsFalse(GameClock.IsNightHour(7));
    }

    [Test]
    public void 게임은_1일_8시_낮에_시작()
    {
        var c = new GameClock();
        Assert.IsFalse(c.IsNight, "시작 전 기본 시각이 밤");
        c.Restart();
        Assert.AreEqual(1, c.Day);
        Assert.AreEqual(8, c.Hour);
        Assert.AreEqual(0, c.Minute);
        Assert.IsFalse(c.IsNight);
    }

    [Test]
    public void 밤_시간이_기획과_같음()
    {
        Assert.AreEqual(20, GameClock.NightStart);
        Assert.AreEqual(7, GameClock.NightEnd);
    }

    [Test]
    public void 밤_바뀜_이벤트는_20시와_7시에_한번씩()
    {
        var c = new GameClock();
        var got = new System.Collections.Generic.List<bool>();
        c.ChangeNight += n => got.Add(n);
        c.Restart();
        c.Set(1, 19, 59);
        got.Clear();
        for (int i = 0; i < 60 * 12; i++) c.Tick(2.5f);   // 19:59 → 07:59
        CollectionAssert.AreEqual(new[] { true, false }, got);
    }

    [Test]
    public void 밤_전용_포인트는_낮에_안나옴()
    {
        Assert.IsTrue(MonsterSpawnPoint.ActiveAt(SpawnTime.Always, false));
        Assert.IsTrue(MonsterSpawnPoint.ActiveAt(SpawnTime.Always, true));
        Assert.IsFalse(MonsterSpawnPoint.ActiveAt(SpawnTime.NightOnly, false));
        Assert.IsTrue(MonsterSpawnPoint.ActiveAt(SpawnTime.NightOnly, true));
    }

    static MonsterStateMachine MakeMonster(float hp, float atk)
    {
        var go = new GameObject("m");
        go.SetActive(false);
        var m = go.AddComponent<MonsterStateMachine>();
        var s = ScriptableObject.CreateInstance<MonsterStatus>();
        s.Maxhp = hp; s.atk = atk;
        m.status = s;
        s.CaptureBase();
        s.Hp = hp;
        return m;
    }

    [Test]
    public void 밤_강화는_HP_비율을_유지하고_낮엔_원래_비율만큼_줄어듦()
    {
        var m = MakeMonster(60, 25);
        m.status.Hp = 30;                 // 절반
        m.ApplyPower(1.5f);               // 밤
        Assert.AreEqual(90, m.status.Maxhp, 0.001f);
        Assert.AreEqual(45, m.status.Hp, 0.001f);
        Assert.AreEqual(37.5f, m.status.atk, 0.001f);
        m.status.Hp = 18;                 // 밤에 더 맞음 (20%)
        m.ApplyPower(1f);                 // 낮
        Assert.AreEqual(60, m.status.Maxhp, 0.001f);
        Assert.AreEqual(12, m.status.Hp, 0.001f);
        Assert.AreEqual(25, m.status.atk, 0.001f);
        UnityEngine.Object.DestroyImmediate(m.gameObject);
    }

    [Test]
    public void 죽은_몬스터는_밤_강화로_안살아남()
    {
        var m = MakeMonster(60, 25);
        m.status.Hp = 0;
        m.ApplyPower(1.5f);
        Assert.AreEqual(0, m.status.Hp);
        UnityEngine.Object.DestroyImmediate(m.gameObject);
    }
}

// 쉼터: 쉬는 동안 시간 배속, 게임 1분마다 HP 회복, 일어나면 원래대로
public class RestSpotTests
{
    static (RestSpot spot, PlayerStateMachine p, GameObject a, GameObject b) Make(float hp, int maxhp)
    {
        var a = new GameObject("rest"); a.SetActive(false);
        var spot = a.AddComponent<RestSpot>();
        var b = new GameObject("player"); b.SetActive(false);
        var p = b.AddComponent<PlayerStateMachine>();
        p.status.Maxhp = maxhp;
        p.status.Hp = hp;
        return (spot, p, a, b);
    }

    [Test]
    public void 배속이면_시계가_그만큼_빨리_감()
    {
        var c = new GameClock();
        c.Restart();
        c.Speed = 10f;
        for (int i = 0; i < 10; i++) c.Tick(0.25f);   // 실제 2.5초 = 원래 1분, 10배면 10분
        Assert.AreEqual(10, c.Minute);
    }

    [Test]
    public void 쉬는_동안_1분마다_HP가_차고_최대를_안넘음()
    {
        var (spot, p, a, b) = Make(97, 100);
        try
        {
            var c = new GameClock();
            c.Restart();
            spot.StartRest(c, p);
            Assert.IsTrue(spot.IsResting);
            Assert.AreEqual(10f, c.Speed);
            c.Tick(0.25f);                            // 1분
            Assert.AreEqual(98f, p.status.Hp, 0.001f);
            for (int i = 0; i < 10; i++) c.Tick(0.25f);
            Assert.AreEqual(100f, p.status.Hp, 0.001f);
        }
        finally { UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); }
    }

    [Test]
    public void 일어나면_배속이_1로_돌아오고_회복이_멈춤()
    {
        var (spot, p, a, b) = Make(50, 100);
        try
        {
            var c = new GameClock();
            c.Restart();
            spot.StartRest(c, p);
            spot.StopRest();
            Assert.IsFalse(spot.IsResting);
            Assert.AreEqual(1f, c.Speed);
            c.Tick(2.5f);
            Assert.AreEqual(50f, p.status.Hp, 0.001f);
        }
        finally { UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); }
    }

    [Test]
    public void 움직이거나_입력하거나_맞으면_일어남()
    {
        Assert.IsFalse(RestSpot.ShouldWakeUp(0f, StateType.None, 50, 50));
        Assert.IsTrue(RestSpot.ShouldWakeUp(1f, StateType.None, 50, 50));
        Assert.IsTrue(RestSpot.ShouldWakeUp(0f, StateType.Attack, 50, 50));
        Assert.IsTrue(RestSpot.ShouldWakeUp(0f, StateType.None, 40, 50));
    }
}

// 창고 = 넣기가 켜진 상자. 같은 아이템은 합치고, 칸 수(인벤토리처럼 최대 묶음 기준)를 넘지 않음
public class StorageTests : ItemTestBase
{
    ContainerObject MakeStorage(bool allowDeposit, int maxSlots)
    {
        var go = new GameObject("storage"); go.SetActive(false);
        var c = go.AddComponent<ContainerObject>();
        var so = new SerializedObject(c);
        so.FindProperty("allowDeposit").boolValue = allowDeposit;
        so.FindProperty("maxSlots").intValue = maxSlots;
        so.ApplyModifiedPropertiesWithoutUndo();
        created.Add(go);
        return c;
    }

    [Test]
    public void 창고에_넣으면_인벤토리에서_빠지고_같은_아이템은_합쳐짐()
    {
        var meat = NewItem(1, 5, 0.1f);
        UseItems(meat);
        status.maxSlots = 10;
        var inv = new Inventory(status);
        inv.AddItem(meat, 8);
        var box = MakeStorage(true, 0);

        Assert.AreEqual(3, box.PutFrom(inv, meat, 3));
        Assert.AreEqual(2, box.PutFrom(inv, meat, 2));
        Assert.AreEqual(1, box.Contents.Count);
        Assert.AreEqual(5, box.Contents[0].count);
        Assert.AreEqual(3, inv.slots[meat.itemcode]);
        Assert.AreEqual(0.3f, inv.currentWeight, 0.001f);
    }

    [Test]
    public void 일반_상자에는_못_넣음()
    {
        var meat = NewItem(1, 5, 0.1f);
        UseItems(meat);
        var inv = new Inventory(status);
        inv.AddItem(meat, 2);
        var box = MakeStorage(false, 0);
        Assert.AreEqual(0, box.PutFrom(inv, meat, 2));
        Assert.AreEqual(2, inv.slots[meat.itemcode]);
    }

    [Test]
    public void 칸_수를_넘게는_못_넣음()
    {
        var meat = NewItem(1, 5, 0.1f);
        var hose = NewItem(2, 1, 0.5f);
        UseItems(meat, hose);
        status.maxSlots = 10;
        var inv = new Inventory(status);
        inv.AddItem(meat, 12);
        inv.AddItem(hose, 2);
        var box = MakeStorage(true, 2);

        Assert.AreEqual(10, box.PutFrom(inv, meat, 12));   // 5 + 5 = 2칸, 남은 2개는 못 넣음
        Assert.AreEqual(0, box.PutFrom(inv, hose, 1));
        Assert.AreEqual(2, inv.slots[meat.itemcode]);
        Assert.AreEqual(2, inv.slots[hose.itemcode]);
    }

    [Test]
    public void 없는_아이템이나_가진_것보다_많이는_못_넣음()
    {
        var meat = NewItem(1, 5, 0.1f);
        var hose = NewItem(2, 1, 0.5f);
        UseItems(meat, hose);
        var inv = new Inventory(status);
        inv.AddItem(meat, 2);
        var box = MakeStorage(true, 0);
        Assert.AreEqual(0, box.PutFrom(inv, hose, 1));
        Assert.AreEqual(2, box.PutFrom(inv, meat, 5));
        Assert.IsFalse(inv.slots.ContainsKey(meat.itemcode));
    }

    [Test]
    public void 꺼내면_다시_인벤토리로()
    {
        var meat = NewItem(1, 5, 0.1f);
        UseItems(meat);
        var inv = new Inventory(status);
        inv.AddItem(meat, 4);
        var box = MakeStorage(true, 0);
        box.PutFrom(inv, meat, 4);
        Assert.AreEqual(4, box.TakeAt(0, inv));
        Assert.AreEqual(4, inv.slots[meat.itemcode]);
        Assert.AreEqual(0, box.Contents.Count);
    }
}

// 세이브 1단계: 슬롯 3개 파일 저장·읽기, 플레이어 상태 저장·복원
public class SaveSystemTests : ItemTestBase
{
    string oldFolder;

    [SetUp]
    public void UseTempFolder()
    {
        oldFolder = SaveSystem.Folder;
        SaveSystem.Folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MetroEscapeSaveTest_" + System.Guid.NewGuid().ToString("N"));
        SaveSystem.CurrentSlot = -1;
    }

    [TearDown]
    public void RemoveTempFolder()
    {
        if (System.IO.Directory.Exists(SaveSystem.Folder)) System.IO.Directory.Delete(SaveSystem.Folder, true);
        SaveSystem.Folder = oldFolder;
        SaveSystem.CurrentSlot = -1;
        SaveSystem.ClearLoaded();
    }

    [Test]
    public void 슬롯은_3개()
    {
        Assert.AreEqual(3, SaveSystem.SlotCount);
        Assert.IsFalse(SaveSystem.Write(3, new SaveData()));
        Assert.IsFalse(SaveSystem.Write(-1, new SaveData()));
    }

    [Test]
    public void 저장이_없으면_이어하기_불가()
    {
        Assert.IsFalse(SaveSystem.AnySave());
        Assert.IsFalse(SaveSystem.BeginContinue(0));
    }

    [Test]
    public void 슬롯마다_따로_저장되고_요약도_남음()
    {
        SaveSystem.Write(1, new SaveData { day = 3, hour = 21, minute = 5, zone = "Zone_A" });
        Assert.IsFalse(SaveSystem.HasSave(0));
        Assert.IsTrue(SaveSystem.HasSave(1));
        Assert.IsTrue(SaveSystem.AnySave());
        var info = SaveSystem.ReadInfo(1);
        Assert.AreEqual(3, info.day);
        Assert.AreEqual(21, info.hour);
        Assert.AreEqual("Zone_A", info.zone);
        Assert.IsNull(SaveSystem.ReadInfo(0));
    }

    [Test]
    public void 이어하기는_그_슬롯을_읽고_현재_슬롯으로()
    {
        SaveSystem.Write(2, new SaveData { hp = 42 });
        Assert.IsTrue(SaveSystem.BeginContinue(2));
        Assert.AreEqual(2, SaveSystem.CurrentSlot);
        Assert.AreEqual(42f, SaveSystem.Loaded.hp);
    }

    [Test]
    public void 새_게임은_그_슬롯을_비움()
    {
        SaveSystem.Write(0, new SaveData());
        SaveSystem.BeginNew(0);
        Assert.IsFalse(SaveSystem.HasSave(0));
        Assert.AreEqual(0, SaveSystem.CurrentSlot);
        Assert.IsNull(SaveSystem.Loaded);
    }

    [Test]
    public void 인벤토리_불러오기는_내용과_무게를_통째로_바꿈()
    {
        var meat = NewItem(1, 5, 0.1f);
        var hose = NewItem(2, 1, 0.5f);
        UseItems(meat, hose);
        var inv = new Inventory(status);
        inv.AddItem(hose, 1);
        inv.SetQuickSlot(0, hose.itemcode);
        inv.LoadFrom(new[] { (1, 3), (999, 2) });   // 999는 없는 아이템 → 건너뜀
        Assert.AreEqual(1, inv.slots.Count);
        Assert.AreEqual(3, inv.slots[1]);
        Assert.AreEqual(0.3f, inv.currentWeight, 0.001f);
        Assert.AreEqual(0, inv.QuickSlots[0]);
    }

    [Test]
    public void 플레이어_상태를_저장하고_파일에서_되살림()
    {
        var meat = NewItem(1, 5, 0.1f);
        UseItems(meat);
        var tree = ScriptableObject.CreateInstance<ArmorPartTree>();
        created.Add(tree);
        tree.part = ArmorPart.Arm; tree.maxDurability = 50f;
        tree.start = new ArmorNode(); tree.branchA = new ArmorNode(); tree.branchB = new ArmorNode(); tree.final = new ArmorNode();

        PlayerStateMachine Make()
        {
            var go = new GameObject("p"); go.SetActive(false); created.Add(go);
            var p = go.AddComponent<PlayerStateMachine>();
            p.status.Maxhp = 100; p.status.MaxStamina = 100; p.status.curMaxStamina = 100; p.status.maxCarryWeight = 100f; p.status.curMaxCarryWeight = 100f; p.status.maxSlots = 10;
            p.inventory = new Inventory(p.status);
            p.equip = new PlayerEquipment(null, null, null, p.inventory);
            p.armor = new PlayerArmor(new[] { tree }, p.status);
            return p;
        }

        var a = Make();
        a.transform.position = new Vector3(1, 2, 3);
        a.status.Hp = 64; a.status.Stamina = 30; a.status.Hungry = 70; a.status.Water = 55;
        a.inventory.AddItem(meat, 4);
        a.inventory.SetQuickSlot(1, meat.itemcode);
        a.equip.SetLight(false);
        a.armor.SetPart(ArmorPart.Arm, 1, PlayerArmor.Branch.B, 20f);
        var clockA = new GameClock(); clockA.Set(2, 22, 15);

        var d = new SaveData { rootScene = "Base&Main1", zone = "Zone_A" };
        SaveSystem.CapturePlayer(d, a, clockA);
        SaveSystem.Write(0, d);

        var b = Make();
        var clockB = new GameClock(); clockB.Restart();
        SaveSystem.RestorePlayer(SaveSystem.Read(0), b, clockB);

        Assert.AreEqual(64f, b.status.Hp, 0.001f);
        Assert.AreEqual(30f, b.status.Stamina, 0.001f);
        Assert.AreEqual(70, b.status.Hungry);
        Assert.AreEqual(55, b.status.Water);
        Assert.AreEqual(4, b.inventory.slots[meat.itemcode]);
        Assert.AreEqual(meat.itemcode, b.inventory.QuickSlots[1]);
        Assert.IsFalse(b.equip.IsLightOn);
        var arm = b.armor.GetPart(ArmorPart.Arm);
        Assert.AreEqual(1, arm.level);
        Assert.AreEqual(PlayerArmor.Branch.B, arm.branch);
        Assert.AreEqual(20f, arm.durability, 0.001f);
        Assert.AreEqual(2, clockB.Day); Assert.AreEqual(22, clockB.Hour); Assert.AreEqual(15, clockB.Minute);
        Assert.AreEqual(new Vector3(1, 2, 3), SaveSystem.Read(0).position);
    }
}

// 세이브 2단계: 월드 상태 (상자·창고·처치 몬스터·플래그·사망 아이템)
public class WorldStateTests : ItemTestBase
{
    string oldFolder;

    [SetUp]
    public void Begin()
    {
        WorldState.Clear();
        oldFolder = SaveSystem.Folder;
        SaveSystem.Folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MetroEscapeWorldTest_" + System.Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void End()
    {
        WorldState.Clear();
        if (System.IO.Directory.Exists(SaveSystem.Folder)) System.IO.Directory.Delete(SaveSystem.Folder, true);
        SaveSystem.Folder = oldFolder;
    }

    T WithId<T>(string id) where T : Component
    {
        var go = new GameObject(id); go.SetActive(false); created.Add(go);
        var sid = go.AddComponent<SaveId>();
        var so = new SerializedObject(sid);
        so.FindProperty("id").stringValue = id;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go.AddComponent<T>();
    }

    [Test]
    public void 월드_상태가_파일을_거쳐_그대로_돌아옴()
    {
        WorldState.SetFlag(WorldState.Visited("Zone_A"));
        WorldState.SetFlag(WorldState.Unlocked("shortcut_1"));
        WorldState.SetFlag(WorldState.TutorialDone);
        WorldState.Set(new ObjectSave { id = "box1", flag = true, items = new List<ItemCount> { new ItemCount(1, 3) } });
        WorldState.SetMonster(new ObjectSave { id = "wolf_point_1", flag = true, position = new Vector3(7, 0, 2), number = 1,
            items = new List<ItemCount> { new ItemCount(1, 1) },
            drops = new List<DropSave> { new DropSave { position = new Vector3(8, 0, 2), code = 2, count = 2 } } });
        WorldState.DeathDrop = new DeathDropSave { zone = "Zone_A", position = new Vector3(5, 0, 1), items = new List<ItemCount> { new ItemCount(2, 1) } };

        SaveSystem.Write(0, SaveSystem.Capture(null, null, "Base&Main1", "Zone_A"));
        WorldState.Clear();
        WorldState.LoadFrom(SaveSystem.Read(0));

        Assert.IsTrue(WorldState.HasFlag(WorldState.Visited("Zone_A")));
        Assert.IsTrue(WorldState.IsUnlocked("shortcut_1"));
        Assert.IsFalse(WorldState.IsUnlocked("shortcut_2"));
        Assert.IsTrue(WorldState.HasFlag(WorldState.TutorialDone));
        Assert.IsTrue(WorldState.TryGet("box1", out var box));
        Assert.IsTrue(box.flag);
        Assert.AreEqual(3, box.items[0].count);
        Assert.IsTrue(WorldState.IsKilled("wolf_point_1"));
        Assert.IsTrue(WorldState.TryGetMonster("wolf_point_1", out var wolf));
        Assert.AreEqual(new Vector3(7, 0, 2), wolf.position);
        Assert.AreEqual(1, wolf.items[0].count);
        Assert.AreEqual(2, wolf.drops[0].count);
        Assert.AreEqual(new Vector3(8, 0, 2), wolf.drops[0].position);
        Assert.AreEqual("Zone_A", WorldState.DeathDrop.zone);
        Assert.AreEqual(new Vector3(5, 0, 1), WorldState.DeathDrop.position);
    }

    [Test]
    public void 상자_내용은_씬이_다시_올라와도_남음()
    {
        var meat = NewItem(1, 5, 0.1f);
        UseItems(meat);
        status.maxSlots = 10;
        var inv = new Inventory(status);
        inv.AddItem(meat, 4);

        var a = WithId<ContainerObject>("storage_1");
        var so = new SerializedObject(a);
        so.FindProperty("allowDeposit").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        a.PutFrom(inv, meat, 4);
        a.SaveState();
        UnityEngine.Object.DestroyImmediate(a.gameObject);   // 구역이 내려감 (같은 씬에 같은 ID가 둘이면 SaveId가 새 ID를 만들어서 먼저 없앰)

        var b = WithId<ContainerObject>("storage_1");   // 같은 ID = 다시 올라온 같은 상자
        b.RestoreState();
        Assert.AreEqual(1, b.Contents.Count);
        Assert.AreEqual(4, b.Contents[0].count);
    }

    [Test]
    public void 사망_리셋하면_다시_닫힌_상자로()
    {
        var a = WithId<ContainerObject>("box_2");
        WorldState.Set(new ObjectSave { id = "box_2", flag = true });
        a.CycleReset();
        Assert.IsFalse(WorldState.TryGet("box_2", out _));
    }

    [Test]
    public void SaveId_없는_상자는_저장_안함()
    {
        var go = new GameObject("noid"); go.SetActive(false); created.Add(go);
        var c = go.AddComponent<ContainerObject>();
        c.SaveState();
        CollectionAssert.IsEmpty(SaveSystem.Capture(null, null, "", "").objects);
    }

    [Test]
    public void 잡은_몬스터_시체_기록은_기지_귀환_리셋_전까지_남음()
    {
        var p = WithId<MonsterSpawnPoint>("point_1");
        Assert.IsFalse(p.IsKilled);
        WorldState.SetMonster(new ObjectSave { id = "point_1", flag = true });
        Assert.IsTrue(p.IsKilled);
        MonsterManager.ResetAll();   // 기지 귀환(걸어서·사망) 리셋
        Assert.IsFalse(p.IsKilled);
        Assert.IsFalse(WorldState.TryGetMonster("point_1", out _));
    }

    [Test]
    public void 아이템_목록_변환은_없는_아이템을_건너뜀()
    {
        var meat = NewItem(1, 5, 0.1f);
        UseItems(meat);
        var counts = WorldState.ToCounts(new List<(ItemBase, int)> { (meat, 2), (null, 3) });
        Assert.AreEqual(1, counts.Count);
        counts.Add(new ItemCount(999, 1));
        var items = WorldState.FromCounts(counts);
        Assert.AreEqual(1, items.Count);
        Assert.AreEqual(meat, items[0].item);
    }
}

// 세이브 3단계: 자동 저장 조건, 이어하기, 슬롯 화면
public class AutoSaveTests
{
    string oldFolder;

    [SetUp]
    public void Begin()
    {
        oldFolder = SaveSystem.Folder;
        SaveSystem.Folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MetroEscapeAutoSaveTest_" + System.Guid.NewGuid().ToString("N"));
        SaveSystem.CurrentSlot = -1;
        SaveSystem.ClearLoaded();
        WorldState.Clear();
    }

    [TearDown]
    public void End()
    {
        if (System.IO.Directory.Exists(SaveSystem.Folder)) System.IO.Directory.Delete(SaveSystem.Folder, true);
        SaveSystem.Folder = oldFolder;
        SaveSystem.CurrentSlot = -1;
        SaveSystem.ClearLoaded();
        WorldState.Clear();
    }

    [Test]
    public void 슬롯을_안_골랐으면_저장_안함()
    {
        Assert.IsFalse(AutoSave.CanSave(out var reason));
        Assert.AreEqual("슬롯 없음", reason);
        AutoSave.Request();
        Assert.IsFalse(SaveSystem.AnySave());
        Assert.IsTrue(AutoSave.Pending, "막힌 저장 요청은 기억해 둠");
    }

    [Test]
    public void 불러오는_중엔_저장_안함()
    {
        SaveSystem.Write(1, new SaveData());
        SaveSystem.BeginContinue(1);
        Assert.IsFalse(AutoSave.CanSave(out var reason));
        Assert.AreEqual("불러오는 중", reason);
    }

    [Test]
    public void 꺼진_몬스터는_저장을_안_막음()
    {
        var go = new GameObject("m"); go.SetActive(false);
        try { Assert.IsFalse(AutoSave.BlocksSave(go.AddComponent<MonsterStateMachine>())); }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        Assert.IsFalse(AutoSave.BlocksSave(null));
    }

    [Test]
    public void 이어하기는_씬을_올리기_전에_월드_상태를_먼저_채움()
    {
        WorldState.SetFlag(WorldState.TutorialDone);
        WorldState.Set(new ObjectSave { id = "box", flag = true });
        SaveSystem.Write(0, SaveSystem.Capture(null, null, "Base&Main1", "Zone_A"));
        WorldState.Clear();

        Assert.IsTrue(SaveSystem.BeginContinue(0));
        Assert.IsTrue(WorldState.HasFlag(WorldState.TutorialDone));
        Assert.IsTrue(WorldState.TryGet("box", out _));
        Assert.AreEqual("Base&Main1", SaveSystem.Loaded.rootScene);
    }

    [Test]
    public void 새_게임은_월드_상태를_비움()
    {
        WorldState.SetFlag(WorldState.TutorialDone);
        SaveSystem.BeginNew(2);
        Assert.IsFalse(WorldState.HasFlag(WorldState.TutorialDone));
    }

    [Test]
    public void 슬롯_화면_새_게임은_아무_슬롯_이어하기는_저장_있는_슬롯만()
    {
        Assert.IsTrue(SaveSlotMenu.CanPick(SaveSlotMenu.Mode.NewGame, false));
        Assert.IsTrue(SaveSlotMenu.CanPick(SaveSlotMenu.Mode.NewGame, true));
        Assert.IsFalse(SaveSlotMenu.CanPick(SaveSlotMenu.Mode.Continue, false));
        Assert.IsTrue(SaveSlotMenu.CanPick(SaveSlotMenu.Mode.Continue, true));
    }

    [Test]
    public void 슬롯_설명()
    {
        Assert.AreEqual("빈 슬롯", SaveSlotMenu.Describe(null));
        StringAssert.StartsWith("3일차 07:05  Zone_A", SaveSlotMenu.Describe(new SaveInfo { day = 3, hour = 7, minute = 5, zone = "Zone_A", savedAt = "2026-12-14 21:00" }));
    }
}

public class AutoSaveEndTests
{
    [Test]
    public void 메인_메뉴로_나가면_슬롯을_놓아서_메뉴에선_저장_안됨()
    {
        SaveSystem.CurrentSlot = 1;
        AutoSave.Request();   // 플레이어가 없어서 막힘 → 기억해 둠
        Assert.IsTrue(AutoSave.Pending);
        Assert.IsFalse(AutoSave.SaveAndEnd(), "플레이어가 없으면 저장 못 함");
        Assert.AreEqual(-1, SaveSystem.CurrentSlot);
        Assert.IsFalse(AutoSave.Pending);
    }
}

// 계단 위에서 죽으면 내려야 함 (안 내리면 부활 후에도 계단 높이·z로 끌려감)
public class StairDeathTests
{
    static void SetPrivate(object o, string field, object value) =>
        o.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(o, value);

    [Test]
    public void 계단_위에서_죽으면_내리고_z가_돌아옴()
    {
        var stairGo = new GameObject("stair"); stairGo.SetActive(false);
        var offset = new GameObject("offset"); offset.transform.position = new Vector3(0, 0, 5f);
        var playerGo = new GameObject("player"); playerGo.SetActive(false);   // Awake 안 돌게 꺼 둠
        var bodyGo = new GameObject("body");                                  // 꺼진 오브젝트의 Rigidbody는 위치가 안 바뀌어서 몸은 켜 둠
        try
        {
            var stair = stairGo.AddComponent<StairObject>();
            SetPrivate(stair, "stairOffset", offset.transform);
            var p = playerGo.AddComponent<PlayerStateMachine>();
            var rb = bodyGo.AddComponent<Rigidbody>();
            typeof(PlayerStateMachine).GetProperty("Rb").SetValue(p, rb);
            p.status.Maxhp = 100;
            p.status.Hp = 100;

            stair.TryInteract(null, p);                  // 탑승
            Assert.IsTrue(stair.IsOnStair);
            Assert.AreEqual(5f, p.Rb.position.z, 1e-3f);

            p.status.Hp = 0;                             // 계단 위에서 죽음
            Assert.IsFalse(stair.IsOnStair);
            Assert.AreEqual(0f, p.Rb.position.z, 1e-3f);

            p.status.Hp = 100;                           // 부활 뒤 다시 죽어도 이미 내린 계단은 반응 없음
            stair.TryInteract(null, p);
            stair.TryInteract(null, p);                  // 탔다가 직접 내림 → 구독도 끊김
            p.status.Hp = 0;
            Assert.IsFalse(stair.IsOnStair);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(stairGo);
            UnityEngine.Object.DestroyImmediate(offset);
            UnityEngine.Object.DestroyImmediate(playerGo);
            UnityEngine.Object.DestroyImmediate(bodyGo);
        }
    }
}
