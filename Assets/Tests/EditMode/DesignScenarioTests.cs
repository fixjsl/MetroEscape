using System;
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
