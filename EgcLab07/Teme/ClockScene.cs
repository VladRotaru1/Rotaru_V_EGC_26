using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class ClockScene : Scene
{
    private const string ToggleTheme = "ceas: temă zi / noapte";

    private Material _clock = null!;

    // Pornește de la 00:00:00 și avansează cu dt
    private double _clockSeconds = 0;

    // Tranziții Tween (Vector3 = culoare RGB) între tema de zi și cea de noapte
    private bool _nightMode;
    private Tween _faceTween = null!;
    private Tween _rimTween = null!;
    private Tween _markTween = null!;

    // Paleta de zi (identică cu imaginea de referință: crem cald, ramă aurie, marcaje închise)
    private static readonly Vector3 DayFace = new(0.93f, 0.90f, 0.82f);
    private static readonly Vector3 DayRim = new(0.65f, 0.52f, 0.27f);
    private static readonly Vector3 DayMark = new(0.11f, 0.12f, 0.15f);

    // Paleta de noapte
    private static readonly Vector3 NightFace = new(0.10f, 0.12f, 0.17f);
    private static readonly Vector3 NightRim = new(0.45f, 0.37f, 0.22f);
    private static readonly Vector3 NightMark = new(0.88f, 0.90f, 0.94f);

    public override string Name => "tema: ceasul";

    public override IEnumerable<string> ActionNames => new[] { ToggleTheme };

    public override string Status
    {
        get
        {
            int total = (int)Math.Floor(_clockSeconds);
            int h = (total / 3600) % 24;
            int m = (total / 60) % 60;
            int s = total % 60;
            return $"{h:D2}:{m:D2}:{s:D2} | {(_nightMode ? "noapte" : "zi")}";
        }
    }

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 0.0f, 3.2f);
        CameraTarget = Vector3.Zero;

        input.Bind(ToggleTheme, Keys.Space);

        Mesh quad = AddMesh(Shapes.Quad(2.4f, 2.4f));

        // Material transparent: în afara cadranului rotund alfa este 0
        _clock = AddMaterial("ceas", "procedural.vert", "clock.frag")
            .Param("uRimWidth", 0.03f, 0.16f, 0.075f)
            .Param("uTickLength", 0.03f, 0.14f, 0.065f);
        _clock.Transparent = true;

        _faceTween = new Tween(DayFace, DayFace, 0.7f, Easing.EaseInOut);
        _rimTween = new Tween(DayRim, DayRim, 0.7f, Easing.EaseInOut);
        _markTween = new Tween(DayMark, DayMark, 0.7f, Easing.EaseInOut);

        _clock.Uniforms.Set("uFaceColor", DayFace);
        _clock.Uniforms.Set("uRimColor", DayRim);
        _clock.Uniforms.Set("uMarkColor", DayMark);
        _clock.Uniforms.Set("uSecondColor", new Vector3(0.86f, 0.15f, 0.12f));
        _clock.Uniforms.Set("uNightMode", _nightMode);

        UpdateHandUniforms();
        AddObject("ceas", quad, _clock);
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        // Timpul de joc (respectă pauza P și scara timpului [ / ])
        _clockSeconds += dt;

        if (input.WasPressed(ToggleTheme))
        {
            _nightMode = !_nightMode;
            _faceTween.GoTo(_nightMode ? NightFace : DayFace, 0.7f);
            _rimTween.GoTo(_nightMode ? NightRim : DayRim, 0.7f);
            _markTween.GoTo(_nightMode ? NightMark : DayMark, 0.7f);
            _clock.Uniforms.Set("uNightMode", _nightMode);
            ConsolePanel.PrintMessage(_nightMode ? "ceas: temă de noapte" : "ceas: temă de zi");
        }

        _faceTween.Update(dt);
        _rimTween.Update(dt);
        _markTween.Update(dt);

        _clock.Uniforms.Set("uFaceColor", _faceTween.Value);
        _clock.Uniforms.Set("uRimColor", _rimTween.Value);
        _clock.Uniforms.Set("uMarkColor", _markTween.Value);

        UpdateHandUniforms();
    }

    private void UpdateHandUniforms()
    {
        double wholeSec = Math.Floor(_clockSeconds);
        float frac = (float)(_clockSeconds - wholeSec);

        // Secundarul sare o dată pe secundă printr-o mișcare scurtă EaseOut (în primele 0.16 s)
        float jumpT = Math.Clamp(frac / 0.16f, 0.0f, 1.0f);
        float easedJump = 1.0f - (1.0f - jumpT) * (1.0f - jumpT);
        float smoothSec = (float)wholeSec + easedJump;

        float twoPi = MathF.PI * 2.0f;
        float secondAngle = (smoothSec % 60.0f) / 60.0f * twoPi;
        float minuteAngle = ((float)(_clockSeconds / 60.0) % 60.0f) / 60.0f * twoPi;
        float hourAngle = ((float)(_clockSeconds / 3600.0) % 12.0f) / 12.0f * twoPi;

        _clock.Uniforms.Set("uSecondAngle", secondAngle);
        _clock.Uniforms.Set("uMinuteAngle", minuteAngle);
        _clock.Uniforms.Set("uHourAngle", hourAngle);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Ora ceasului   : {Status}";
        yield return $"Temă activă    : {(_nightMode ? "noapte" : "zi")}";
    }
}