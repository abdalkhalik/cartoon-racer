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
        public bool AuthoredStart;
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

        public static TrackDefinition SunnyMeadow()
        {
            var def = LegacySunnyMeadow();
            def.Width = 17f;
            def.ControlPoints = CourseLayouts.SunnyMeadow();
            def.AuthoredStart = true;
            return def;
        }

        internal static TrackDefinition LegacySunnyMeadow()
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
                ControlPoints = new[]
                {
                    new Vector3( -80f, 0f,  -40f),   // pit straight (collinear, ~330 m)
                    new Vector3(  20f, 0f,  -40f),
                    new Vector3( 120f, 0f,  -40f),
                    new Vector3( 200f, 0f,  -40f),
                    new Vector3( 262f, 0.5f,-18f),   // sweeping right-hander
                    new Vector3( 300f, 2f,   50f),
                    new Vector3( 308f, 3f,  130f),   // right-side run
                    new Vector3( 282f, 3.5f,205f),
                    new Vector3( 205f, 4f,  252f),   // back straight (near-collinear)
                    new Vector3( 110f, 4f,  260f),
                    new Vector3(  15f, 3f,  262f),
                    new Vector3( -75f, 2f,  250f),
                    new Vector3(-152f, 1.5f,205f),   // top-left sweeper
                    new Vector3(-190f, 1f,  125f),   // left straight (collinear)
                    new Vector3(-192f, 0.5f, 45f),
                    new Vector3(-162f, 0f,  -18f)    // gentle return onto the pit straight
                },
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
            var def = LegacyCandyCanyon();
            def.Width = 15f;
            def.ControlPoints = CourseLayouts.CandyCanyon();
            def.AuthoredStart = true;
            def.HasOverpass = true;
            return def;
        }

        internal static TrackDefinition LegacyCandyCanyon()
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
                ControlPoints = new[]
                {
                    new Vector3( -90f, 0f,  -60f),   // start straight (collinear, ~270 m)
                    new Vector3(  10f, 0f,  -60f),
                    new Vector3( 110f, 0f,  -60f),
                    new Vector3( 180f, 0.5f,-58f),
                    new Vector3( 245f, 1.5f,-25f),   // canyon-mouth right-hander
                    new Vector3( 278f, 3f,   45f),
                    new Vector3( 272f, 5f,  120f),   // rim climb with a slight kink
                    new Vector3( 296f, 6f,  190f),
                    new Vector3( 252f, 7f,  248f),   // over the top
                    new Vector3( 165f, 7f,  278f),   // high top straight (near-collinear)
                    new Vector3(  70f, 7f,  282f),
                    new Vector3( -25f, 6.5f,280f),
                    new Vector3(-115f, 5.5f,252f),   // start of the descent
                    new Vector3(-172f, 4f,  185f),
                    new Vector3(-150f, 3f,  112f),   // esses through the gumdrops
                    new Vector3(-198f, 2f,   42f),
                    new Vector3(-172f, 1f,  -28f)    // final sweeper onto the straight
                    // NOTE: no extra closing point here. A control point within ~10 m of the
                    // first one makes the closed spline double back in a cusp, and the lateral
                    // clamp then drags the guard walls across the road (see PhysicsAudit's
                    // corridor check). The loop closes cleanly straight into point 0.
                },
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
            var def = LegacySunnyMeadow();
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
            var def = LegacyCandyCanyon();
            def.Name = "Candy Bay";
            def.Surface = SurfaceType.Water;
            def.Tagline = "Soda-blue water, wooden boardwalks and bobbing boats.";
            def.Vehicle = VehicleType.Boat;
            def.WallHeight = 2.6f;
            def.Width = 17f;                             // three boat lanes
            def.Road = new Color(0.22f, 0.52f, 0.88f);   // the "road" ribbon is the water
            def.EdgeLine = new Color(0.65f, 0.85f, 1f);
            def.Wall = new Color(0.62f, 0.44f, 0.26f);   // boardwalk planks
            return def;
        }

        /// <summary>Plane race through the factory gantries.</summary>
        public static TrackDefinition SkyFactory()
        {
            var def = LegacyRobotFactory();
            def.Name = "Sky Factory";
            def.Surface = SurfaceType.Cloud;
            def.Tagline = "Thread your plane between the chimneys.";
            def.Vehicle = VehicleType.Plane;
            def.WallHeight = 9f;
            def.Width = 19f;
            def.Road = new Color(0.30f, 0.33f, 0.40f);
            return def;
        }

        /// <summary>Boat race down a chocolate river.</summary>
        public static TrackDefinition ChocoRapids()
        {
            var def = LegacyCandyCanyon();
            def.Name = "Choco Rapids";
            def.Surface = SurfaceType.Water;
            def.Tagline = "Blue rapids between chocolate cliffs.";
            def.Vehicle = VehicleType.Boat;
            def.WallHeight = 2.6f;
            def.Width = 17f;
            def.Road = new Color(0.20f, 0.48f, 0.86f);   // water is always blue
            def.EdgeLine = new Color(0.65f, 0.85f, 1f);
            def.Wall = new Color(0.55f, 0.38f, 0.22f);
            return def;
        }

        /// <summary>Motorbike scramble on a narrow dirt loop through the meadow.</summary>
        public static TrackDefinition DirtRally()
        {
            var def = LegacySunnyMeadow();
            def.Name = "Dirt Rally";
            def.Surface = SurfaceType.Dirt;
            def.Tagline = "Kick up dust — a narrow dirt loop built for motorbikes.";
            def.Vehicle = VehicleType.Bike;
            def.Width = 11.5f;                                  // tight: bikes are narrow
            def.Road = new Color(0.55f, 0.40f, 0.24f);          // packed dirt
            def.EdgeLine = new Color(0.82f, 0.72f, 0.52f);      // dusty verge
            def.Curb = new Color(0.68f, 0.50f, 0.30f);
            def.Wall = new Color(0.60f, 0.44f, 0.26f);          // earth berms
            return def;
        }

        /// <summary>Motorbike GP around the factory on a tight service road.</summary>
        public static TrackDefinition NeonMotoGP()
        {
            var def = LegacyRobotFactory();
            def.Name = "Neon Moto GP";
            def.Surface = SurfaceType.Asphalt;
            def.Tagline = "Full throttle between the machines on a tight service road.";
            def.Vehicle = VehicleType.Bike;
            def.Width = 11.5f;
            def.EdgeLine = new Color(0.35f, 0.95f, 1.00f);      // neon lane glow
            def.Curb = new Color(0.20f, 0.80f, 1.00f);
            return def;
        }

        /// <summary>Speedboat sprint: a wide-open blue bay with long full-throttle straights.</summary>
        public static TrackDefinition ThunderBay()
        {
            var def = LegacySunnyMeadow();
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
            var def = LegacyCandyCanyon();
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
            return def;
        }

        /// <summary>Tank battle-race across the meadow: three wide lanes, guns free.</summary>
        public static TrackDefinition IronValley()
        {
            var def = LegacySunnyMeadow();
            def.Name = "Iron Valley";
            def.Tagline = "Three lanes of armour. Shoot your way to the front.";
            def.Vehicle = VehicleType.Tank;
            def.Surface = SurfaceType.Dirt;
            def.Width = 24f;                                    // three tank-wide lanes
            def.WallHeight = 2.4f;
            def.Road = new Color(0.46f, 0.40f, 0.28f);          // churned track
            def.EdgeLine = new Color(0.88f, 0.84f, 0.62f);
            def.Curb = new Color(0.55f, 0.58f, 0.32f);
            def.Wall = new Color(0.42f, 0.44f, 0.34f);          // sandbag revetments
            return def;
        }

        /// <summary>Tank race through the factory: steel decking and three lanes of shooting.</summary>
        public static TrackDefinition SteelYard()
        {
            var def = LegacyRobotFactory();
            def.Name = "Steel Yard";
            def.Tagline = "Armour on steel plate — keep the turret busy.";
            def.Vehicle = VehicleType.Tank;
            def.Surface = SurfaceType.Metal;
            def.Width = 24f;
            def.WallHeight = 2.6f;
            def.Curb = new Color(0.95f, 0.62f, 0.12f);
            return def;
        }

        /// <summary>Tank race over volcanic rock — the roughest ride in the game.</summary>
        public static TrackDefinition AshBattalion()
        {
            var def = LegacyEmberRidge();
            def.Name = "Ash Battalion";
            def.Tagline = "Heavy armour over broken lava rock.";
            def.Vehicle = VehicleType.Tank;
            def.Surface = SurfaceType.Rock;
            def.Width = 24f;
            def.WallHeight = 2.6f;
            return def;
        }

        // ============ Phase 8 environments ============================================
        /// <summary>Lava pools and black rock — mind the rumble strips.</summary>
        public static TrackDefinition EmberRidge()
        {
            var def = LegacyEmberRidge();
            def.Width = 15f;
            def.ControlPoints = CourseLayouts.EmberRidge();
            def.AuthoredStart = true;
            return def;
        }

        static TrackDefinition LegacyEmberRidge()
        {
            return new TrackDefinition
            {
                Name = "Ember Ridge",
                Tagline = "Lava pools and black rock — mind the rumble strips.",
                Theme = TrackTheme.Volcano,
                Surface = SurfaceType.Rock,
                Width = 16.0f,
                WallHeight = 2.2f,
                ControlPoints = new[]
                {
                    new Vector3(  -72.0f,  3.5f,   -50.0f),
                    new Vector3(   16.0f,  4.4f,   -50.0f),
                    new Vector3(  104.0f,  5.2f,   -50.0f),
                    new Vector3(  221.8f,  6.0f,   -44.1f),
                    new Vector3(  247.2f,  6.5f,   -27.2f),
                    new Vector3(  264.1f,  6.9f,    -1.8f),
                    new Vector3(  270.0f,  7.0f,    28.0f),
                    new Vector3(  270.0f,  6.9f,    76.0f),
                    new Vector3(  270.0f,  6.5f,   124.0f),
                    new Vector3(  264.1f,  6.0f,   201.8f),
                    new Vector3(  247.2f,  5.2f,   227.2f),
                    new Vector3(  221.8f,  4.4f,   244.1f),
                    new Vector3(  192.0f,  3.5f,   250.0f),
                    new Vector3(  104.0f,  2.6f,   250.0f),
                    new Vector3(   16.0f,  1.7f,   250.0f),
                    new Vector3( -101.8f,  1.0f,   244.1f),
                    new Vector3( -127.2f,  0.5f,   227.2f),
                    new Vector3( -144.1f,  0.1f,   201.8f),
                    new Vector3( -150.0f,  0.0f,   172.0f),
                    new Vector3( -150.0f,  0.1f,   124.0f),
                    new Vector3( -150.0f,  0.5f,    76.0f),
                    new Vector3( -144.1f,  1.0f,    -1.8f),
                    new Vector3( -127.2f,  1.7f,   -27.2f),
                    new Vector3( -101.8f,  2.6f,   -44.1f)
                },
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
            var def = LegacyRobotFactory();
            def.Width = 15f;
            def.ControlPoints = CourseLayouts.RobotFactory();
            def.AuthoredStart = true;
            def.HasOverpass = true;
            return def;
        }

        internal static TrackDefinition LegacyRobotFactory()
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
                ControlPoints = new[]
                {
                    new Vector3( -90f, 0f,  -50f),   // main conveyor straight (collinear, ~290 m)
                    new Vector3(   0f, 0f,  -50f),
                    new Vector3(  95f, 0f,  -50f),
                    new Vector3( 185f, 0f,  -50f),
                    new Vector3( 245f, 0.5f,-28f),   // loading-dock corner
                    new Vector3( 268f, 1.5f, 45f),   // right wall straight (collinear)
                    new Vector3( 270f, 2.5f,115f),
                    new Vector3( 246f, 3f,  182f),   // gantry corner
                    new Vector3( 168f, 3f,  228f),
                    new Vector3(  75f, 3f,  234f),   // top straight (near-collinear)
                    new Vector3( -25f, 2.5f,234f),
                    new Vector3(-118f, 2f,  212f),   // chimney corner
                    new Vector3(-170f, 1f,  142f),   // left wall straight (collinear)
                    new Vector3(-172f, 0.5f, 70f),
                    new Vector3(-148f, 0f,    2f)    // sweeps straight back onto the conveyor
                    // (no closing point — see the note on Candy Canyon above)
                },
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
