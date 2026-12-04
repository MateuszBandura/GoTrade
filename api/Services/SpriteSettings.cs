namespace api.Services;

// Where sprite files live - the importer writes them, Program.cs serves them under /sprites.
//   Sprites/manual  committed, added by hand, same names as pogo_assets - wins over pogo
//   Sprites/pogo    gitignored, downloaded by the importer from PokeMiners/pogo_assets
// Not in wwwroot on purpose: the Web SDK treats wwwroot as build input (static web assets),
// and ~2.7k downloaded PNGs have no business being processed on every build.
public static class SpriteSettings
{
    public const string RequestPath = "/sprites";

    public static string ManualDir(string contentRoot) => Path.Combine(contentRoot, "Sprites", "manual");

    public static string PogoDir(string contentRoot) => Path.Combine(contentRoot, "Sprites", "pogo");
}
