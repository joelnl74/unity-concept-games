using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>Key positions the rest of the game needs from the built house.</summary>
    public struct HouseLayout
    {
        public Vector3 FlueMin;
        public int FlueCols, FlueRows, FlueDepth;
        public float Cell;
        public Vector3 FirePos;
        public Vector3 SackPos;
        public Vector3 HearthPilePos;
        public Vector3 ChimneyTop;
        public Vector3 RoomSmokePos;
        public Light FireLight;
    }

    /// <summary>
    /// Builds a cutaway Victorian terraced house at dusk: the front wall is removed like a doll's house,
    /// so the flue full of soot is visible from the fireplace up to the chimney stack.
    /// Units are metres; the camera looks along +Z.
    /// </summary>
    public static class HouseBuilder
    {
        // flue: 11 x 48 x 4 cubes of 15 cm = 1.65 m wide, 7.2 m tall, 0.6 m deep
        const float Cell = 0.15f;
        const int Cols = 11, Rows = 48, Depth = 4;
        const float FlueHalf = Cols * Cell * 0.5f;   // 0.825
        const float FlueZ0 = 2.8f, FlueZ1 = FlueZ0 + Depth * Cell; // 2.8 .. 3.4
        const float SootY0 = 1.35f;
        const float StackTop = SootY0 + Rows * Cell + 0.2f; // 8.75

        public static HouseLayout Build(Transform root)
        {
            var house = new GameObject("House").transform;
            house.SetParent(root, false);

            // ---------------------------------------------------------------- materials
            var brick = GameAssets.Lit(new Color(0.95f, 0.9f, 0.88f), "brick", 1, 1, 0.08f);
            var brickClean = GameAssets.Lit(new Color(0.85f, 0.78f, 0.74f), "brick", 1, 1, 0.1f);
            var brickDirty = GameAssets.Lit(new Color(0.7f, 0.66f, 0.64f), "brick_flue", 1, 1, 0.05f);
            var roof = GameAssets.Lit(new Color(0.85f, 0.88f, 1f), "roof_tiles", 1, 1, 0.3f);
            var paper = GameAssets.Lit(Color.white, "wallpaper", 1, 1, 0.05f);
            var floor = GameAssets.Lit(Color.white, "floorboards", 1, 1, 0.2f);
            var wood = GameAssets.Lit(Color.white, "wood", 1, 1, 0.25f);
            var stone = GameAssets.Lit(new Color(0.55f, 0.55f, 0.58f), "cobbles", 1, 1, 0.1f);
            var cobble = GameAssets.Lit(new Color(0.8f, 0.8f, 0.9f), "cobbles", 1, 1, 0.35f);
            var fabric = GameAssets.Lit(new Color(0.55f, 0.12f, 0.12f), "burlap", 2, 2, 0.05f);
            var rug = GameAssets.Lit(new Color(0.6f, 0.25f, 0.2f), "burlap", 3, 2, 0.02f);
            var neighbour = GameAssets.Lit(new Color(0.75f, 0.75f, 0.8f), "brick_neighbour", 1, 1, 0.05f);
            var darkRoof = GameAssets.Lit(new Color(0.35f, 0.37f, 0.45f), "roof_tiles", 1, 1, 0.2f);
            var warmWindow = GameAssets.Emissive(Color.white, new Color(1f, 0.62f, 0.3f) * 1.6f, "window");
            var nightWindow = GameAssets.Emissive(new Color(0.3f, 0.35f, 0.6f), new Color(0.06f, 0.08f, 0.2f), "window");
            var iron = GameAssets.Lit(new Color(0.12f, 0.12f, 0.13f), null, 1, 1, 0.4f, 0.6f);
            var lampGlow = GameAssets.Emissive(new Color(1f, 0.9f, 0.7f), new Color(1f, 0.75f, 0.4f) * 3.5f);
            var terracotta = GameAssets.Lit(new Color(0.7f, 0.36f, 0.22f), null, 1, 1, 0.15f);

            // ---------------------------------------------------------------- sky, moon, ground
            var sky = Make.Prim(PrimitiveType.Quad, "Sky", house, new Vector3(0, 22, 70), new Vector3(190, 80, 1), GameAssets.Transparent("sky", Color.white)); // unfogged backdrop
            sky.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Make.Prim(PrimitiveType.Sphere, "Moon", house, new Vector3(-24, 30, 64), Vector3.one * 5f,
                GameAssets.Emissive(new Color(0.95f, 0.95f, 0.85f), new Color(0.9f, 0.88f, 0.75f) * 1.8f));
            Make.BoxMinMax("Street", house, new Vector3(-60, -0.6f, -12), new Vector3(60, -0.02f, 60),
                Make.Tiled(cobble, 120, 72, 2.5f));

            // ---------------------------------------------------------------- house shell
            Make.BoxMinMax("Floor", house, new Vector3(-4.6f, -0.1f, 0), new Vector3(4.6f, 0f, 4.2f), Make.Tiled(floor, 9.2f, 4.2f, 2f));
            Make.BoxMinMax("BackWall", house, new Vector3(-4.6f, 0, 4.0f), new Vector3(4.6f, 3.2f, 4.2f), Make.Tiled(paper, 9.2f, 3.2f, 1.6f));
            Make.BoxMinMax("WallLeft", house, new Vector3(-4.8f, 0, 0), new Vector3(-4.6f, 3.2f, 4.2f), Make.Tiled(brick, 4.2f, 3.2f, 1.2f));
            Make.BoxMinMax("WallRight", house, new Vector3(4.6f, 0, 0), new Vector3(4.8f, 3.2f, 4.2f), Make.Tiled(brick, 4.2f, 3.2f, 1.2f));
            Make.BoxMinMax("Skirting", house, new Vector3(-4.6f, 0, 3.95f), new Vector3(4.6f, 0.18f, 4.0f), wood);

            // attic floor, split around the chimney breast
            Make.BoxMinMax("AtticFloorL", house, new Vector3(-4.8f, 3.0f, 0), new Vector3(-1.25f, 3.2f, 4.2f), Make.Tiled(floor, 3.5f, 4.2f, 2f));
            Make.BoxMinMax("AtticFloorR", house, new Vector3(1.25f, 3.0f, 0), new Vector3(4.8f, 3.2f, 4.2f), Make.Tiled(floor, 3.5f, 4.2f, 2f));
            Make.Gable("Gable", house, 4.8f, 3.2f, 6.55f, 4.0f, 4.2f, Make.Tiled(wood, 1f, 1f, 1f));

            // roof slopes stop at the chimney so the stack stays visible
            RoofSlope(house, roof, -5.2f, -1.25f);
            RoofSlope(house, roof, 1.25f, 5.2f);

            // ---------------------------------------------------------------- chimney breast + stack
            Make.BoxMinMax("PierLeft", house, new Vector3(-FlueHalf - 0.42f, 0, 2.6f), new Vector3(-FlueHalf, StackTop, 4.0f), Make.Tiled(brick, 0.42f, StackTop, 1f));
            Make.BoxMinMax("PierRight", house, new Vector3(FlueHalf, 0, 2.6f), new Vector3(FlueHalf + 0.42f, StackTop, 4.0f), Make.Tiled(brick, 0.42f, StackTop, 1f));
            // flue back wall: clean brick, revealed as the soot comes away
            Make.BoxMinMax("FlueBack", house, new Vector3(-FlueHalf, SootY0 - 0.15f, FlueZ1), new Vector3(FlueHalf, StackTop, 4.0f), Make.Tiled(brickClean, 1.65f, StackTop, 1f));
            Make.BoxMinMax("FireboxBack", house, new Vector3(-FlueHalf, 0, 3.2f), new Vector3(FlueHalf, SootY0, 4.0f), Make.Tiled(brickDirty, 1.65f, 1.35f, 1f));
            Make.BoxMinMax("Lintel", house, new Vector3(-FlueHalf, SootY0 - 0.12f, FlueZ1 - 0.05f), new Vector3(FlueHalf, SootY0, 4.0f), iron);
            Make.BoxMinMax("Hearth", house, new Vector3(-1.6f, 0, 2.0f), new Vector3(1.6f, 0.08f, 3.4f), Make.Tiled(stone, 3.2f, 1.4f, 1.2f));
            Make.BoxMinMax("Mantel", house, new Vector3(-1.65f, 1.2f, 2.3f), new Vector3(1.65f, 1.32f, 2.68f), wood);
            Make.BoxMinMax("Grate", house, new Vector3(-0.55f, 0.08f, 2.9f), new Vector3(0.55f, 0.16f, 3.3f), iron);
            Make.BoxMinMax("CapLeft", house, new Vector3(-FlueHalf - 0.5f, StackTop, 2.5f), new Vector3(-FlueHalf + 0.05f, StackTop + 0.15f, 4.1f), stone);
            Make.BoxMinMax("CapRight", house, new Vector3(FlueHalf - 0.05f, StackTop, 2.5f), new Vector3(FlueHalf + 0.5f, StackTop + 0.15f, 4.1f), stone);
            Make.BoxMinMax("CapBack", house, new Vector3(-FlueHalf - 0.5f, StackTop, 3.4f), new Vector3(FlueHalf + 0.5f, StackTop + 0.15f, 4.1f), stone);
            Make.Prim(PrimitiveType.Cylinder, "Pot", house, new Vector3(0.55f, StackTop + 0.45f, 3.75f), new Vector3(0.3f, 0.3f, 0.3f), terracotta);
            Make.Prim(PrimitiveType.Cylinder, "Pot2", house, new Vector3(-0.55f, StackTop + 0.4f, 3.75f), new Vector3(0.28f, 0.25f, 0.28f), terracotta);

            // ---------------------------------------------------------------- furniture
            Make.BoxMinMax("Rug", house, new Vector3(-1.4f, 0, 0.5f), new Vector3(1.4f, 0.02f, 2.0f), rug);
            // armchair
            Make.BoxMinMax("ChairSeat", house, new Vector3(-3.6f, 0, 1.2f), new Vector3(-2.6f, 0.5f, 2.2f), fabric);
            Make.BoxMinMax("ChairBack", house, new Vector3(-3.6f, 0.5f, 2.0f), new Vector3(-2.6f, 1.3f, 2.25f), fabric);
            Make.BoxMinMax("ChairArmL", house, new Vector3(-3.7f, 0, 1.2f), new Vector3(-3.55f, 0.75f, 2.25f), fabric);
            Make.BoxMinMax("ChairArmR", house, new Vector3(-2.65f, 0, 1.2f), new Vector3(-2.5f, 0.75f, 2.25f), fabric);
            // side table + candle
            Make.BoxMinMax("Table", house, new Vector3(-2.2f, 0.62f, 1.4f), new Vector3(-1.75f, 0.68f, 1.85f), wood);
            Make.BoxMinMax("TableLeg", house, new Vector3(-2.0f, 0, 1.6f), new Vector3(-1.95f, 0.62f, 1.65f), wood);
            Make.Prim(PrimitiveType.Cylinder, "Candle", house, new Vector3(-1.97f, 0.76f, 1.62f), new Vector3(0.05f, 0.08f, 0.05f), lampGlow);
            Make.PointLight("CandleLight", house, new Vector3(-1.97f, 0.95f, 1.5f), new Color(1f, 0.7f, 0.4f), 0.9f, 4.5f);
            // bookshelf
            Make.BoxMinMax("Shelf", house, new Vector3(2.6f, 0, 3.55f), new Vector3(4.2f, 2.2f, 3.95f), wood);
            var bookColours = new[] { new Color(0.5f, 0.15f, 0.12f), new Color(0.15f, 0.3f, 0.2f), new Color(0.2f, 0.22f, 0.4f), new Color(0.55f, 0.45f, 0.2f) };
            var rnd = new System.Random(7);
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float x = 2.7f;
                while (x < 4.05f)
                {
                    float w = 0.06f + (float)rnd.NextDouble() * 0.06f;
                    float h = 0.35f + (float)rnd.NextDouble() * 0.2f;
                    var c = bookColours[rnd.Next(bookColours.Length)];
                    Make.BoxMinMax("Book", house, new Vector3(x, 0.15f + shelf * 0.7f, 3.5f), new Vector3(x + w, 0.15f + shelf * 0.7f + h, 3.56f),
                        GameAssets.Lit(c, null, 1, 1, 0.2f));
                    x += w + 0.01f;
                }
            }
            // window (night outside) and a painting on the back wall
            Make.Prim(PrimitiveType.Quad, "Window", house, new Vector3(-3.0f, 1.75f, 3.98f), new Vector3(0.9f, 1.3f, 1f), nightWindow);
            Make.Prim(PrimitiveType.Quad, "Painting", house, new Vector3(2.0f, 2.1f, 3.98f), new Vector3(0.6f, 0.45f, 1f), GameAssets.Lit(Color.white, "painting"));
            Make.BoxMinMax("Clock", house, new Vector3(-0.2f, 1.32f, 2.4f), new Vector3(0.2f, 1.62f, 2.6f), wood);
            Make.Prim(PrimitiveType.Cylinder, "ClockFace", house, new Vector3(0, 1.47f, 2.39f), new Vector3(0.2f, 0.005f, 0.2f), GameAssets.Lit(new Color(0.95f, 0.92f, 0.8f)))
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            // attic clutter + lantern
            Make.BoxMinMax("Crate", house, new Vector3(-3.4f, 3.2f, 2.4f), new Vector3(-2.6f, 3.9f, 3.3f), wood);
            Make.BoxMinMax("Crate2", house, new Vector3(-2.5f, 3.2f, 2.9f), new Vector3(-2.0f, 3.6f, 3.4f), wood);
            Make.BoxMinMax("Trunk", house, new Vector3(2.0f, 3.2f, 2.8f), new Vector3(3.1f, 3.75f, 3.5f), GameAssets.Lit(new Color(0.35f, 0.2f, 0.12f), "wood"));
            Make.Prim(PrimitiveType.Sphere, "Lantern", house, new Vector3(2.4f, 4.6f, 2.2f), Vector3.one * 0.18f, lampGlow);
            Make.PointLight("LanternLight", house, new Vector3(2.4f, 4.4f, 2.0f), new Color(1f, 0.75f, 0.45f), 0.8f, 4.5f);
            Make.PointLight("AtticFill", house, new Vector3(-2.5f, 4.6f, 1.5f), new Color(0.7f, 0.65f, 0.6f), 0.35f, 5f);

            // ---------------------------------------------------------------- street + neighbours
            StreetLamp(house, new Vector3(-6.6f, 0, -1.6f), iron, lampGlow);
            StreetLamp(house, new Vector3(6.6f, 0, -1.6f), iron, lampGlow);
            Neighbour(house, -12.2f, 6.2f, 0f, neighbour, darkRoof, warmWindow, nightWindow, 11);
            Neighbour(house, 12.2f, 5.8f, 0f, neighbour, darkRoof, warmWindow, nightWindow, 12);
            var back = new System.Random(23);
            for (int i = 0; i < 14; i++)
            {
                float x = -36f + i * 5.6f + (float)back.NextDouble();
                Neighbour(house, x, 5f + (float)back.NextDouble() * 4f, 16f + (float)back.NextDouble() * 6f,
                    neighbour, darkRoof, warmWindow, nightWindow, 30 + i);
            }

            // ---------------------------------------------------------------- fire light
            var fireLight = Make.PointLight("FireLight", house, new Vector3(0, 0.55f, 2.5f), new Color(1f, 0.55f, 0.22f), 1.0f, 6.5f, true);

            return new HouseLayout
            {
                FlueMin = new Vector3(-FlueHalf, SootY0, FlueZ0),
                FlueCols = Cols, FlueRows = Rows, FlueDepth = Depth, Cell = Cell,
                FirePos = new Vector3(0, 0.18f, 3.05f),
                SackPos = new Vector3(1.95f, 0f, 1.6f),
                HearthPilePos = new Vector3(0, 0.08f, 2.75f),
                ChimneyTop = new Vector3(0, StackTop + 0.2f, 3.1f),
                RoomSmokePos = new Vector3(0, 1.1f, 2.7f),
                FireLight = fireLight,
            };
        }

        static void RoofSlope(Transform parent, Material roofMat, float x0, float x1)
        {
            // gable roof: eaves at y 3.2 (x = +-5.2), ridge at y 6.55 (x = 0)
            float Y(float x) => 6.55f - (6.55f - 3.2f) * Mathf.Abs(x) / 5.2f;
            Vector3 a = new Vector3(x0, Y(x0), 0), b = new Vector3(x1, Y(x1), 0);
            var mid = (a + b) * 0.5f;
            float len = Vector3.Distance(a, b);
            float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            var slope = Make.Prim(PrimitiveType.Cube, "Roof", parent, new Vector3(mid.x, mid.y + 0.1f, 2.1f),
                new Vector3(len, 0.18f, 4.7f), Make.Tiled(roofMat, len, 4.7f, 1.1f));
            slope.transform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        static void StreetLamp(Transform parent, Vector3 basePos, Material iron, Material glow)
        {
            Make.Prim(PrimitiveType.Cylinder, "LampPost", parent, basePos + new Vector3(0, 1.6f, 0), new Vector3(0.12f, 1.6f, 0.12f), iron);
            Make.Prim(PrimitiveType.Sphere, "LampHead", parent, basePos + new Vector3(0, 3.3f, 0), Vector3.one * 0.35f, glow);
            Make.PointLight("LampLight", parent, basePos + new Vector3(0, 3.2f, 0), new Color(1f, 0.78f, 0.5f), 1.3f, 9f);
        }

        static void Neighbour(Transform parent, float cx, float height, float z, Material wall, Material roofMat,
            Material warm, Material dark, int seed)
        {
            var r = new System.Random(seed);
            float w = 4.5f + (float)r.NextDouble() * 2f;
            var body = Make.BoxMinMax("Neighbour", parent, new Vector3(cx - w, 0, z), new Vector3(cx + w, height, z + 5f), Make.Tiled(wall, w * 2, height, 1.6f));
            body.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var roofGo = Make.Prim(PrimitiveType.Cube, "NeighbourRoof", parent, new Vector3(cx, height + 0.9f, z + 2.5f),
                new Vector3(w * 2f + 0.4f, 1.8f, 3.6f), roofMat);
            roofGo.transform.localRotation = Quaternion.Euler(45, 0, 0);
            roofGo.transform.localScale = new Vector3(w * 2f + 0.4f, 2.6f, 2.6f);
            Make.BoxMinMax("NeighbourChimney", parent, new Vector3(cx + w * 0.4f, height, z + 2f), new Vector3(cx + w * 0.4f + 0.8f, height + 2.6f, z + 3f), wall);
            int floors = Mathf.Max(1, Mathf.FloorToInt(height / 2.6f));
            for (int f = 0; f < floors; f++)
            {
                for (int k = -1; k <= 1; k++)
                {
                    bool lit = r.NextDouble() < 0.45;
                    var q = Make.Prim(PrimitiveType.Quad, "Window", parent,
                        new Vector3(cx + k * w * 0.6f, 1.4f + f * 2.4f, z - 0.02f), new Vector3(0.8f, 1.1f, 1f), lit ? warm : dark);
                    q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }
    }
}
