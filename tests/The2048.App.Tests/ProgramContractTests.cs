using System.Drawing;
using System.Reflection;
using The2048.App;
using Xunit;

namespace The2048.App.Tests;

/// <summary>
/// Reflection contract assertions pinning the modified <c>Program</c> entry point, the public
/// <c>GlobalExceptionHandler</c> type shape and the documented constants introduced or extended
/// by the remediation.
/// </summary>
public class ProgramContractTests
{
    [Fact]
    public void Program_Main_IsStaticInt_WithStaThreadAttribute()
    {
        // Arrange
        Assembly appAssembly = typeof(Renderer).Assembly;
        Type? programType = appAssembly.GetType("The2048.App.Program");

        // Act
        MethodInfo? main = programType?.GetMethod("Main", BindingFlags.Static | BindingFlags.NonPublic);
        MethodInfo? readDebugFlag = programType?.GetMethod("ReadDebugFlag", BindingFlags.Static | BindingFlags.NonPublic);
        MethodInfo? createRandomSource = programType?.GetMethod("CreateRandomSource", BindingFlags.Static | BindingFlags.NonPublic);
        MethodInfo? reportError = programType?.GetMethod("ReportError", BindingFlags.Static | BindingFlags.NonPublic);

        // Assert
        Assert.NotNull(programType);
        Assert.True(programType!.IsAbstract && programType.IsSealed);
        Assert.False(programType.IsPublic);
        Assert.NotNull(main);
        Assert.Equal(typeof(int), main!.ReturnType);
        Assert.NotNull(main.GetCustomAttribute<STAThreadAttribute>());
        Assert.NotNull(readDebugFlag);
        Assert.NotNull(createRandomSource);
        Assert.NotNull(reportError);
    }

    [Fact]
    public void GlobalExceptionHandler_Type_IsPublicSealed()
    {
        // Arrange
        Type type = typeof(GlobalExceptionHandler);

        // Act / Assert
        Assert.True(type.IsPublic);
        Assert.True(type.IsSealed);
    }

    [Fact]
    public void Renderer_ExposesDocumentedGeometry_AsPublicStaticReadOnlyRectangles()
    {
        // Arrange
        string[] names =
        {
            "HudBounds",
            "BoardBounds",
            "GameOverOverlayBounds",
            "ToastBounds",
            "ToastTitleBounds",
            "ToastDescriptionBounds",
            "FooterBounds",
            "ScoreBoxBounds",
            "BestBoxBounds",
        };

        // Act / Assert
        foreach (string name in names)
        {
            FieldInfo? field = typeof(Renderer).GetField(name, BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(field);
            Assert.True(field!.IsInitOnly);
            Assert.Equal(typeof(Rectangle), field.FieldType);
        }
    }

    [Fact]
    public void AnimationState_ExposesDocumentedConstants()
    {
        // Act / Assert
        Assert.Equal(120, AnimationState.MoveAnimationMs);
        Assert.Equal(180, AnimationState.MergePulseMs);
        Assert.Equal(120, AnimationState.SpawnAnimationMs);
        Assert.Equal(400, AnimationState.ScorePopMs);
        Assert.Equal(400, AnimationState.ParticleLifetimeMs);
        Assert.Equal(2500, AnimationState.ToastDurationMs);
        Assert.Equal(300, AnimationState.ToastFadeMs);
    }

    [Fact]
    public void TilePalette_ExposesDocumentedTextColors()
    {
        // Act / Assert
        Assert.Equal(Color.FromArgb(0xFF, 0x24, 0x1F, 0x1B), TilePalette.TextInk);
        Assert.Equal(Color.FromArgb(0xFF, 0xB3, 0x24, 0x3C), TilePalette.ToastBackground);
    }
}
