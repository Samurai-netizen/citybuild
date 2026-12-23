#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Life;
using CityBuilder.Client.Presentation.Moments;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Map;
using CityBuilder.Simulation.State;
using UnityEngine;

namespace CityBuilder.Client.Presentation.City
{
    /// <summary>
    /// The city's place in the scene: the camera and the sun and moon lights, made from code as soon as the object exists (so the screen is cleared even
    /// before the server answers), and, once <see cref="ShowGrid"/> is called with the grid size from the content's rules, the ground
    /// tiles, the camera controls and the tile selection, and, with <see cref="ShowCity"/>, the buildings, and, with <see cref="ShowGhosts"/>, the
    /// translucent buildings of commands on their way. A thin component: the logic is in
    /// <see cref="CityCameraModel"/>, <see cref="CityCameraRig"/>, <see cref="CityInputReader"/>, <see cref="TileSelection"/>,
    /// <see cref="GroundTiles"/>, <see cref="CityView"/> and <see cref="PlacementGhosts"/>. <c>GameRoot</c> creates it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CityWorld : MonoBehaviour
    {
        /// <summary>The ground, or null before <see cref="ShowGrid"/>.</summary>
        private GroundTiles? _ground;

        /// <summary>The mist over closed land (M1-03); null before <see cref="ShowGrid"/>.</summary>
        private MistView? _mist;

        /// <summary>The input reader, or null before <see cref="ShowGrid"/>.</summary>
        private CityInputReader? _input;

        /// <summary>The building views, or null before <see cref="ShowGrid"/>.</summary>
        private CityView? _buildings;

        /// <summary>The placed decorations (M1-06); null before <see cref="ShowGrid"/>.</summary>
        private DecorationViews? _decorations;

        /// <summary>The pending-building ghosts, or null before <see cref="ShowGrid"/>.</summary>
        private PlacementGhosts? _ghosts;

        /// <summary>The caravan's cart beside the Trading Post (M1-05), or null before <see cref="ShowGrid"/>.</summary>
        private CaravanMarker? _caravan;

        /// <summary>The couriers and trip workers, or null before the first city with its content (CR-0008-T2 part D).</summary>
        private CityWalkers? _walkers;

        /// <summary>Zero-allocation pooled billboard FX emitter (M1-08 part B).</summary>
        private BillboardFxPool? _fx;

        /// <summary>Short rise animation controller for newly finished buildings (M1-08 part B).</summary>
        private readonly ConstructionRiseMotion _riseMotion = new ConstructionRiseMotion();

        /// <summary>Directional sun light created in <c>Awake</c> and driven by <see cref="_dayNight"/>.</summary>
        private Light? _sun;

        /// <summary>Elapsed-time day/night light cycle controller.</summary>
        private DayNightLightCycle? _dayNight;

        /// <summary>Ambient villagers, animals, and birds view (M1-08 part C).</summary>
        private AmbientLifeView? _ambientLife;

        /// <summary>Subtle water shimmer and drifting leaf breeze view (M1-08 part C).</summary>
        private WaterAndBreezeLifeView? _waterAndBreeze;

        /// <summary>The clock of the last city shown, used for the walkers when <see cref="DisplayNow"/> is not set.</summary>
        private long _shownClock;

        /// <summary>
        /// Tells whether a screen position (pixels, origin bottom left) is over the UI, so a press there is the UI's and not the ground's; set by
        /// <c>GameRoot</c> once the UI exists. Read when the pointer is pressed, so setting it after <see cref="ShowGrid"/> works. Null: no UI.
        /// </summary>
        public Func<Vector2, bool>? IsPointerOverUi { get; set; }

        /// <summary>Whether a connection screen suspends town gestures, including a press already in progress.</summary>
        public Func<bool>? IsInputBlocked { get; set; }

        /// <summary>
        /// The display city clock in seconds with its fraction, which places the walkers between their departure and arrival (set by <c>GameRoot</c>
        /// from <c>DisplayClock.PreciseNow</c>). Null: the whole-second clock of the city shown.
        /// </summary>
        public Func<double>? DisplayNow { get; set; }

        /// <summary>The camera that shows the city; made in <c>Awake</c>.</summary>
        public Camera Camera { get; private set; } = null!;

        /// <summary>The camera controls; null before <see cref="ShowGrid"/>.</summary>
        public CityCameraRig? Rig { get; private set; }

        /// <summary>The hovered and selected tile; null before <see cref="ShowGrid"/>.</summary>
        public TileSelection? Selection { get; private set; }

        /// <summary>The grid shown; null before <see cref="ShowGrid"/>.</summary>
        public CityGrid? Grid { get; private set; }

        /// <summary>The ground tiles; null before <see cref="ShowGrid"/>.</summary>
        public GroundTiles? Ground => _ground;

        /// <summary>The building views; null before <see cref="ShowGrid"/>.</summary>
        public CityView? Buildings => _buildings;

        /// <summary>The placed decorations' objects (M1-06); null before <see cref="ShowGrid"/>.</summary>
        public DecorationViews? Decorations => _decorations;

        /// <summary>The ghosts of buildings on their way; null before <see cref="ShowGrid"/>.</summary>
        public PlacementGhosts? Ghosts => _ghosts;

        /// <summary>The walkers on the map; null until <see cref="ShowCity"/> got the content.</summary>
        public CityWalkers? Walkers => _walkers;

        /// <summary>The directional sun light; created in <c>Awake</c>.</summary>
        public Light? Sun => _sun;

        /// <summary>Unity calls it once, right after the component is created: it makes the camera and the two celestial lights.</summary>
        private void Awake()
        {
            var cameraObject = new GameObject("City Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(transform, false);
            Camera = cameraObject.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.fieldOfView = CityCameraModel.FieldOfViewDegrees;
            Camera.nearClipPlane = 0.3f;
            Camera.farClipPlane = 200f;

            Light sun = CreateDirectionalLight("Sun");
            _sun = sun;
            _dayNight = new DayNightLightCycle(Camera, sun, CreateDirectionalLight("Moon"), Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>Creates a realtime directional light that can cast building shadows on the town.</summary>
        private Light CreateDirectionalLight(string name)
        {
            var lightObject = new GameObject(name);
            lightObject.transform.SetParent(transform, false);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            return light;
        }

        /// <summary>Whether the camera has framed the initial surveyed land on this grid.</summary>
        private bool _framed;

        /// <summary>
        /// Builds the ground, the selection, the camera controls and the (empty) building views for a grid, and frames the camera on it.
        /// Calling it again replaces the earlier ground and buildings (a new city size); <see cref="ShowCity"/> then fills the buildings.
        /// </summary>
        /// <remarks>The sunlight mask covers the full grid and keeps its elapsed-time phase when the grid changes.</remarks>
        /// <param name="grid">The grid from the content's rules.</param>
        /// <param name="map">The content's map, whose terrain the ground shows (M1-03); null when every tile is grass.</param>
        public void ShowGrid(CityGrid grid, MapDefinition? map = null)
        {
            _ground?.Destroy();
            _mist?.Destroy();
            _buildings?.Destroy();
            _decorations?.Destroy();
            _ghosts?.Destroy();
            _caravan?.Destroy();
            _walkers?.Destroy();
            _walkers = null;
            _ambientLife?.Destroy();
            _waterAndBreeze?.Destroy();
            _fx?.Destroy();
            _fx = new BillboardFxPool(transform, MomentConfig.Default.FxPoolSize);
            _riseMotion.Clear();
            _framed = false;
            Grid = grid;
            _dayNight?.SetCloudShadowBounds(grid.WorldSize, Time.realtimeSinceStartupAsDouble);
            Selection = new TileSelection(grid);
            _ground = new GroundTiles(grid, Selection, transform, map);
            _ground.Root.SetActive(map == null);
            _mist = new MistView(grid, transform);
            _buildings = new CityView(grid, transform, Camera.transform);
            _decorations = new DecorationViews(grid, transform);
            _ghosts = new PlacementGhosts(grid, transform);
            _caravan = new CaravanMarker(grid, transform);
            _ambientLife = new AmbientLifeView(grid, transform);
            _waterAndBreeze = new WaterAndBreezeLifeView(grid, transform);
            Rig = new CityCameraRig(Camera, grid, Selection);
            _input = new CityInputReader(Rig, Screen.dpi, position => IsPointerOverUi != null && IsPointerOverUi(position));
        }

        /// <summary>Makes the building and road views match a city (<see cref="CityView.Show"/>, <see cref="GroundTiles.ShowRoads"/>). Does nothing before <see cref="ShowGrid"/>.</summary>
        /// <param name="city">The displayed city.</param>
        /// <param name="content">The game content, which the building statuses need; null shows no status.</param>
        public void ShowCity(CityState city, GameContent? content = null)
        {
            _ground?.ShowRoads(city.Roads);
            _buildings?.Show(city, content);
            _decorations?.Show(city);
            _shownClock = city.Clock;
            if (_walkers == null && content != null && _buildings != null)
            {
                _walkers = new CityWalkers(transform, content);
            }

            _walkers?.Show(city);
            _ambientLife?.Show(city, content);
            _waterAndBreeze?.Show(city, content);
            if (content != null && _mist != null && _mist.Show(city, content))
            {
                FollowOpenLand(city, content);
            }
        }

        /// <summary>
        /// The open land changed, or is shown for the first time (M1-03): the mist follows it (<see cref="MistView"/>, lifting where land
        /// opened), and the camera's limits become the open land's rectangle
        /// (<see cref="CameraLimits"/>); the first time the camera also frames it, later it only widens, so the view does not jump.
        /// </summary>
        /// <param name="city">The displayed city.</param>
        /// <param name="content">The game content with the map.</param>
        private void FollowOpenLand(CityState city, GameContent content)
        {
            _ground!.ShowOpenLand(_mist!);
            if (Rig == null)
            {
                return;
            }

            Rig.Model.SetLimits(CameraLimits.Of(city, content));
            if (!_framed)
            {
                _framed = true;
                Rig.Model.Frame(Camera.aspect);
            }

            Rig.Apply();
        }

        /// <summary>Paints the tiles green or red by their hints, or gives them their ground colour back (<see cref="GroundTiles.ShowHints"/>). Does nothing before <see cref="ShowGrid"/>.</summary>
        /// <param name="hints">One hint per tile, row by row, or null to show none.</param>
        public void ShowHints(TileHint[]? hints)
        {
            _ground?.ShowHints(hints);
        }

        /// <summary>Draws a preview path across the ground (<see cref="GroundTiles.ShowPath"/>), or clears it for null (CR-0008). Does nothing before <see cref="ShowGrid"/>.</summary>
        /// <param name="steps">The tile steps from <see cref="PathFinder.Route"/>, or null to clear.</param>
        public void ShowPath(IReadOnlyList<(int X, int Y)>? steps)
        {
            _ground?.ShowPath(steps);
        }

        /// <summary>Shows the see-through roads the player is about to build (<see cref="GroundTiles.ShowRoadPreview"/>), or clears them for null (CR-0008-T3). Does nothing before <see cref="ShowGrid"/>.</summary>
        /// <param name="tiles">The picked road tiles, or null to clear.</param>
        public void ShowRoadPreview(IReadOnlyList<(int X, int Y)>? tiles)
        {
            _ground?.ShowRoadPreview(tiles);
        }

        /// <summary>Makes the ghosts match the commands on their way (<see cref="PlacementGhosts.Show"/>). Does nothing before <see cref="ShowGrid"/>.</summary>
        /// <param name="pending">The command sender's pending commands.</param>
        /// <param name="era">The city's era.</param>
        public void ShowGhosts(IReadOnlyList<PendingCommand> pending, int era)
        {
            _ghosts?.Show(pending, era);
        }

        /// <summary>Puts the caravan's cart on a tile, or takes it away for null (<see cref="CaravanMarker.Show"/>, M1-05). Does nothing before <see cref="ShowGrid"/>.</summary>
        /// <param name="tile">The tile from <see cref="CaravanMarker.TileFor"/>.</param>
        public void ShowCaravan((int X, int Y)? tile)
        {
            _caravan?.Show(tile);
        }

        /// <summary>Plays a rise animation and dust/sparkle burst when a building finishes constructing or upgrading (M1-08 part B).</summary>
        /// <param name="buildingId">Finished building id.</param>
        /// <param name="isUpgrade">True when an upgrade completed, false for initial construction.</param>
        public void CelebrateBuildingFinished(int buildingId, bool isUpgrade)
        {
            if (_buildings == null || !_buildings.TryGetView(buildingId, out BuildingView? view) || view == null)
            {
                return;
            }

            _riseMotion.StartRise(view, (float)MomentConfig.Default.ConstructionRiseDurationSeconds);
            Vector3 pos = view.transform.position;
            _fx?.EmitConstructionDust(pos);
            if (isUpgrade)
            {
                _fx?.EmitCelebrationSparkle(pos);
            }
        }

        /// <summary>Emits a work/reward burst of <paramref name="kind"/> at <paramref name="worldPosition"/> (M1-08 part B).</summary>
        /// <param name="kind">FX texture kind.</param>
        /// <param name="worldPosition">World-space origin.</param>
        public void EmitBurst(FxTextureKind kind, Vector3 worldPosition)
        {
            _fx?.EmitWorkChips(worldPosition, kind);
        }

        /// <summary>Unity calls it every frame: the player's input moves the camera and the selection.</summary>
        private void Update()
        {
            _input?.Tick(IsInputBlocked?.Invoke() == true);
            _walkers?.Tick(Time.deltaTime, DisplayNow != null ? DisplayNow() : _shownClock);
            _mist?.Tick(Time.deltaTime);
            _riseMotion.Tick(Time.deltaTime);
            _fx?.Tick(Time.deltaTime, Camera != null ? Camera.transform : null);
            _ambientLife?.Tick(Time.deltaTime);
            _waterAndBreeze?.Tick(Time.deltaTime, _fx);
            _dayNight?.Tick(Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>Restores the scene lighting and releases the city's visuals when Unity destroys the world.</summary>
        private void OnDestroy()
        {
            _dayNight?.RestoreSceneLighting();
            _ground?.Destroy();
            _mist?.Destroy();
            _buildings?.Destroy();
            _decorations?.Destroy();
            _ghosts?.Destroy();
            _caravan?.Destroy();
            _walkers?.Destroy();
            _ambientLife?.Destroy();
            _waterAndBreeze?.Destroy();
            _fx?.Destroy();
            _riseMotion.Clear();
        }
    }
}
