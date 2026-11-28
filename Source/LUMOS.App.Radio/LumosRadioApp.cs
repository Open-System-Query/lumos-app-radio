using System.Globalization;
using System.Text;
using LUMOS.Sdk;
using LUMOS.UI;
using LUMOS.Core;

namespace LUMOS.App.Radio;

public sealed class LumosRadioApp : ILumosApp
{
    private readonly ILumosAppContext _ctx;
    private String _fmNotice = String.Empty;
    private Boolean _fmSettingsOpen;
    private readonly List<Double> _fmFavorites = [];

    public LumosRadioApp(ILumosAppContext ctx)
    {
        _ctx = ctx;
        LoadFmFavorites();
    }

    public String AppId => AppModule.Manifest.Id;
    public LumosAppManifest Manifest => AppModule.Manifest;

    public Boolean OnHardwareBack()
    {
        if (_fmSettingsOpen) { _fmSettingsOpen = false; return true; }
        return false;
    }

    public void Render(FramebufferCanvas fb, List<HitBox> hits, LiteTheme th, Int32 barH, Int32 navH)
    {
        fb.FillRect(0, 0, fb.Width, fb.Height, th.Bg);
        Int32 pad = LumuiChrome.PagePad(fb);
        Int32 fw = fb.Width - (pad * 2);

        if (_fmSettingsOpen)
        {
            Int32 sy = LumuiChrome.DrawPageHeader(fb, hits, th, barH, "FM RADIO", "Options", LiteAction.RadioToggleSettings, LumuiDesignTokens.Glyphs.ArrowLeft);
            LiteUiPrimitives.DrawToggleRow(fb, hits, th, pad, sy, fw, fb.Sc(58), "Allow without earphones", "Bypass 3.5 mm antenna check", _ctx.FmRadio.AllowWithoutHeadset, LiteAction.FmOverride);
            return;
        }

        Int32 y = LumuiChrome.DrawPageHeader(fb, hits, th, barH, "TUNER", "FM Radio");

        if (!_ctx.System.Permissions.IsGranted(AppId, LumosPermission.HardwareFmRadio))
        {
            DrawPermissionBlocked(fb, hits, th, pad, y, fw, "FM tuner permission is disabled.");
            return;
        }

        FmRadioStatus fm = _ctx.FmRadio.ReadStatus();
        Boolean isFav = IsFmFavorite(fm.FrequencyMhz);

        Int32 dialH = fb.Sc(142);
        fb.FillRect(pad, y, fw, dialH, th.Surface);
        fb.FillRect(pad, y, fb.Sc(4), dialH, fm.IsPoweredOn ? th.Accent : th.Hairline);
        fb.DrawText(pad + fb.Sc(16), y + fb.Sc(58), $"{fm.FrequencyMhz:F1}", fb.Sc(44), 1, th.Ink, fb.Sc(170));
        fb.DrawText(pad + fb.Sc(128), y + fb.Sc(58), "MHz", fb.Sc(15), 1, th.Ink2, fb.Sc(60));
        fb.DrawGlyphCentered(pad + fw - fb.Sc(26), y + fb.Sc(34), fm.EarphoneAntennaConnected ? LumuiDesignTokens.Glyphs.Headphones : LumuiDesignTokens.Glyphs.Broadcast, fb.Sc(18), 3, fm.EarphoneAntennaConnected ? th.Ok : th.Ink2);

        Int32 tx0 = pad + fb.Sc(18);
        Int32 tw = fw - fb.Sc(36);
        Int32 ty = y + fb.Sc(88);
        Int32 majorW = Math.Max(3, fb.Sc(1.5f));
        Int32 minorW = Math.Max(2, fb.Sc(1.0f));
        for (Int32 i = 0; i <= 20; i++)
        {
            Boolean major = i % 5 == 0;
            Int32 lx = tx0 + ((tw * i) / 20);
            Int32 lh = major ? fb.Sc(13) : fb.Sc(7);
            Int32 lw = major ? majorW : minorW;
            fb.FillRect(lx - (lw / 2), ty - (lh / 2), lw, lh, major ? th.Ink : th.Ink2);
        }

        Single ratio = (Single)Math.Clamp((fm.FrequencyMhz - 87.5) / (108.0 - 87.5), 0.0, 1.0);
        Int32 needleX = tx0 + (Int32)(ratio * tw);
        fb.FillRect(needleX - 2, ty - fb.Sc(11), fb.Sc(4), fb.Sc(22), th.Accent);

        String subNote = !String.IsNullOrEmpty(_fmNotice)
            ? _fmNotice
            : (fm.IsPoweredOn ? $"Playing on {_ctx.Audio.ActiveOutputLabel}" : (fm.EarphoneAntennaConnected || _ctx.FmRadio.AllowWithoutHeadset ? "Ready to tune" : "Connect earphones for antenna"));
        fb.DrawText(pad + fb.Sc(16), y + dialH - fb.Sc(14), subNote, fb.Sc(11.5f), 0, !String.IsNullOrEmpty(_fmNotice) ? th.Danger : th.Ink2, fw - fb.Sc(32));
        y += dialH + fb.Sc(12);

        Int32 gap = fb.Sc(8);
        Int32 cw = (fw - (gap * 3)) / 4;
        Int32 ch = fb.Sc(46);
        LiteUiPrimitives.DrawIconButton(fb, hits, pad, y, cw, ch, th.Surface, th.Hairline, th.Ink, LumuiDesignTokens.Glyphs.Backward, fb.Sc(15), 4, LiteAction.FmSeekDown);
        LiteUiPrimitives.DrawButton(fb, hits, pad + cw + gap, y, cw, ch, th.Surface, th.Hairline, th.Ink, "-0.1", fb.Sc(14), 1, LiteAction.FmStepDown);
        LiteUiPrimitives.DrawButton(fb, hits, pad + ((cw + gap) * 2), y, cw, ch, th.Surface, th.Hairline, th.Ink, "+0.1", fb.Sc(14), 1, LiteAction.FmStepUp);
        LiteUiPrimitives.DrawIconButton(fb, hits, pad + ((cw + gap) * 3), y, cw, ch, th.Surface, th.Hairline, th.Ink, LumuiDesignTokens.Glyphs.Forward, fb.Sc(15), 4, LiteAction.FmSeekUp);
        y += ch + fb.Sc(10);

        LumuiChrome.DrawIconLabelButton(fb, hits, pad, y, fw, fb.Sc(46), fm.IsPoweredOn ? th.Ok : th.Accent, 0, FramebufferCanvas.Hex(0xFFFFFF), LumuiDesignTokens.Glyphs.PowerOff, 4, fm.IsPoweredOn ? "On" : "Turn on", LiteAction.FmPower);
        y += fb.Sc(62);

        fb.DrawText(pad, y + fb.Sc(12), _fmFavorites.Count > 0 ? "SAVED STATIONS" : "PRESETS", fb.Sc(10), 1, th.InkAccent, fw);
        y += fb.Sc(22);

        List<Double> stations = [.. _fmFavorites];
        Double[] defaults = [92.6, 96.8, 98.9, 100.7, 102.5, 104.2];
        for (Int32 i = 0; i < defaults.Length && stations.Count < 6; i++)
        {
            if (!stations.Exists(s => Math.Abs(s - defaults[i]) < 0.05)) stations.Add(defaults[i]);
        }

        Int32 pw = (fw - (gap * 2)) / 3;
        Int32 ph = fb.Sc(44);
        for (Int32 i = 0; i < stations.Count && i < 6; i++)
        {
            Int32 col = i % 3;
            Int32 row = i / 3;
            Boolean sel = Math.Abs(fm.FrequencyMhz - stations[i]) < 0.05;
            Boolean fav = IsFmFavorite(stations[i]);
            LumuiChrome.DrawIconLabelButton(
                fb, hits, pad + (col * (pw + gap)), y + (row * (ph + gap)), pw, ph,
                sel ? th.Accent : th.Surface, sel ? 0U : th.Hairline, sel ? FramebufferCanvas.Hex(0xFFFFFF) : th.Ink,
                fav ? LumuiDesignTokens.Glyphs.Star : 0, 4,
                $"{stations[i]:F1}", LiteAction.FmPreset, (Int32)Math.Round(stations[i] * 10));
        }

        ReadOnlySpan<LumuiAppBarItem> bar =
        [
            new LumuiAppBarItem(LumuiDesignTokens.Glyphs.Star, isFav ? "Unpin" : "Favorite", LiteAction.RadioToggleFavorite, IsAccent: isFav),
            new LumuiAppBarItem(LumuiDesignTokens.Glyphs.Gear, "Options", LiteAction.RadioToggleSettings)
        ];
        LumuiChrome.DrawBottomAppBar(fb, hits, th, navH, bar);
    }

    public Boolean HandleAction(HitBox hit, Int32 tapX = 0, Int32 tapY = 0)
    {
        _ = tapX;
        _ = tapY;
        switch (hit.Action)
        {
            case LiteAction.PermJumpSettings:
                _ctx.System.RequestLaunchApp("settings:permissions");
                return true;
            case LiteAction.FmPower:
                _fmNotice = String.Empty;
                FmRadioStatus curFm = _ctx.FmRadio.ReadStatus();
                if (!_ctx.FmRadio.SetPower(!curFm.IsPoweredOn) && !curFm.IsPoweredOn) _fmNotice = "Connect 3.5mm earphones or enable override.";
                return true;
            case LiteAction.FmSeekDown: _ctx.FmRadio.Seek(up: false); return true;
            case LiteAction.FmStepDown: _ctx.FmRadio.Step(-0.1); return true;
            case LiteAction.FmStepUp: _ctx.FmRadio.Step(0.1); return true;
            case LiteAction.FmSeekUp: _ctx.FmRadio.Seek(up: true); return true;
            case LiteAction.FmOverride: _ctx.FmRadio.AllowWithoutHeadset = !_ctx.FmRadio.AllowWithoutHeadset; return true;
            case LiteAction.FmPreset: _ctx.FmRadio.Tune(hit.Param / 10.0); return true;
            case LiteAction.RadioToggleSettings: _fmSettingsOpen = !_fmSettingsOpen; return true;
            case LiteAction.RadioToggleFavorite:
                ToggleFmFavorite(_ctx.FmRadio.ReadStatus().FrequencyMhz);
                return true;
            default:
                return false;
        }
    }

    private void LoadFmFavorites()
    {
        _fmFavorites.Clear();
        try
        {
            const String p = "/data/lumos/fm_favorites.cfg";
            if (!File.Exists(p)) return;
            String[] lines = File.ReadAllLines(p, Encoding.UTF8);
            for (Int32 i = 0; i < lines.Length && _fmFavorites.Count < 6; i++)
            {
                if (Double.TryParse(lines[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out Double f) && f is >= 87.5 and <= 108.0)
                {
                    _fmFavorites.Add(Math.Round(f, 1));
                }
            }
        }
        catch { }
    }

    private Boolean IsFmFavorite(Double freq) => _fmFavorites.Exists(f => Math.Abs(f - freq) < 0.05);

    private void ToggleFmFavorite(Double freq)
    {
        Double r = Math.Round(freq, 1);
        Int32 idx = _fmFavorites.FindIndex(f => Math.Abs(f - r) < 0.05);
        if (idx >= 0) _fmFavorites.RemoveAt(idx);
        else
        {
            _fmFavorites.Insert(0, r);
            while (_fmFavorites.Count > 6) _fmFavorites.RemoveAt(_fmFavorites.Count - 1);
        }

        try
        {
            Directory.CreateDirectory("/data/lumos");
            File.WriteAllLines("/data/lumos/fm_favorites.cfg", _fmFavorites.Select(f => f.ToString("F1", CultureInfo.InvariantCulture)));
        }
        catch { }
    }

    private static void DrawPermissionBlocked(FramebufferCanvas fb, List<HitBox> hits, LiteTheme th, Int32 pad, Int32 y, Int32 fw, String message)
    {
        fb.FillRect(pad, y, fw, fb.Sc(136), th.Surface);
        fb.FillRect(pad, y, fb.Sc(4), fb.Sc(136), th.Danger);
        fb.DrawGlyphCentered(pad + fb.Sc(26), y + fb.Sc(30), LumuiDesignTokens.Glyphs.Shield, fb.Sc(18), 3, th.Danger);
        fb.DrawText(pad + fb.Sc(48), y + fb.Sc(36), "Permission required", fb.Sc(16), 1, th.Ink, fw - fb.Sc(60));
        fb.DrawText(pad + fb.Sc(16), y + fb.Sc(66), message, fb.Sc(12.5f), 0, th.Ink2, fw - fb.Sc(32));
        LumuiChrome.DrawIconLabelButton(fb, hits, pad + fb.Sc(16), y + fb.Sc(84), fb.Sc(164), fb.Sc(38), th.Accent, 0, FramebufferCanvas.Hex(0xFFFFFF), LumuiDesignTokens.Glyphs.Gear, 3, "Permissions", LiteAction.PermJumpSettings);
    }

    public void Dispose() { }
}
