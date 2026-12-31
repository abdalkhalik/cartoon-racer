using UnityEngine;

namespace CartoonRacer
{
    // Slots use stable machine keys, independent of the indices in the shop.
    internal static class Livery
    {
        static string Key(MachineId id, int slot) => "style1." + Machines.Info(id).Key + "." + slot;
        internal static int Part(MachineId id, int slot) => AutoShot.Active && Sample ? 1 :
            Mathf.Clamp(PlayerPrefs.GetInt(Key(id, slot)), 0, slot == 1 && Career.Gold ? 3 : 2);
        internal static bool Sample;
        internal static int Paint(MachineId id, int fallback)
        {
            int i = PlayerPrefs.GetInt(Key(id, 5), fallback);
            return i >= 0 && i < Palette.CarBody.Length && Garage.Owns(i) ? i : fallback;
        }
        internal static void Save(MachineId id, int slot, int value)
        {
            PlayerPrefs.SetInt(Key(id, slot), value);
            PlayerPrefs.Save();
        }

        // One draw per wheel. Keep the original wheel visible through the open spokes.
        static Mesh ForgedWheel()
        {
            var rim = MeshKit.TorusRing(.58f,.045f,32);
            var spokes = MeshKit.SpokedWheelHub(.115f,.57f,.071f,.06f,7);
            var cap = MeshKit.Rim(.16f,-.08f,.067f,16,true);
            var mesh = new Mesh {name="Seven-spoke alloy"};
            mesh.CombineMeshes(new[] { new CombineInstance {mesh=rim}, new CombineInstance {mesh=spokes},
                                        new CombineInstance {mesh=cap} }, true, false);
            Build.SafeDestroy(rim);
            Build.SafeDestroy(spokes);
            Build.SafeDestroy(cap);
            return mesh;
        }

        internal static void Fit(CarVisual v, MachineId id)
        {
            if (!v || Machines.Info(id).Family != VehicleFamily.Car) return;
            var body = v.Root ? v.Root : v.transform;
            int rims = Part(id, 0), stripes = Part(id, 1), exhaust = Part(id, 2),
                wing = Part(id, 3), light = Part(id, 4);
            if (stripes != 0 && v.CraftedBody)
            {
                var block = new MaterialPropertyBlock();
                foreach (var mr in v.BodyRenderers)
                {
                    if (!mr) continue;
                    mr.GetPropertyBlock(block);
                    block.SetFloat("_Livery", stripes);
                    mr.SetPropertyBlock(block);
                }
            }

            // Wheel hubs follow the rotating rim, including the two steering pivots.
            float back = -1.22f, axle = 0, half = .83f;
            foreach (Transform w in v.Wheels)
            {
                if (!w) continue;
                var pos = body.InverseTransformPoint(w.position);
                if (pos.z < 0) { back = pos.z; axle = pos.y; half = Mathf.Abs(pos.x); }
                if (rims == 0) continue;
                float radius = v.CraftedWheels ? v.CraftedWheelRadius : .46f;
                float face = radius * .32f;
                foreach (var mr in w.GetComponentsInChildren<MeshRenderer>())
                {
                    var b = mr.localBounds;
                    var p = w.InverseTransformPoint(mr.transform.TransformPoint(b.center));
                    face = Mathf.Max(face, Mathf.Abs(p.x) + b.extents.x);
                }
                var metal = MatFactory.Solid(rims == 1 ? new Color(.98f,.62f,.18f) : new Color(.26f,.36f,.48f), .83f, .78f);
                var hub=Build.MeshObject("Forged hub",w,MeshKit.GetOrCreateShared("Style_Alloy7",ForgedWheel),metal,false).transform;
                hub.localPosition=Vector3.right*((face-.025f*radius)*Mathf.Sign(pos.x));
                hub.localRotation=pos.x<0 ? Quaternion.Euler(0,180,0) : Quaternion.identity;
                hub.localScale=Vector3.one*radius;
            }
            var alloy = MatFactory.Solid(new Color(.16f,.19f,.24f), .82f, .79f);
            float z = back - .53f;
            float top = id == MachineId.IceVan || id == MachineId.TukTuk ? 1.95f : id == MachineId.MonsterTruck ? 1.53f : 1.13f;
            if (wing == 2) top += .21f;
            for (int side = -1; side <= 1; side += 2)
            {
                if (exhaust != 0)
                {
                    var tail = new Vector3(side * half * .59f, axle + .06f, z);
                    Build.Part("Exhaust", PrimitiveType.Cylinder, body, tail, new Vector3(.18f,.47f,.18f),
                        MatFactory.Solid(Color.gray,.9f,.76f), new Vector3(90,0,0));
                    Build.Part("Bore", PrimitiveType.Cylinder, body, tail - Vector3.forward * .471f,
                        new Vector3(.139f,.002f,.139f), exhaust == 1 ? MatFactory.Flat(Color.black) :
                        MatFactory.Glow(new Color(1,.24f,.025f)), new Vector3(90,0,0));
                }
                if (wing != 0)
                {
                    float mount = Mathf.Min(top - .1f, axle + .34f);
                    Build.Part("Upright", PrimitiveType.Cube, body, new Vector3(side*half*.55f,(top+mount)/2,back),
                        new Vector3(.053f,top-mount,.14f), alloy);
                    Build.Part("End plate", PrimitiveType.Cube, body, new Vector3(side*half,top,back),
                        new Vector3(.04f,.17f,.39f), alloy);
                }
                if (light != 0)
                {
                    Color tint = light == 1 ? new Color(.02f,.8f,1) : new Color(1,.055f,.31f);
                    Build.Part("Light rail", PrimitiveType.Cube, body, new Vector3(side*half*.91f,.17f,0),
                        new Vector3(.065f,.055f,Mathf.Abs(back)*1.36f), MatFactory.Glow(tint,3));
                    Build.Part("Underbody wash", PrimitiveType.Sphere, body, new Vector3(side*half*.85f,.061f,0),
                        new Vector3(.76f,.04f,Mathf.Abs(back)*1.72f), MatFactory.Glass(tint,.32f));
                }
            }
            if (wing != 0) Build.Part("Rear wing", PrimitiveType.Cube, body, new Vector3(0,top,back),
                new Vector3(half*2,.067f,.34f), alloy, new Vector3(-8,0,0));
        }
    }
}
