using NUnit.Framework;
using UnityEngine;

[TestFixture]
public class CombatBackgroundScrollerTests
{
    private GameObject _testObject;
    private CombatBackgroundScroller _scroller;

    [SetUp]
    public void SetUp()
    {
        _testObject = new GameObject("TestBackground");
        _testObject.transform.localPosition = new Vector3(0f, 1f, 0f);
        _scroller = _testObject.AddComponent<CombatBackgroundScroller>();
        _scroller.SetStartLocalPosition(_testObject.transform.localPosition);
    }

    [TearDown]
    public void TearDown()
    {
        if (_testObject != null)
        {
            Object.DestroyImmediate(_testObject);
        }
    }

    [Test]
    public void CombatBackgroundScroller_InitializesWithCorrectDefaults_DirectionIsOppositeToMonster()
    {
        // Arrange & Act
        Vector2 dir = _scroller.EffectiveDirection;

        // Assert - Hướng mặc định phải là sang trái (Vector2.left = (-1, 0)), ngược chiều quái (+X)
        Assert.AreEqual(-1f, dir.x, 0.001f);
        Assert.AreEqual(0f, dir.y, 0.001f);
    }

    [Test]
    public void CombatBackgroundScroller_WhenInvertDirectionSet_InvertsDirection()
    {
        // Arrange
        _scroller.SetInvertDirection(true);

        // Act
        Vector2 dir = _scroller.EffectiveDirection;

        // Assert - Sau khi đảo chiều thì hướng phải sang phải (Vector2.right = (1, 0))
        Assert.AreEqual(1f, dir.x, 0.001f);
        Assert.AreEqual(0f, dir.y, 0.001f);
    }

    [Test]
    public void CombatBackgroundScroller_SpeedMultiplier_ScalesEffectiveSpeed()
    {
        // Arrange
        float initialSpeed = _scroller.CurrentSpeed;

        // Act
        _scroller.SetSpeedMultiplier(2.5f);

        // Assert
        Assert.AreEqual(initialSpeed * 2.5f, _scroller.CurrentSpeed, 0.001f);
    }

    [Test]
    public void CombatBackgroundScroller_ManualOverride_ControlsScrollingState()
    {
        // Arrange & Act
        _scroller.SetManualOverride(true, false);

        // Assert
        Assert.IsFalse(_scroller.IsActive);

        // Act
        _scroller.SetManualOverride(true, true);

        // Assert
        Assert.IsTrue(_scroller.IsActive);
    }

    [Test]
    public void CombatBackgroundScroller_ResetPosition_RestoresStartPosition()
    {
        // Arrange
        Vector3 initialPos = _testObject.transform.localPosition;
        _testObject.transform.localPosition = new Vector3(99f, 99f, 99f);

        // Act
        _scroller.ResetPosition();

        // Assert
        Assert.AreEqual(initialPos.x, _testObject.transform.localPosition.x, 0.001f);
        Assert.AreEqual(initialPos.y, _testObject.transform.localPosition.y, 0.001f);
        Assert.AreEqual(initialPos.z, _testObject.transform.localPosition.z, 0.001f);
        Assert.AreEqual(0f, _scroller.AccumulatedDistance, 0.001f);
    }

    [Test]
    public void CombatBackgroundScroller_ApplyBackgroundSprite_SetsSimpleModeAndUpdatesWidthAndClone()
    {
        // Arrange
        GameObject parentObj = new GameObject("TestParent");
        Texture2D tex = new Texture2D(4096, 1835, TextureFormat.Alpha8, false);
        Sprite wideSprite = Sprite.Create(tex, new Rect(0, 0, 4096, 1835), new Vector2(0.5f, 0.5f), 100f);

        try
        {
            _testObject.transform.SetParent(parentObj.transform, false);
            _testObject.transform.localScale = new Vector3(5.15308f, 5.15308f, 1f);
            _testObject.transform.localPosition = new Vector3(73.638f, 0.6539f, 0f);
            SpriteRenderer sr = _testObject.AddComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(4.5619f, 9.4559f);

            _scroller.SetStartLocalPosition(_testObject.transform.localPosition);
            _scroller.SetWrapAnchorLocalX(-5.693f);

            // Act
            _scroller.InitializeBackground();
            _scroller.ApplyBackgroundSprite(wideSprite);

            // Assert
            float expectedWidth = (4096f / 100f) * 5.15308f;
            Assert.That(sr.drawMode, Is.EqualTo(SpriteDrawMode.Simple));
            Assert.That(sr.sprite, Is.SameAs(wideSprite));
            Assert.That(_scroller.BackgroundWidth, Is.EqualTo(expectedWidth).Within(0.01f));
            Assert.That(_scroller.ClonePiece, Is.Not.Null);

            SpriteRenderer cloneSr = _scroller.ClonePiece.GetComponent<SpriteRenderer>();
            Assert.That(cloneSr, Is.Not.Null);
            Assert.That(cloneSr.drawMode, Is.EqualTo(SpriteDrawMode.Simple));
            Assert.That(cloneSr.sprite, Is.SameAs(wideSprite));

            // Vì startPos.x (+73.638) > wrapAnchor (-5.693), clone phải đứng bên TRÁI để che kín mép trái camera
            Assert.That(_scroller.ClonePiece.localPosition.x, Is.EqualTo(73.638f - expectedWidth).Within(0.01f));
        }
        finally
        {
            Object.DestroyImmediate(wideSprite);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(parentObj);
        }
    }

    [Test]
    public void CombatBackgroundScroller_SeamlessWrap_WrapsLeftPieceAheadWithoutGap()
    {
        // Arrange
        GameObject parentObj = new GameObject("TestParentWrap");
        Texture2D tex = new Texture2D(4096, 1835, TextureFormat.Alpha8, false);
        Sprite wideSprite = Sprite.Create(tex, new Rect(0, 0, 4096, 1835), new Vector2(0.5f, 0.5f), 100f);

        try
        {
            _testObject.transform.SetParent(parentObj.transform, false);
            _testObject.transform.localScale = new Vector3(5.15308f, 5.15308f, 1f);
            _testObject.transform.localPosition = new Vector3(73.638f, 0.6539f, 0f);
            _testObject.AddComponent<SpriteRenderer>();

            _scroller.SetStartLocalPosition(_testObject.transform.localPosition);
            _scroller.SetWrapAnchorLocalX(-5.693f);
            _scroller.ApplyBackgroundSprite(wideSprite);
            _scroller.InitializeBackground();

            float width = _scroller.BackgroundWidth;
            // Đặt clone chạm ngay ngưỡng bọc mép trái (-5.693 - width), mảnh chính đang ở +width bên phải
            _scroller.ClonePiece.localPosition = new Vector3(-5.693f - width + 0.01f, 0.6539f, 0f);
            _testObject.transform.localPosition = new Vector3(-5.693f + 0.01f, 0.6539f, 0f);
            _scroller.SetManualOverride(true, true);

            // Act
            _scroller.StepScroll(0.05f);

            // Assert - Clone vượt qua ngưỡng trái phải nhảy sang phải ngay liền kề mảnh chính
            Assert.That(
                _scroller.ClonePiece.localPosition.x,
                Is.EqualTo(_testObject.transform.localPosition.x + width).Within(0.01f)
            );
            // Không tồn tại khe hở: mảnh chính + clone luôn phủ trọn anchor -5.693
            Assert.That(_testObject.transform.localPosition.x - width * 0.5f, Is.LessThan(-5.693f));
            Assert.That(_scroller.ClonePiece.localPosition.x + width * 0.5f, Is.GreaterThan(-5.693f));
        }
        finally
        {
            Object.DestroyImmediate(wideSprite);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(parentObj);
        }
    }
}
