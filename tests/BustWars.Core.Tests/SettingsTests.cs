using BustWars.Core.Settings;

namespace BustWars.Core.Tests;

public class SettingsTests
{
    [Fact]
    public void Defaults_are_already_valid()
    {
        var s = new GameSettings();
        s.Sanitize();
        Assert.Equal(2f, s.sensitivity);
        Assert.Equal(90f, s.fov);
        Assert.Equal(1, s.graphicsQuality);
        Assert.Equal(1f, s.volumeSfx);
        Assert.Equal(1f, s.volumeMusic);
        Assert.Equal(1f, s.volumeBustus);
        Assert.Equal("", s.language);
        Assert.Equal(1f, s.CameraEffects);
    }

    [Fact]
    public void Sanitize_brings_bad_values_back_into_range()
    {
        var s = new GameSettings
        {
            sensitivity = 50f, fov = float.NaN, volumeMaster = -1f,
            volumeSfx = 3f, volumeMusic = float.NaN, volumeBustus = -0.5f,
            graphicsQuality = 9, language = "de", bindings = null!
        };
        s.Sanitize();
        Assert.Equal(GameSettings.MaxSensitivity, s.sensitivity);
        Assert.Equal(90f, s.fov);
        Assert.Equal(0f, s.volumeMaster);
        Assert.Equal(1f, s.volumeSfx);
        Assert.Equal(1f, s.volumeMusic);
        Assert.Equal(0f, s.volumeBustus);
        Assert.Equal(GameSettings.QualityLevels - 1, s.graphicsQuality);
        Assert.Equal("", s.language);
        Assert.Equal("", s.bindings);
    }

    [Fact]
    public void Language_button_cycles_through_every_choice()
    {
        Assert.Equal("fr", GameSettings.NextLanguage(""));
        Assert.Equal("en", GameSettings.NextLanguage("fr"));
        Assert.Equal("", GameSettings.NextLanguage("en"));
        Assert.Equal("fr", GameSettings.NextLanguage("xx")); // unknown counts as automatic
    }

    [Fact]
    public void Reducing_camera_effects_turns_them_off()
    {
        var s = new GameSettings { reduceCameraEffects = true };
        Assert.Equal(0f, s.CameraEffects);
    }
}
