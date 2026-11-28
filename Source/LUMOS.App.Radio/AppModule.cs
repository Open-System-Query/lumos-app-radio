using LUMOS.Sdk;
using LUMOS.UI;
using LUMOS.Core;

namespace LUMOS.App.Radio;

public static class AppModule
{
    public static readonly LumosAppManifest Manifest = new(
        Id: "radio",
        DisplayName: "FM Radio",
        Version: "1.0.0",
        Category: "Media",
        BrandHex: "#8C3CB5",
        IconGlyph: LumuiDesignTokens.Glyphs.Broadcast,
        RequiredPermissions: [LumosPermission.HardwareFmRadio, LumosPermission.HardwareAudio]);

    public static void Register() =>
        LumosAppRegistry.Register(Manifest, static (ctx, _) => new LumosRadioApp(ctx));
}
