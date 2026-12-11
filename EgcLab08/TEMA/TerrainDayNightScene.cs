// Varianta B: teren cu ciclu zi-noapte
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class TerrainDayNightScene : Scene
{
    private const string NextTimeOfDayAction = "schimbă ora zilei (tranziție lină)";
    private const string RegenerateTerrainAction = "generează teren nou";

    private const float DayDuration = 45.0f;
    private const float TerrainSize = 18.0f;
    private const int TerrainCells = 128;

    private Material _terrainMaterial = null!;
    private Material _waterMaterial = null!;
    private Material _propMaterial = null!;
    private Material _skyMaterial = null!;

    private Mesh _terrainMesh = null!;
    private Mesh _waterMesh = null!;
    private SceneObject _waterObj = null!;
    private SceneObject _sunMarker = null!;
    private SceneObject _moonMarker = null!;
    private SceneObject _towerObj = null!;
    private SceneObject _beaconObj = null!;

    private float _dayTime = 12.0f;
    private float _tweenStart;
    private float _tweenEnd;
    private float _tweenElapsed;
    private float _tweenDuration;
    private bool _tweenActive;

    private int _seed = 42;
    private float _heightScale = 2.8f;

    private Vector3 _sunDir = new(0.0f, -1.0f, 0.0f);
    private Vector3 _sunColor = Vector3.One;
    private Vector3 _moonDir = new(0.0f, 1.0f, 0.0f);
    private Vector3 _moonColor = new(0.22f, 0.32f, 0.58f);
    private float _ambientFactor = 1.0f;
    private float _sunHeight;

    public override string Name => "tema B: teren zi-noapte";

    public override IEnumerable<string> ActionNames => new[] { NextTimeOfDayAction, RegenerateTerrainAction };

    public override string Status
    {
        get
        {
            float hour = (_dayTime % DayDuration) / DayDuration * 24.0f;
            int h = (int)hour;
            int m = (int)((hour - h) * 60.0f);
            return $"ora {h:00}:{m:00} | seed {_seed}";
        }
    }

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 9.0f, 14.5f);
        CameraTarget = new Vector3(0.0f, 0.5f, 0.0f);

        input.Bind(NextTimeOfDayAction, Keys.C);
        input.Bind(RegenerateTerrainAction, Keys.G);

        _terrainMaterial = AddMaterial("teren", "phong.vert", "terrain.frag")
            .Param("uKa", 0.0f, 1.0f, 0.28f)
            .Param("uKd", 0.0f, 2.0f, 1.05f)
            .Param("uKs", 0.0f, 1.5f, 0.35f)
            .Param("uShininess", 2.0f, 128.0f, 28.0f)
            .Param("uWaterLevel", -0.8f, 0.6f, -0.15f)
            .Param("uSnowLevel", 0.5f, 2.4f, 1.30f);

        _waterMaterial = AddMaterial("apă", "phong.vert", "water.frag");
        _waterMaterial.Transparent = true;

        _propMaterial = AddMaterial("obiecte", "phong.vert", "phong.frag");

        _skyMaterial = new Material("cer", Shaders.Get("background.vert", "sky.frag"));

        _terrainMesh = AddMesh(Shapes.HeightField(TerrainSize, TerrainCells, EvaluateHeight));
        AddObject("teren", _terrainMesh, _terrainMaterial);

        _waterMesh = AddMesh(Shapes.HeightField(TerrainSize, 64, (_, _) => 0.0f));
        _waterObj = AddObject("suprafață apă", _waterMesh, _waterMaterial);
        _waterObj.ShowNormals = false;

        Mesh cubeMesh = AddMesh(Shapes.Cube());
        _towerObj = AddObject("turn observație", cubeMesh, _propMaterial);
        _towerObj.Transform.Scale = new Vector3(0.45f, 2.2f, 0.45f);
        _towerObj.Transform.Rotation = new Vector3(0.0f, 22.0f, 0.0f);
        _towerObj.Tint = new Color4(0.86f, 0.84f, 0.80f, 1.0f);

        _beaconObj = AddObject("baliză", cubeMesh, _propMaterial);
        _beaconObj.Transform.Scale = new Vector3(1.4f, 0.35f, 0.6f);
        _beaconObj.Transform.Rotation = new Vector3(8.0f, -35.0f, -6.0f);
        _beaconObj.Tint = new Color4(0.75f, 0.45f, 0.25f, 1.0f);

        PlacePropsOnTerrain();

        Mesh bodyMesh = AddMesh(Shapes.Sphere(0.38f, 16, 8));
        _sunMarker = AddObject("soare", bodyMesh);
        _sunMarker.ShowNormals = false;

        _moonMarker = AddObject("lună", bodyMesh);
        _moonMarker.ShowNormals = false;

        UpdateCycleState();
    }

    private void PlacePropsOnTerrain()
    {
        float y0 = EvaluateHeight(0.0f, 0.0f);
        _towerObj.Transform.Position = new Vector3(0.0f, y0 + 0.9f, 0.0f);

        float bx = 3.2f;
        float bz = 2.4f;
        float yb = EvaluateHeight(bx, bz);
        _beaconObj.Transform.Position = new Vector3(bx, yb + 0.25f, bz);
    }

    private float EvaluateHeight(float x, float z)
    {
        float nx = x * 0.20f;
        float nz = z * 0.20f;
        float h = Fbm(nx, nz, 5, _seed);
        float ridge = 1.0f - MathF.Abs(Fbm(nx * 1.4f + 3.1f, nz * 1.4f - 1.7f, 3, _seed + 79));
        ridge = ridge * ridge;
        return (h * 0.70f + ridge * 0.45f) * _heightScale - 0.35f;
    }

    private static float Fbm(float x, float z, int octaves, int seed)
    {
        float value = 0.0f;
        float amplitude = 0.5f;
        float frequency = 1.0f;
        for (int i = 0; i < octaves; i++)
        {
            value += amplitude * ValueNoise(x * frequency, z * frequency, seed + i * 101);
            frequency *= 2.05f;
            amplitude *= 0.5f;
        }
        return value;
    }

    private static float ValueNoise(float x, float z, int seed)
    {
        int xi = (int)MathF.Floor(x);
        int zi = (int)MathF.Floor(z);
        float xf = x - xi;
        float zf = z - zi;

        float u = xf * xf * (3.0f - 2.0f * xf);
        float v = zf * zf * (3.0f - 2.0f * zf);

        float n00 = Hash2D(xi, zi, seed);
        float n10 = Hash2D(xi + 1, zi, seed);
        float n01 = Hash2D(xi, zi + 1, seed);
        float n11 = Hash2D(xi + 1, zi + 1, seed);

        float nx0 = MathHelper.Lerp(n00, n10, u);
        float nx1 = MathHelper.Lerp(n01, n11, u);
        return MathHelper.Lerp(nx0, nx1, v) * 2.0f - 1.0f;
    }

    private static float Hash2D(int x, int z, int seed)
    {
        int n = x * 374761393 + z * 668265263 + seed * 1442695041;
        n = (n ^ (n >> 13)) * 1274126177;
        n ^= n >> 16;
        return (n & 0x7fffffff) / (float)0x7fffffff;
    }

    public override void Update(float dt, Input input)
    {
        if (input.WasPressed(NextTimeOfDayAction))
        {
            _tweenStart = _dayTime;
            _tweenEnd = _dayTime + DayDuration * 0.25f;
            _tweenElapsed = 0.0f;
            _tweenDuration = 1.5f;
            _tweenActive = true;
        }

        if (input.WasPressed(RegenerateTerrainAction))
        {
            _seed += 17;
            _terrainMesh = ReplaceMesh(_terrainMesh, Shapes.HeightField(TerrainSize, TerrainCells, EvaluateHeight));
            PlacePropsOnTerrain();
            ConsolePanel.PrintMessage($"teren regenerat (seed = {_seed})");
        }

        if (_tweenActive)
        {
            _tweenElapsed += dt;
            float t = Math.Clamp(_tweenElapsed / _tweenDuration, 0.0f, 1.0f);
            float smooth = t * t * (3.0f - 2.0f * t);
            _dayTime = MathHelper.Lerp(_tweenStart, _tweenEnd, smooth);
            if (t >= 1.0f)
            {
                _dayTime %= DayDuration;
                _tweenActive = false;
            }
        }
        else
        {
            _dayTime = (_dayTime + dt) % DayDuration;
        }

        UpdateCycleState();
        SyncPropUniforms();

        foreach (SceneObject obj in Objects)
        {
            obj.Update(dt);
        }
    }

    private void UpdateCycleState()
    {
        float phase = (_dayTime / DayDuration) * MathHelper.TwoPi - MathHelper.PiOver2;
        _sunHeight = MathF.Sin(phase);
        float sunHoriz = MathF.Cos(phase);

        Vector3 sunPos = new Vector3(sunHoriz * 13.0f, _sunHeight * 11.0f, -4.0f);
        Vector3 moonPos = -sunPos;

        _sunDir = Vector3.Normalize(-sunPos);
        _moonDir = Vector3.Normalize(-moonPos);

        _sunMarker.Transform.Position = sunPos;
        _sunMarker.Visible = _sunHeight > -0.15f;

        _moonMarker.Transform.Position = moonPos;
        _moonMarker.Visible = _sunHeight < 0.15f;

        float dayFactor = Math.Clamp(_sunHeight, 0.0f, 1.0f);
        float horizonFactor = MathF.Exp(-MathF.Pow(_sunHeight * 3.0f, 2.0f));

        Vector3 noonColor = new Vector3(1.0f, 0.97f, 0.92f);
        Vector3 sunsetColor = new Vector3(1.0f, 0.44f, 0.16f);
        Vector3 nightColor = new Vector3(0.14f, 0.20f, 0.38f);

        Vector3 daySky = Vector3.Lerp(sunsetColor, noonColor, MathF.Pow(dayFactor, 0.6f));
        _sunColor = _sunHeight >= 0.0f
            ? Vector3.Lerp(daySky, sunsetColor, horizonFactor * 0.7f)
            : Vector3.Lerp(sunsetColor * 0.35f, nightColor, Math.Clamp(-_sunHeight * 2.5f, 0.0f, 1.0f));

        _ambientFactor = MathHelper.Lerp(0.16f, 1.0f, Math.Clamp(_sunHeight * 1.4f + 0.25f, 0.0f, 1.0f));

        _sunMarker.Tint = new Color4(_sunColor.X, _sunColor.Y, _sunColor.Z, 1.0f);
        _moonMarker.Tint = new Color4(_moonColor.X, _moonColor.Y, _moonColor.Z, 1.0f);

        float waterLevel = _terrainMaterial.Uniforms.Get<float>("uWaterLevel");
        _waterObj.Transform.Position = new Vector3(0.0f, waterLevel, 0.0f);
    }

    private void SyncPropUniforms()
    {
        _propMaterial.Uniforms.Set("uKa", _terrainMaterial.Uniforms.Get<float>("uKa") * _ambientFactor);
        _propMaterial.Uniforms.Set("uKd", _terrainMaterial.Uniforms.Get<float>("uKd"));
        _propMaterial.Uniforms.Set("uKs", _terrainMaterial.Uniforms.Get<float>("uKs"));
        _propMaterial.Uniforms.Set("uShininess", _terrainMaterial.Uniforms.Get<float>("uShininess"));
    }

    public override void SetFrameUniforms(UniformSet frame)
    {
        frame.Set("uLightPos", _sunMarker.Transform.Position);
        frame.Set("uLightColor", _sunColor);
        frame.Set("uAttenuation", new Vector3(1.0f, 0.0f, 0.0f));
        frame.Set("uSunDir", _sunDir);
        frame.Set("uMoonDir", _moonDir);
        frame.Set("uMoonColor", _moonColor);
        frame.Set("uAmbientFactor", _ambientFactor);
        frame.Set("uSunHeight", _sunHeight);
        frame.Set("uWaterLevel", _terrainMaterial.Uniforms.Get<float>("uWaterLevel"));
    }

    public override IEnumerable<string> Describe()
    {
        float hour = (_dayTime % DayDuration) / DayDuration * 24.0f;
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Teren          : {TerrainCells} × {TerrainCells} celule, seed = {_seed}";
        yield return $"Ciclu zi-noapte: ora {hour:0.0} / 24h, factor ambiental = {_ambientFactor:0.00}";
    }

    public void DrawSky(Mesh quad, UniformSet frame)
    {
        _skyMaterial.Shader.Use();
        frame.Apply(_skyMaterial.Shader);
        _skyMaterial.Uniforms.Apply(_skyMaterial.Shader);
        quad.Draw();
    }
}