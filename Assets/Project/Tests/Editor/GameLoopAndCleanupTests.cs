using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

[TestFixture]
public class GameLoopAndCleanupTests
{
    private GameObject _playerObj;
    private Player _player;

    [SetUp]
    public void SetUp()
    {
        _playerObj = new GameObject("Player");
        _playerObj.AddComponent<BoxCollider2D>();
        var sr = _playerObj.AddComponent<SpriteRenderer>();
        _player = _playerObj.AddComponent<Player>();
        _player.spriteRenderer = sr;
        Player.SetInstanceForTest(_player);
    }

    [TearDown]
    public void TearDown()
    {
        Player.SetInstanceForTest(null);
        if (_playerObj != null)
        {
            Object.DestroyImmediate(_playerObj);
        }
    }

    [Test]
    public void Test_Player_FacesRight_TowardsEnemies()
    {
        // Act: Đặt vị trí Combat Position (rìa trái)
        _player.AlignToCombatPosition();

        var sr = _player.GetComponent<SpriteRenderer>();
        Assert.IsNotNull(sr);
        Assert.IsTrue(sr.flipX, "Player sprite gốc quay trái -> flipX PHẢI bằng true để quay mặt sang PHẢI về phía quái");
        Assert.AreEqual(new Vector3(-1.35f, -0.7f, 0f), _player.transform.localPosition, "Vị trí chiến đấu của Player phải ở bên trong khung hình (-1.35, -0.7)");

        // Act: Đặt vị trí Marching Position (ở giữa)
        _player.AlignToMarchingPosition(0f);
        Assert.IsTrue(sr.flipX, "Trong giai đoạn di chuyển, Player vẫn phải quay mặt sang PHẢI theo hướng hành tiến");
        Assert.AreEqual(new Vector3(0f, -0.7f, 0f), _player.transform.localPosition, "Vị trí hành tiến của Player phải ở tâm (0, -0.7)");
    }

    [Test]
    public void Test_CombatBackgroundScroller_StopsDuringCombat_OnlyScrollsDuringMarching()
    {
        // Arrange
        GameObject bgObj = new GameObject("Background");
        var scroller = bgObj.AddComponent<CombatBackgroundScroller>();

        // Act & Assert 1: Mặc định khi chưa kích hoạt Marching -> KHÔNG cuộn nền
        Assert.IsFalse(scroller.ShouldScroll(), "Khi không trong giai đoạn Marching, nền phải đứng yên hoàn toàn");

        // Act & Assert 2: Bật Marching -> Cuộn nền
        scroller.StartMarching();
        Assert.IsTrue(scroller.ShouldScroll(), "Khi bắt đầu hành tiến (Marching), nền phải bắt đầu cuộn");

        // Act & Assert 3: Dừng Marching -> Đứng yên
        scroller.StopMarching();
        Assert.IsFalse(scroller.ShouldScroll(), "Khi kết thúc hành tiến, nền phải dừng cuộn lập tức");

        Object.DestroyImmediate(bgObj);
    }

    [Test]
    public void Test_StepData_NoLongerStoresDistanceOrHeight_CleanLevelData()
    {
        // Arrange: Tạo StepData theo constructor mới chuẩn hóa
        var enemyList = new List<Enemy>
        {
            new Enemy(EnemyType.SlimeBun, 2, EnemyRow.Front),
            new Enemy(EnemyType.BoCapDa, 1, EnemyRow.Back)
        };

        var step = new StepData(1, WaveType.Combat, StepDifficulty.Easy, FormationType.FullSingleElement,
            enemyList, StepEventType.None, 18);

        // Assert
        Assert.AreEqual(1, step.GetStep());
        Assert.AreEqual(WaveType.Combat, step.GetWaveType());
        Assert.AreEqual(18, step.GetWaveEnergyReward());
        Assert.AreEqual(2, step.GetListEnemy().Count);
        Assert.AreEqual(EnemyRow.Front, step.GetListEnemy()[0].GetRow());
        Assert.AreEqual(EnemyRow.Back, step.GetListEnemy()[1].GetRow());
    }

    [Test]
    public void Test_EnergyCoreFlyManager_CreditsPlayerAndCalculatesVisualOrbs()
    {
        // Arrange
        GameObject mgrObj = new GameObject("EnergyCoreFlyManager", typeof(RectTransform), typeof(EnergyCoreFlyManager));
        var mgr = mgrObj.GetComponent<EnergyCoreFlyManager>();
        _player.SetStatsForTest(500f, 200f, 50);

        // Act: Trong EditMode (không chạy coroutine PlayMode), SpawnFlyingCores fallback cộng ngay để test an toàn
        mgr.SpawnFlyingCores(Vector3.zero, 20);
        mgr.FlushPendingEnergy();

        // Assert: Năng lượng được cộng chính xác (50 + 20 = 70), không cộng đúp khi Flush
        Assert.AreEqual(70, _player.EnergyCores, "Năng lượng phải được cộng chính xác vào Player (50 + 20 = 70)");
        Assert.AreEqual(0, mgr.PendingFlyingEnergy, "Pending energy phải về 0 sau khi cộng / flush");
        Assert.AreEqual(1, EnergyCoreFlyManager.CalculateVisualCoreCount(2), "2 lõi -> 1 viên bay đại diện");
        Assert.AreEqual(4, EnergyCoreFlyManager.CalculateVisualCoreCount(12), "12 lõi -> 4 viên bay đại diện");
        Assert.AreEqual(5, EnergyCoreFlyManager.CalculateVisualCoreCount(20), "20 lõi -> tối đa 5 viên bay đại diện");

        Object.DestroyImmediate(mgrObj);
    }

    [Test]
    public void Test_EnemyBase_Deid_IgnoresDuplicateKill_AndReviveDrops5Cores()
    {
        GameObject ecObj = new GameObject("EnemyController", typeof(EnemyController));
        var ec = ecObj.GetComponent<EnemyController>();
        typeof(EnemyController).GetField("_instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(null, ec);

        GameObject enemyObj = new GameObject("EnemyTest", typeof(BoxCollider2D), typeof(EnemyAnimationController), typeof(EnemyBase));
        var enemy = enemyObj.GetComponent<EnemyBase>();
        enemy.SetStatsForTest(100f, 10f, EnemyRow.Front);
        ec.RegisterEnemy(enemy);
        ec.numEnemy = 1;
        ec.totalEnemiesInWave = 1;
        _player.SetStatsForTest(500f, 200f, 50);

        // Chết lần 1 -> rơi lõi (fallback waveEnergy = 25)
        enemy.Deid();
        int energyAfterFirstDeath = _player.EnergyCores;
        Assert.Greater(energyAfterFirstDeath, 50, "Quái chết lần 1 phải rơi lõi năng lượng");
        Assert.AreEqual(0, ec.numEnemy, "numEnemy chỉ giảm 1 lần");

        // Gọi Deid / TakeDamage lần 2 trên quái đã chết -> PHẢI bị bỏ qua
        enemy.TakeDamage(999f, false, ElementType.Fire);
        enemy.Deid();
        Assert.AreEqual(energyAfterFirstDeath, _player.EnergyCores, "Không được cộng trùng lõi khi Deid/TakeDamage gọi lại trên quái đã chết");
        Assert.AreEqual(0, ec.numEnemy, "numEnemy không được giảm âm");

        // Hồi sinh quái -> chết lại rơi đúng 5 lõi cố định
        enemy.ReviveWithHP(50f);
        ec.RegisterEnemy(enemy);
        ec.numEnemy = 1;
        enemy.Deid();
        Assert.AreEqual(energyAfterFirstDeath + 5, _player.EnergyCores, "Quái hồi sinh chết lại phải rơi cố định 5 lõi");

        Object.DestroyImmediate(enemyObj);
        Object.DestroyImmediate(ecObj);
    }

    [Test]
    public void Test_EnemyController_ConsumeInitialWaveEnergyDrop_PreservesExactWaveTotal()
    {
        GameObject ecObj = new GameObject("EnemyController", typeof(EnemyController));
        var ec = ecObj.GetComponent<EnemyController>();

        // 5 quái cân bằng chia tổng 12 lõi (Wave 3): 12 * 0.2 = 2.4 -> không được thất thoát xuống 10
        ec.SetWaveEnergyBudgetForTest(5, 500f);
        int sumWave12 = 0;
        for (int i = 0; i < 5; i++)
        {
            sumWave12 += ec.ConsumeInitialWaveEnergyDrop(12, 100f);
        }
        Assert.AreEqual(12, sumWave12, "Tổng lõi rơi của 5 quái phải khớp chính xác 12 lõi");

        // 5 quái lệch stat (4 con 480, 1 con 300 -> tổng 2220) chia 18 lõi (Wave 1)
        ec.SetWaveEnergyBudgetForTest(5, 2220f);
        int sumWave18 = 0;
        sumWave18 += ec.ConsumeInitialWaveEnergyDrop(18, 480f);
        sumWave18 += ec.ConsumeInitialWaveEnergyDrop(18, 480f);
        sumWave18 += ec.ConsumeInitialWaveEnergyDrop(18, 480f);
        sumWave18 += ec.ConsumeInitialWaveEnergyDrop(18, 480f);
        sumWave18 += ec.ConsumeInitialWaveEnergyDrop(18, 300f);
        Assert.AreEqual(18, sumWave18, "Tổng lõi rơi của đội hình lệch stat phải khớp chính xác 18 lõi");

        Object.DestroyImmediate(ecObj);
    }

    [Test]
    public void Test_GameManager_HandleWaveCleared_DoesNotGrantExtraWaveEndEnergy()
    {
        GameObject gmObj = new GameObject("GameManager", typeof(GameManager));
        var gm = gmObj.GetComponent<GameManager>();
        GameManager.instance = gm;
        _player.SetStatsForTest(500f, 200f, 50);

        gm.HandleWaveCleared();

        Assert.AreEqual(50, _player.EnergyCores, "Kết thúc wave KHÔNG được tự cộng thêm +10 lõi năng lượng");
        Assert.AreEqual(GamePlayState.InterWaveReward, gm.CurrentState);

        GameManager.instance = null;
        Object.DestroyImmediate(gmObj);
    }

    [Test]
    public void Test_BoardController_TargetSlideInY_IsPositionedBelowStatsBar()
    {
        // Arrange
        GameObject ctrlObj = new GameObject("Controller", typeof(RectTransform));
        GameObject boardObj = new GameObject("Board", typeof(RectTransform));
        boardObj.transform.SetParent(ctrlObj.transform, false);

        var bc = ctrlObj.AddComponent<BoardController>();
        bc.center = boardObj.GetComponent<RectTransform>();

        // Assert: Target Y phải chính xác là -540f (ngay dưới PlayerStatsBar)
        Assert.AreEqual(-540f, bc.GetTargetSlideInY(), "Vị trí đích khi trượt bàn cờ lên phải là y = -540f");

        Object.DestroyImmediate(ctrlObj);
    }
}
