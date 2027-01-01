using UnityEngine;

namespace CartoonRacer
{
    // The spline continues past the last gate to leave room for braking and the AI
    // look-ahead. Only the outbound road participates in scoring and navigation.
    internal static class PassRoutes
    {
        internal static readonly string[] Names={"Frost descent","Mesa pass","Alpine pass"};
        internal static EventRules Race(int i) => new EventRules {
            Kind=EventKind.Pass, Route=i, Level=i==0?19:i==1?21:15, Opponents=3, Hazards=false, Boxes=false
        };

        internal static void Shape(TrackDefinition def,int i)
        {
            def.AuthoredStart=true;
            def.HasOverpass=false;
            def.Width=18;
            def.Name=Names[i];
            // Heights in metres, with flat lead-in and run-out. The three routes
            // have different switchbacks, grades and road surfaces.
            var road = new System.Collections.Generic.List<Vector3>();
            void Add(float x,float y,float z)=>road.Add(new Vector3(x,y,z));
            float height=i==0?37:i==1?8:6;
            Add(0,height,0);
            Add(0,height,58);
            if(i==0)
            {
                Add(30,32,120); Add(88,28,156); Add(107,24,210);
                Add(61,20,250); Add(-8,17,249); Add(-52,14,289);
                Add(-36,10,346); Add(31,6,389); Add(42,3,451);
            }
            else if(i==1)
            {
                Add(-44,12,108); Add(-96,16,156); Add(-78,22,216);
                Add(-14,23,234); Add(41,18,206); Add(106,16,241);
                Add(113,11,306); Add(55,6,375); Add(42,3,451);
            }
            else
            {
                Add(47,11,122); Add(122,17,120); Add(162,22,175);
                Add(138,26,238); Add(59,29,268); Add(-42,23,281);
                Add(-82,17,343); Add(-31,10,411); Add(31,4,434); Add(42,3,477);
            }
            def.FinishControl=road.Count;
            Add(42,2,548); Add(42,2,622);
            Add(129,3,686); Add(235,6,616); Add(262,9,325); Add(248,14,38);
            Add(184,height,-126); Add(67,height,-158); Add(0,height,-74);
            def.ControlPoints=road.ToArray();
        }
    }
}
