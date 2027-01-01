using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Everything that makes one track different from another: its shape, its palette and which
    /// decorations and obstacles get scattered along it.
    /// </summary>
    public class TrackDefinition
    {
        public string Name = "Track";
        public string Tagline = "";
        public TrackTheme Theme = TrackTheme.SunnyMeadow;
        public VehicleType Vehicle = VehicleType.Car;
        public Vector3[] ControlPoints;
        public int RelayIndex = -1;
        public bool AuthoredStart;
        internal int FinishControl = -1;
        internal int FinishPoint = -1;
        public bool CloseGrid;
        public bool NightFactory;
        internal GameObject StreetLights;
        public bool RiverCurrent;
        public bool HasOverpass;
        internal TrackCrossings Crossing;
        public float Width = 14f;
        public int Laps = 3;
        public float WallHeight = 1.0f;

        /// <summary>What the road is made of — drives grip, drag and rumble. See SurfaceProfile.</summary>
        public SurfaceType Surface = SurfaceType.Asphalt;

        public Color Ground = Palette.Grass;
        public Color GroundAlt = Palette.GrassDark;
        public Color Road = Palette.Road;
        public Color EdgeLine = Palette.RoadEdge;
        public Color Curb = Palette.Curb;
        public Color Wall = new Color(0.72f, 0.52f, 0.30f);
        public Color DecorA = new Color(1f, 0.45f, 0.65f);
        public Color DecorB = new Color(1f, 0.92f, 0.35f);
        public Color Sky = Palette.Sky;

        public static TrackDefinition Get(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.CandyCanyon: return CandyCanyon();
                case TrackTheme.RobotFactory: return RobotFactory();
                default: return SunnyMeadow();
            }
        }

        public static TrackTheme[] AllThemes
        {
            get { return new[] { TrackTheme.SunnyMeadow, TrackTheme.CandyCanyon, TrackTheme.RobotFactory }; }
        }

        public static TrackDefinition SunnyMeadowGP()
        {
            var def = SunnyMeadow();
            def.Name = "Sunny Meadow GP";
            def.Tagline = "Reverse the meadow circuit from a tightly packed grid.";
            def.ControlPoints = Reverse(def.ControlPoints);
            def.CloseGrid = true;
            return def;
        }

        public static TrackDefinition CandyCanyonGP()
        {
            var def = CandyCanyon();
            def.Name = "Candy Canyon GP";
            def.Tagline = "Race the figure eight in reverse, over the bridge and back underneath.";
            def.ControlPoints = Reverse(def.ControlPoints);
            return def;
        }

        public static TrackDefinition RobotFactoryGP()
        {
            var def = RobotFactory();
            def.Name = "Robot Factory GP";
            def.Tagline = "Take the fast conveyor lanes on the night shift.";
            def.NightFactory = true;
            def.Sky = new Color(.035f, .065f, .16f);
            def.EdgeLine = new Color(.15f, .93f, 1f);
            return def;
        }

        // CourseLayouts returns a fresh array. Keep the supplied finish line at index zero.
        static Vector3[] Reverse(Vector3[] points)
        {
            System.Array.Reverse(points, 1, points.Length - 1);
            return points;
        }

        static Vector3[] FlatLoop(Vector3[] points, float scale)
        {
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector3(points[i].x * scale, 0, points[i].z * scale);
            return points;
        }

        static Vector3[] SteelLoop()
        {
            // Reconnect opposite pairs of the factory crossing with two rounded turns.
            // Traversing the east lobe backwards keeps both lobes without a junction.
            var p = CourseLayouts.RobotFactory();
            var loop = new System.Collections.Generic.List<Vector3>(p.Length);
            for (int i = 0; i <= 16; i++) loop.Add(p[i]);
            loop.Add(new Vector3(123, 0, 26));
            loop.Add(new Vector3(133, 0, 44));
            loop.Add(new Vector3(149, 0, 56));
            for (int i = 56; i >= 22; i--) loop.Add(p[i]);
            loop.Add(new Vector3(116, 0, 92));
            loop.Add(new Vector3(105, 0, 75));
            loop.Add(new Vector3(88, 0, 64));
            for (int i = 62; i < p.Length; i++) loop.Add(p[i]);
            return FlatLoop(loop.ToArray(), 1f);
        }

        static Vector3[] OuterRidge()
        {
            // Stay on the outer rim. A sloped west link bypasses the entire inner spiral.
            var p = CourseLayouts.EmberRidge();
            var loop = new System.Collections.Generic.List<Vector3>();
            for (int i = 153; i <= 171; i++) loop.Add(p[i]);
            loop.Add(new Vector3(-213, 31, -100));
            loop.Add(new Vector3(-188, 29, -91));
            loop.Add(new Vector3(-165, 26, -77));
            loop.Add(new Vector3(-148, 23, -57));
            loop.Add(new Vector3(-139, 21, -32));
            loop.Add(new Vector3(-137, 20, -14));
            for (int i = 102; i < 153; i++) loop.Add(p[i]);
            return loop.ToArray();
        }

        public static TrackDefinition SunnyMeadow()
        {
            var def = SunnyMeadowTheme();
            def.Width = 17f;
            def.ControlPoints = CourseLayouts.SunnyMeadow();
            def.AuthoredStart = true;
            return def;
        }

        static TrackDefinition SunnyMeadowTheme()
        {
            return new TrackDefinition
            {
                Name = "Sunny Meadow",
                Surface = SurfaceType.Asphalt,
                Tagline = "Rolling hills, wooden fences and friendly jumps.",
                Theme = TrackTheme.SunnyMeadow,
                // Big open-country circuit (~3x the original lap): a long pit straight along the
                // bottom, a climbing right side, a fast back straight and a flowing left return.
                // Collinear runs of control points render as genuine straights.
                Width = 17f,
                Ground = Palette.Grass,
                GroundAlt = Palette.GrassDark,
                Road = new Color(0.36f, 0.37f, 0.44f),
                EdgeLine = Palette.RoadEdge,
                Curb = Palette.Curb,
                Wall = new Color(0.76f, 0.55f, 0.32f),
                DecorA = new Color(1.00f, 0.45f, 0.65f),
                DecorB = new Color(1.00f, 0.92f, 0.35f),
                Sky = Palette.Sky
            };
        }

        public static TrackDefinition CandyCanyon()
        {
            var def = CandyCanyonTheme();
            def.Width = 15f;
            def.ControlPoints = CourseLayouts.CandyCanyon();
            def.AuthoredStart = true;
            def.HasOverpass = true;
            return def;
        }

        static TrackDefinition CandyCanyonTheme()
        {
            return new TrackDefinition
            {
                Name = "Candy Canyon",
                Surface = SurfaceType.Asphalt,
                Tagline = "Chocolate rocks, gumdrop hills and sugar-rush ramps.",
                Theme = TrackTheme.CandyCanyon,
                // Big canyon tour (~3x the original lap): a sugar-rush start straight, a climbing
                // canyon-rim run, a high top straight past the gumdrop peaks and a swooping
                // descent home through gentle esses.
                Width = 14.5f,
                Ground = new Color(0.98f, 0.62f, 0.78f),
                GroundAlt = new Color(0.92f, 0.45f, 0.66f),
                Road = new Color(0.55f, 0.32f, 0.22f),
                EdgeLine = new Color(1f, 0.98f, 0.92f),
                Curb = new Color(0.98f, 0.35f, 0.55f),
                Wall = new Color(0.52f, 0.28f, 0.18f),
                DecorA = new Color(0.55f, 0.90f, 0.95f),
                DecorB = new Color(1.00f, 0.55f, 0.25f),
                Sky = new Color(0.98f, 0.72f, 0.86f)
            };
        }

        /// <summary>Plane race above the meadow: tall translucent border keeps the flock inside.</summary>
        public static TrackDefinition SkyMeadow()
        {
            var def = SunnyMeadowTheme();
            def.Name = "Sky Meadow";
            def.Surface = SurfaceType.Cloud;
            def.Tagline = "Take to the air — bank through the valley in your plane.";
            def.Vehicle = VehicleType.Plane;
            def.WallHeight = 9f;
            def.Width = 19f;                             // three comfortable air lanes
            def.Road = new Color(0.55f, 0.62f, 0.72f);   // faded guide strip below the flight line
            def.ControlPoints = CourseLayouts.SkyMeadow();
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Boat race on a candy-blue waterway boarded with wooden planks.</summary>
        public static TrackDefinition CandyBay()
        {
            var def = CandyCanyonTheme();
            def.Name = "Candy Bay";
            def.Surface = SurfaceType.Water;
            def.Tagline = "Soda-blue water, wooden boardwalks and bobbing boats.";
            def.Vehicle = VehicleType.Boat;
            def.WallHeight = 2.6f;
            def.Width = 17f;                             // three boat lanes
            def.Road = new Color(0.22f, 0.52f, 0.88f);   // the "road" ribbon is the water
            def.EdgeLine = new Color(0.65f, 0.85f, 1f);
            def.Wall = new Color(0.62f, 0.44f, 0.26f);   // boardwalk planks
            def.ControlPoints = FlatLoop(CourseLayouts.PalmCove(), .9f);
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Plane race through the factory gantries.</summary>
        public static TrackDefinition SkyFactory()
        {
            var def = RobotFactoryTheme();
            def.Name = "Sky Factory";
            def.Surface = SurfaceType.Cloud;
            def.Tagline = "Thread your plane between the chimneys.";
            def.Vehicle = VehicleType.Plane;
            def.WallHeight = 9f;
            def.Width = 19f;
            def.Road = new Color(0.30f, 0.33f, 0.40f);
            def.ControlPoints = Reverse(CourseLayouts.SkyMeadow());
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Boat race down a chocolate river.</summary>
        public static TrackDefinition ChocoRapids()
        {
            var def = CandyCanyonTheme();
            def.Name = "Choco Rapids";
            def.Surface = SurfaceType.Water;
            def.Tagline = "Blue rapids between chocolate cliffs.";
            def.Vehicle = VehicleType.Boat;
            def.WallHeight = 2.6f;
            def.Width = 17f;
            def.Road = new Color(0.20f, 0.48f, 0.86f);   // water is always blue
            def.EdgeLine = new Color(0.65f, 0.85f, 1f);
            def.Wall = new Color(0.55f, 0.38f, 0.22f);
            def.RiverCurrent = true;
            def.ControlPoints = FlatLoop(CourseLayouts.CrocCreek(), 1f);
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Motorbike scramble on a narrow dirt loop through the meadow.</summary>
        public static TrackDefinition DirtRally()
        {
            var def = SunnyMeadowTheme();
            def.Name = "Dirt Rally";
            def.Surface = SurfaceType.Dirt;
            def.Tagline = "Kick up dust — a narrow dirt loop built for motorbikes.";
            def.Vehicle = VehicleType.Bike;
            def.Width = 11.5f;                                  // tight: bikes are narrow
            def.Road = new Color(0.55f, 0.40f, 0.24f);          // packed dirt
            def.EdgeLine = new Color(0.82f, 0.72f, 0.52f);      // dusty verge
            def.Curb = new Color(0.68f, 0.50f, 0.30f);
            def.Wall = new Color(0.60f, 0.44f, 0.26f);          // earth berms
            def.ControlPoints = CourseLayouts.PineHollow();
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Motorbike GP around the factory on a tight service road.</summary>
        public static TrackDefinition NeonMotoGP()
        {
            var def = NeonDowntown();
            def.Name = "Neon Moto GP";
            def.Surface = SurfaceType.Asphalt;
            def.Tagline = "Take the downtown turns in reverse under the neon signs.";
            def.Vehicle = VehicleType.Bike;
            def.Width = 11.5f;
            def.EdgeLine = new Color(0.35f, 0.95f, 1.00f);      // neon lane glow
            def.Curb = new Color(0.20f, 0.80f, 1.00f);
            def.ControlPoints = Reverse(CourseLayouts.NeonDowntown());
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Speedboat sprint: a wide-open blue bay with long full-throttle straights.</summary>
        public static TrackDefinition ThunderBay()
        {
            var def = SunnyMeadowTheme();
            def.Name = "Thunder Bay";
            def.Tagline = "Pin the throttle — the fastest hulls on the widest water.";
            def.Vehicle = VehicleType.Speedboat;
            def.Surface = SurfaceType.Water;
            def.Width = 22f;                                    // three fast lanes plus room to slide
            def.WallHeight = 3.2f;
            def.Road = new Color(0.16f, 0.50f, 0.92f);          // deep blue racing water
            def.EdgeLine = new Color(0.72f, 0.90f, 1.00f);
            def.Curb = new Color(0.98f, 0.55f, 0.20f);          // floating marker booms
            def.Wall = new Color(0.62f, 0.44f, 0.26f);
            def.ControlPoints = CourseLayouts.ThunderBay();
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Speedboat grand prix through the candy canyon's flooded gorge.</summary>
        public static TrackDefinition SugarSprint()
        {
            var def = CandyCanyonTheme();
            def.Name = "Sugar Sprint";
            def.Tagline = "Wide open throttle between the syrup cliffs.";
            def.Vehicle = VehicleType.Speedboat;
            def.Surface = SurfaceType.Water;
            def.Width = 21f;
            def.WallHeight = 3.2f;
            def.Road = new Color(0.18f, 0.54f, 0.94f);
            def.EdgeLine = new Color(0.80f, 0.94f, 1.00f);
            def.Curb = new Color(0.98f, 0.35f, 0.55f);
            def.Wall = new Color(0.52f, 0.28f, 0.18f);
            def.ControlPoints = Reverse(CourseLayouts.ThunderBay());
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Tank battle-race across the meadow: three wide lanes, guns free.</summary>
        public static TrackDefinition IronValley()
        {
            var def = SunnyMeadowTheme();
            def.Name = "Iron Valley";
            def.Tagline = "Three lanes of armour. Shoot your way to the front.";
            def.Vehicle = VehicleType.Tank;
            def.Surface = SurfaceType.Dirt;
            def.Width = 20f;                                    // three tank-wide lanes
            def.WallHeight = 2.4f;
            def.Road = new Color(0.46f, 0.40f, 0.28f);          // churned track
            def.EdgeLine = new Color(0.88f, 0.84f, 0.62f);
            def.Curb = new Color(0.55f, 0.58f, 0.32f);
            def.Wall = new Color(0.42f, 0.44f, 0.34f);          // sandbag revetments
            def.ControlPoints = CourseLayouts.HarvestFields();
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Tank race through the factory: steel decking and three lanes of shooting.</summary>
        public static TrackDefinition SteelYard()
        {
            var def = RobotFactoryTheme();
            def.Name = "Steel Yard";
            def.Tagline = "Armour on steel plate — keep the turret busy.";
            def.Vehicle = VehicleType.Tank;
            def.Surface = SurfaceType.Metal;
            def.Width = 24f;
            def.WallHeight = 2.6f;
            def.Curb = new Color(0.95f, 0.62f, 0.12f);
            def.ControlPoints = SteelLoop();
            def.AuthoredStart = true;
            return def;
        }

        /// <summary>Tank race over volcanic rock — the roughest ride in the game.</summary>
        public static TrackDefinition AshBattalion()
        {
            var def = EmberRidgeTheme();
            def.Name = "Ash Battalion";
            def.Tagline = "Heavy armour over broken lava rock.";
            def.Vehicle = VehicleType.Tank;
            def.Surface = SurfaceType.Rock;
            def.Width = 24f;
            def.WallHeight = 2.6f;
            def.ControlPoints = OuterRidge();
            def.AuthoredStart = true;
            return def;
        }

        // ============ Phase 8 environments ============================================
        /// <summary>Lava pools and black rock — mind the rumble strips.</summary>
        public static TrackDefinition EmberRidge()
        {
            var def = EmberRidgeTheme();
            def.Width = 15f;
            def.ControlPoints = CourseLayouts.EmberRidge();
            def.AuthoredStart = true;
            return def;
        }

        static TrackDefinition EmberRidgeTheme()
        {
            return new TrackDefinition
            {
                Name = "Ember Ridge",
                Tagline = "Lava pools and black rock — mind the rumble strips.",
                Theme = TrackTheme.Volcano,
                Surface = SurfaceType.Rock,
                Width = 16.0f,
                WallHeight = 2.2f,
                Ground = new Color(0.22f, 0.16f, 0.16f),
                GroundAlt = new Color(0.16f, 0.12f, 0.13f),
                Road = new Color(0.24f, 0.21f, 0.24f),
                EdgeLine = new Color(1.00f, 0.55f, 0.15f),
                Curb = new Color(1.00f, 0.35f, 0.10f),
                Wall = new Color(0.30f, 0.24f, 0.24f),
                DecorA = new Color(1.00f, 0.45f, 0.10f),
                DecorB = new Color(1.00f, 0.75f, 0.20f),
                Sky = new Color(0.42f, 0.20f, 0.22f)
            };
        }

        /// <summary>Loose dirt under a giant pine canopy.</summary>
        public static TrackDefinition PineHollow()
        {
            return new TrackDefinition
            {
                Name = "Pine Hollow",
                Tagline = "Loose dirt under a giant pine canopy.",
                Theme = TrackTheme.Forest,
                Surface = SurfaceType.Dirt,
                Width = 11.5f,
                WallHeight = 1.6f,
                AuthoredStart = true,
                ControlPoints = CourseLayouts.PineHollow(),
                Ground = new Color(0.24f, 0.52f, 0.26f),
                GroundAlt = new Color(0.18f, 0.42f, 0.22f),
                Road = new Color(0.42f, 0.32f, 0.22f),
                EdgeLine = new Color(0.90f, 0.88f, 0.72f),
                Curb = new Color(0.55f, 0.42f, 0.24f),
                Wall = new Color(0.36f, 0.26f, 0.16f),
                DecorA = new Color(0.95f, 0.85f, 0.35f),
                DecorB = new Color(0.90f, 0.45f, 0.55f),
                Sky = new Color(0.62f, 0.82f, 0.92f)
            };
        }

        /// <summary>Deep sand ploughs at your wheels between the dunes.</summary>
        public static TrackDefinition SunDunes()
        {
            return new TrackDefinition
            {
                Name = "Sun Dunes",
                Tagline = "Deep sand ploughs at your wheels between the dunes.",
                Theme = TrackTheme.Dunes,
                Surface = SurfaceType.Sand,
                Width = 26f,
                WallHeight = 1.4f,
                AuthoredStart = true,
                ControlPoints = CourseLayouts.SunDunes(),
                Ground = new Color(0.93f, 0.82f, 0.55f),
                GroundAlt = new Color(0.85f, 0.72f, 0.45f),
                Road = new Color(0.78f, 0.66f, 0.42f),
                EdgeLine = new Color(1.00f, 0.96f, 0.82f),
                Curb = new Color(0.95f, 0.62f, 0.25f),
                Wall = new Color(0.80f, 0.56f, 0.32f),
                DecorA = new Color(0.30f, 0.65f, 0.35f),
                DecorB = new Color(0.95f, 0.55f, 0.25f),
                Sky = new Color(0.98f, 0.82f, 0.55f)
            };
        }

        /// <summary>Grass, hay bales and long farm straights.</summary>
        public static TrackDefinition HarvestFields()
        {
            return new TrackDefinition
            {
                Name = "Harvest Fields",
                Tagline = "Grass, hay bales and long farm straights.",
                Theme = TrackTheme.Farm,
                Surface = SurfaceType.Grass,
                Width = 16f,
                WallHeight = 1.2f,
                AuthoredStart = true,
                ControlPoints = CourseLayouts.HarvestFields(),
                Ground = new Color(0.52f, 0.80f, 0.34f),
                GroundAlt = new Color(0.40f, 0.68f, 0.28f),
                Road = new Color(0.46f, 0.42f, 0.36f),
                EdgeLine = new Color(1.00f, 1.00f, 0.95f),
                Curb = new Color(0.90f, 0.30f, 0.25f),
                Wall = new Color(0.85f, 0.85f, 0.80f),
                DecorA = new Color(1.00f, 0.82f, 0.18f),
                DecorB = new Color(0.95f, 0.35f, 0.30f),
                Sky = new Color(0.55f, 0.82f, 1.00f)
            };
        }

        /// <summary>Wet sand along the surf, palms overhead.</summary>
        public static TrackDefinition PalmCove()
        {
            return new TrackDefinition
            {
                Name = "Palm Cove",
                Tagline = "Wet sand along the surf, palms overhead.",
                Theme = TrackTheme.Beach,
                Surface = SurfaceType.Sand,
                Width = 16.5f,
                WallHeight = 1.4f,
                AuthoredStart = true,
                ControlPoints = CourseLayouts.PalmCove(),
                Ground = new Color(0.96f, 0.88f, 0.66f),
                GroundAlt = new Color(0.90f, 0.80f, 0.56f),
                Road = new Color(0.72f, 0.66f, 0.52f),
                EdgeLine = new Color(1.00f, 0.99f, 0.92f),
                Curb = new Color(0.20f, 0.72f, 0.85f),
                Wall = new Color(0.72f, 0.55f, 0.34f),
                DecorA = new Color(1.00f, 0.45f, 0.45f),
                DecorB = new Color(0.25f, 0.80f, 0.90f),
                Sky = new Color(0.55f, 0.88f, 1.00f)
            };
        }

        /// <summary>Sheet ice. Nobody stops here — they slide.</summary>
        public static TrackDefinition FrostPeak()
        {
            return new TrackDefinition
            {
                Name = "Frost Peak",
                Tagline = "Sheet ice. Nobody stops here — they slide.",
                Theme = TrackTheme.Glacier,
                Surface = SurfaceType.Ice,
                Width = 18f,
                WallHeight = 2.0f,
                AuthoredStart = true,
                ControlPoints = CourseLayouts.FrostPeak(),
                Ground = new Color(0.92f, 0.96f, 1.00f),
                GroundAlt = new Color(0.80f, 0.88f, 0.96f),
                Road = new Color(0.72f, 0.86f, 0.95f),
                EdgeLine = new Color(0.40f, 0.62f, 0.85f),
                Curb = new Color(0.35f, 0.70f, 0.95f),
                Wall = new Color(0.78f, 0.90f, 1.00f),
                DecorA = new Color(0.55f, 0.85f, 1.00f),
                DecorB = new Color(0.85f, 0.95f, 1.00f),
                Sky = new Color(0.72f, 0.86f, 0.98f)
            };
        }

        /// <summary>Thick mud through the mangroves. Keep the throttle pinned.</summary>
        public static TrackDefinition CrocCreek()
        {
            return new TrackDefinition
            {
                Name = "Croc Creek",
                Tagline = "Thick mud through the mangroves. Keep the throttle pinned.",
                Theme = TrackTheme.Swamp,
                Vehicle = VehicleType.Bike,
                Surface = SurfaceType.Mud,
                Width = 13f,
                WallHeight = 1.6f,
                AuthoredStart = true,
                ControlPoints = CourseLayouts.CrocCreek(),
                Ground = new Color(0.30f, 0.38f, 0.24f),
                GroundAlt = new Color(0.22f, 0.30f, 0.18f),
                Road = new Color(0.34f, 0.28f, 0.20f),
                EdgeLine = new Color(0.60f, 0.62f, 0.40f),
                Curb = new Color(0.42f, 0.52f, 0.26f),
                Wall = new Color(0.30f, 0.26f, 0.20f),
                DecorA = new Color(0.45f, 0.75f, 0.35f),
                DecorB = new Color(0.80f, 0.70f, 0.30f),
                Sky = new Color(0.55f, 0.62f, 0.52f)
            };
        }

        /// <summary>Loose gravel under the red buttes.</summary>
        public static TrackDefinition RedMesa()
        {
            return new TrackDefinition
            {
                Name = "Red Mesa",
                Tagline = "Loose gravel under the red buttes.",
                Theme = TrackTheme.Mesa,
                Vehicle = VehicleType.Bike,
                Surface = SurfaceType.Gravel,
                Width = 14f,
                WallHeight = 1.8f,
                AuthoredStart = true,
                ControlPoints = CourseLayouts.RedMesa(),
                Ground = new Color(0.80f, 0.52f, 0.34f),
                GroundAlt = new Color(0.68f, 0.42f, 0.26f),
                Road = new Color(0.62f, 0.44f, 0.32f),
                EdgeLine = new Color(0.98f, 0.90f, 0.72f),
                Curb = new Color(0.85f, 0.35f, 0.20f),
                Wall = new Color(0.62f, 0.32f, 0.20f),
                DecorA = new Color(0.95f, 0.60f, 0.25f),
                DecorB = new Color(0.55f, 0.70f, 0.45f),
                Sky = new Color(0.95f, 0.72f, 0.50f)
            };
        }

        /// <summary>Rough stone and glowing crystals, far underground.</summary>
        public static TrackDefinition DeepDelve()
        {
            return new TrackDefinition
            {
                Name = "Deep Delve",
                Tagline = "Rough stone and glowing crystals, far underground.",
                Theme = TrackTheme.Mine,
                Surface = SurfaceType.Rock,
                Width = 13f,
                WallHeight = 2.4f,
                AuthoredStart = true,
                ControlPoints = CourseLayouts.DeepDelve(),
                Ground = new Color(0.20f, 0.19f, 0.23f),
                GroundAlt = new Color(0.14f, 0.13f, 0.17f),
                Road = new Color(0.32f, 0.30f, 0.34f),
                EdgeLine = new Color(0.75f, 0.85f, 0.95f),
                Curb = new Color(0.45f, 0.85f, 1.00f),
                Wall = new Color(0.26f, 0.24f, 0.28f),
                DecorA = new Color(0.45f, 0.85f, 1.00f),
                DecorB = new Color(0.85f, 0.45f, 1.00f),
                Sky = new Color(0.12f, 0.12f, 0.18f)
            };
        }

        /// <summary>Perfect asphalt, neon towers, full attack.</summary>
        public static TrackDefinition NeonDowntown()
        {
            return new TrackDefinition
            {
                Name = "Neon Downtown",
                Tagline = "Perfect asphalt, neon towers, full attack.",
                Theme = TrackTheme.NeonCity,
                Surface = SurfaceType.Asphalt,
                Width = 15f,
                WallHeight = 1.8f,
                AuthoredStart = true,
                ControlPoints = CourseLayouts.NeonDowntown(),
                Ground = new Color(0.12f, 0.12f, 0.18f),
                GroundAlt = new Color(0.08f, 0.08f, 0.14f),
                Road = new Color(0.20f, 0.20f, 0.26f),
                EdgeLine = new Color(0.35f, 0.95f, 1.00f),
                Curb = new Color(1.00f, 0.25f, 0.70f),
                Wall = new Color(0.18f, 0.18f, 0.26f),
                DecorA = new Color(0.30f, 0.95f, 1.00f),
                DecorB = new Color(1.00f, 0.30f, 0.75f),
                Sky = new Color(0.10f, 0.10f, 0.20f)
            };
        }

        /// <summary>Warm stone riverbank and old-town Baghdad lanes beside the Tigris.</summary>
        public static TrackDefinition TigrisRiverside()
        {
            return new TrackDefinition
            {
                Name = "Tigris Riverside",
                Tagline = "Race the riverbank of old Baghdad.",
                Theme = TrackTheme.Riverside,
                Vehicle = VehicleType.Car,
                Surface = SurfaceType.Asphalt,
                Laps = 3,
                Width = 15f,
                WallHeight = 1.6f,
                // Counter-clockwise loop (~1,210 m): a long straight-and-sweeping run along the
                // Tigris embankment on the south side (river on the right, houses on the left),
                // turning north inland through winding old-town lanes and sweeping back to the bank.
                AuthoredStart = true,
                ControlPoints = CourseLayouts.TigrisRiverside(),
                Ground = new Color(0.84f, 0.75f, 0.56f),
                GroundAlt = new Color(0.74f, 0.64f, 0.46f),
                Road = new Color(0.66f, 0.60f, 0.50f),
                EdgeLine = new Color(0.86f, 0.80f, 0.68f),
                Curb = new Color(0.76f, 0.57f, 0.36f),
                Wall = new Color(0.80f, 0.66f, 0.44f),
                DecorA = new Color(0.24f, 0.58f, 0.32f),
                DecorB = new Color(0.20f, 0.56f, 0.64f),
                Sky = new Color(0.58f, 0.78f, 0.92f)
            };
        }

        public static TrackDefinition RobotFactory()
        {
            var def = RobotFactoryTheme();
            def.Width = 15f;
            def.ControlPoints = CourseLayouts.RobotFactory();
            def.AuthoredStart = true;
            def.HasOverpass = true;
            return def;
        }

        static TrackDefinition RobotFactoryTheme()
        {
            return new TrackDefinition
            {
                Name = "Robot Factory",
                Surface = SurfaceType.Metal,
                Tagline = "Conveyor belts, warning lights and heavy machinery.",
                Theme = TrackTheme.RobotFactory,
                // Big industrial loop (~3x the original lap), laid out like a test circuit:
                // three long drag-strip straights joined by wide machine-yard corners.
                Width = 15f,
                Ground = new Color(0.34f, 0.36f, 0.42f),
                GroundAlt = new Color(0.26f, 0.28f, 0.34f),
                Road = new Color(0.24f, 0.25f, 0.30f),
                EdgeLine = new Color(1.00f, 0.85f, 0.20f),
                Curb = new Color(1.00f, 0.72f, 0.10f),
                Wall = new Color(0.42f, 0.45f, 0.52f),
                DecorA = new Color(0.30f, 0.85f, 1.00f),
                DecorB = new Color(1.00f, 0.32f, 0.28f),
                Sky = new Color(0.30f, 0.35f, 0.48f)
            };
        }
    }
}
