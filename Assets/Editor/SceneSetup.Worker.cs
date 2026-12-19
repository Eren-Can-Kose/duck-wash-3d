using DuckWash.Cleaning;
using DuckWash.Factory;
using DuckWash.Gameplay;
using DuckWash.Items;
using DuckWash.Progression;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the realistic architectural spa bathroom upgrade, sunlit outdoor patio & garden surround
/// (completely eliminating the empty void outside the room), panoramic charcoal-steel back window,
/// and the realistic multi-tone 1,000,000 Dirty Duck Mountain.
/// Removes any obsolete controllable-character, zone, or carry-item remnants.
/// </summary>
public static partial class SceneSetup
{
    static void SetupWorkerAndMountain(Transform factory, WashStation station, ItemManager items,
        GlassStorage glass, CollectorMachine collector, WasherMachine washer, AreaView areas,
        GoalTracker goal, Object duckPrefab)
    {
        // 1. Clean up removed character, zones, onboarding arrow, and carry equipment items
        CleanupRemovedCharacterSystems(factory, items);

        // 2. Generate realistic PBR textures + normal maps
        RealisticPbrGenerator.GenerateAll();

        // 3. Upgrade interior room & machines to realistic architectural spa PBR materials
        ApplyRealisticInteriorMaterials(factory);

        // 4. Open back wall into sleek architectural charcoal-steel panoramic glass + build Outdoor Garden & Yard
        OpenBackWallForMountain(factory);
        BuildOutdoorArchitecture(factory);

        // 5. Build realistic multi-tone 1,000,000 Dirty Duck Mountain in the rear courtyard
        BuildDuckMountain(factory, goal, duckPrefab);
    }

    static void CleanupRemovedCharacterSystems(Transform factory, ItemManager items)
    {
        foreach (string obsolete in new[] { "PlayerCharacter", "Zones", "OnboardingArrow" })
        {
            Transform t = factory.Find(obsolete);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(factory.gameObject);

        if (items != null)
        {
            var so = new SerializedObject(items);
            SerializedProperty list = so.FindProperty("items");
            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                var def = list.GetArrayElementAtIndex(i).objectReferenceValue as ItemDefinition;
                if (def == null || def.Id == "carry_bag" || def.Id == "carry_basket" || def.Id == "carry_cart")
                    list.DeleteArrayElementAtIndex(i);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void ApplyRealisticInteriorMaterials(Transform factory)
    {
        Material marbleWhite = RealisticPbrGenerator.LitPbr("Spa_MarbleWhite", "MarbleWhite", Color.white, 0.84f, 0.0f, new Vector2(3.5f, 5.2f), 0.45f);
        Material travertine = RealisticPbrGenerator.LitPbr("Spa_Travertine", "Travertine", Color.white, 0.62f, 0.0f, new Vector2(3.5f, 5.2f), 0.75f);
        Material groutDark = RealisticPbrGenerator.LitSolid("Spa_GroutDark", new Color(0.46f, 0.43f, 0.40f), 0.25f);
        Material subwayTile = RealisticPbrGenerator.LitPbr("Spa_SubwayTile", "SubwayTile", Color.white, 0.86f, 0.0f, new Vector2(8f, 2.2f), 0.9f);
        Material plaster = RealisticPbrGenerator.LitPbr("Spa_Plaster", "Plaster", Color.white, 0.18f, 0.0f, new Vector2(4f, 2f), 0.65f);
        Material warmOak = RealisticPbrGenerator.LitPbr("Spa_WarmOak", "WoodOak", Color.white, 0.42f, 0.0f, new Vector2(2f, 2f), 0.8f);
        Material brass = RealisticPbrGenerator.LitSolid("Spa_BrushedBrass", new Color(0.76f, 0.62f, 0.39f), 0.72f, 0.85f);
        Material charcoalMetal = RealisticPbrGenerator.LitSolid("Spa_CharcoalMetal", new Color(0.20f, 0.22f, 0.25f), 0.58f, 0.75f);
        Material chrome = RealisticPbrGenerator.LitSolid("Spa_Chrome", new Color(0.88f, 0.90f, 0.92f), 0.92f, 0.94f);
        Material stainless = RealisticPbrGenerator.LitSolid("Spa_Stainless", new Color(0.78f, 0.80f, 0.82f), 0.78f, 0.86f);
        Material ceramicCream = RealisticPbrGenerator.LitSolid("Spa_CeramicCream", new Color(0.95f, 0.94f, 0.91f), 0.76f, 0.02f);
        Material linenBeige = RealisticPbrGenerator.LitSolid("Spa_LinenBeige", new Color(0.86f, 0.81f, 0.74f), 0.14f);
        Material linenTerracotta = RealisticPbrGenerator.LitSolid("Spa_LinenTerracotta", new Color(0.74f, 0.42f, 0.32f), 0.16f);
        Material linenSage = RealisticPbrGenerator.LitSolid("Spa_LinenSage", new Color(0.54f, 0.64f, 0.56f), 0.16f);
        Material terracottaPot = RealisticPbrGenerator.LitPbr("Spa_Terracotta", "Plaster", new Color(0.68f, 0.40f, 0.29f), 0.24f, 0.0f, new Vector2(2f, 2f), 0.7f);
        Material leafRich = RealisticPbrGenerator.LitSolid("Spa_LeafRich", new Color(0.24f, 0.43f, 0.22f), 0.36f);
        Material leafDeep = RealisticPbrGenerator.LitSolid("Spa_LeafDeep", new Color(0.16f, 0.32f, 0.16f), 0.32f);
        Material spaTeal = RealisticPbrGenerator.LitSolid("Spa_DeepTeal", new Color(0.19f, 0.48f, 0.54f), 0.74f, 0.10f);

        Transform room = factory.Find("Room");
        if (room != null)
        {
            foreach (MeshRenderer mr in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = mr.name;
                if (n.StartsWith("FloorWhite")) mr.sharedMaterial = marbleWhite;
                else if (n.StartsWith("FloorBlush")) mr.sharedMaterial = travertine;
                else if (n == "FloorBase") mr.sharedMaterial = groutDark;
                else if (n.StartsWith("WallTiles")) mr.sharedMaterial = subwayTile;
                else if (n.StartsWith("WallSide") || n == "WallBack") mr.sharedMaterial = plaster;
                else if (n == "RailL" || n == "RailR" || n == "RailBack" || n == "MirrorFrame" || n.StartsWith("KnobCap") || n.EndsWith("Arm") || n.EndsWith("Plate"))
                    mr.sharedMaterial = brass;
                else if (n.StartsWith("FramePost") || n == "FrameTop" || n == "StorageBand")
                    mr.sharedMaterial = charcoalMetal;
                else if (n == "TubPlinth") mr.sharedMaterial = travertine;
                else if (n == "TubStripe" || n.StartsWith("StepTread")) mr.sharedMaterial = warmOak;
                else if (n == "BathMat") mr.sharedMaterial = linenBeige;
                else if (n.StartsWith("Step") || n.StartsWith("StoragePlatform") || n.StartsWith("StorageSide")) mr.sharedMaterial = ceramicCream;
                else if (n == "StorageTray") mr.sharedMaterial = travertine;
                else if (n.StartsWith("Faucet") || n == "TowelRail") mr.sharedMaterial = chrome;
                else if (n.StartsWith("Towel0")) mr.sharedMaterial = linenTerracotta;
                else if (n.StartsWith("Towel1")) mr.sharedMaterial = linenBeige;
                else if (n.StartsWith("Towel2")) mr.sharedMaterial = linenSage;
                else if (n.EndsWith("Pot") || n.EndsWith("Band")) mr.sharedMaterial = terracottaPot;
                else if (n.Contains("Leaf"))
                {
                    bool dark = n.EndsWith("0") || n.EndsWith("2") || n.EndsWith("4") || n.EndsWith("6");
                    mr.sharedMaterial = dark ? leafDeep : leafRich;
                }
            }
        }

        // Restyle Collector & Washer from candy-pink plastic to modern architectural stainless + ceramic + teal/brass
        void RestyleMachine(Transform root)
        {
            if (root == null) return;
            foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr.sharedMaterial == null) continue;
                string matName = mr.sharedMaterial.name.ToLowerInvariant();
                string objName = mr.name.ToLowerInvariant();
                if (matName.Contains("glass") || objName.Contains("glass") || objName.Contains("pipe")) continue;
                if (matName.Contains("chrome") || objName.Contains("claw") || objName.Contains("arm"))
                    mr.sharedMaterial = stainless;
                else if (matName.Contains("pink"))
                    mr.sharedMaterial = objName.Contains("door") || objName.Contains("drum") || objName.Contains("tray") ? spaTeal : charcoalMetal;
                else if (matName.Contains("lightpink") || matName.Contains("blush"))
                    mr.sharedMaterial = brass;
                else if (matName.Contains("white") || matName.Contains("body"))
                    mr.sharedMaterial = ceramicCream;
            }
        }
        RestyleMachine(factory.Find("Collector"));
        RestyleMachine(factory.Find("Washer"));
    }

    static void OpenBackWallForMountain(Transform factory)
    {
        Transform room = factory.Find("Room");
        if (room != null)
        {
            foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n == "WallBack" || n == "WallTilesBack" || n == "RailBack" || n.StartsWith("Shelf") || n.StartsWith("Bottle") || n.StartsWith("Cap"))
                    t.gameObject.SetActive(false);
            }
        }

        // Sleek architectural charcoal-steel panoramic glass wall along back edge (z = 10.45)
        Transform win = FreshChild(factory, "PanoramicWindow");
        Material frameMat = RealisticPbrGenerator.LitSolid("Spa_WindowSteel", new Color(0.18f, 0.20f, 0.23f), 0.62f, 0.78f);
        Material sillMat = RealisticPbrGenerator.LitPbr("Spa_WindowSill", "Travertine", Color.white, 0.62f, 0f, new Vector2(4f, 1f), 0.7f);
        Material glassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PanoramicGlass.mat");
        if (glassMat == null)
        {
            glassMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(glassMat, "Assets/Materials/PanoramicGlass.mat");
        }
        glassMat.SetFloat("_Surface", 1f);
        glassMat.SetFloat("_Blend", 0f);
        glassMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        glassMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        glassMat.SetFloat("_ZWrite", 0f);
        glassMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glassMat.renderQueue = 3000;
        glassMat.SetColor("_BaseColor", new Color(0.78f, 0.90f, 0.96f, 0.14f));
        glassMat.SetFloat("_Smoothness", 0.95f);
        EditorUtility.SetDirty(glassMat);

        float wz = 10.48f;
        // Travertine low curb + charcoal-steel mullions + top transom beam
        Part(PrimitiveType.Cube, win, new Vector3(0f, FloorY + 0.22f, wz), Vector3.zero, new Vector3(10.30f, 0.44f, 0.28f), sillMat);
        Part(PrimitiveType.Cube, win, new Vector3(-5.05f, FloorY + 2.0f, wz), Vector3.zero, new Vector3(0.24f, 4.0f, 0.26f), frameMat);
        Part(PrimitiveType.Cube, win, new Vector3(5.05f, FloorY + 2.0f, wz), Vector3.zero, new Vector3(0.24f, 4.0f, 0.26f), frameMat);
        Part(PrimitiveType.Cube, win, new Vector3(-1.72f, FloorY + 2.0f, wz), Vector3.zero, new Vector3(0.14f, 4.0f, 0.20f), frameMat);
        Part(PrimitiveType.Cube, win, new Vector3(1.72f, FloorY + 2.0f, wz), Vector3.zero, new Vector3(0.14f, 4.0f, 0.20f), frameMat);
        Part(PrimitiveType.Cube, win, new Vector3(0f, FloorY + 3.92f, wz), Vector3.zero, new Vector3(10.36f, 0.22f, 0.28f), frameMat);

        // Full panoramic clear architectural glass panes
        GameObject pane = Part(PrimitiveType.Cube, win, new Vector3(0f, FloorY + 2.15f, wz), Vector3.zero, new Vector3(9.9f, 3.45f, 0.04f), glassMat);
        pane.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    /// <summary>
    /// Fills the entire space outside the bathroom walls with a sunlit architectural terrace,
    /// wooden deck, stone garden pathways, perimeter cedar fences, lush trees/shrubs, spa bench,
    /// and a rear concrete collection yard beneath the Duck Mountain so zero empty void is ever visible.
    /// </summary>
    static void BuildOutdoorArchitecture(Transform factory)
    {
        Transform world = FreshChild(factory, "OutdoorWorld");

        Material grassMat = RealisticPbrGenerator.LitPbr("Out_Grass", "GrassLawn", Color.white, 0.14f, 0f, new Vector2(18f, 18f), 0.9f);
        Material deckMat = RealisticPbrGenerator.LitPbr("Out_WoodDeck", "WoodOak", new Color(0.95f, 0.91f, 0.86f), 0.36f, 0f, new Vector2(5f, 8f), 0.9f);
        Material concreteMat = RealisticPbrGenerator.LitPbr("Out_Concrete", "ConcreteYard", Color.white, 0.28f, 0f, new Vector2(6f, 4f), 0.85f);
        Material stoneWallMat = RealisticPbrGenerator.LitPbr("Out_StoneWall", "Travertine", new Color(0.90f, 0.87f, 0.82f), 0.35f, 0f, new Vector2(6f, 1.5f), 0.95f);
        Material extPlaster = RealisticPbrGenerator.LitPbr("Out_ExtPlaster", "Plaster", new Color(0.86f, 0.83f, 0.79f), 0.16f, 0f, new Vector2(4f, 2f), 0.7f);
        Material wallCapMat = RealisticPbrGenerator.LitSolid("Out_WallCap", new Color(0.24f, 0.25f, 0.27f), 0.55f, 0.65f);
        Material cedarMat = RealisticPbrGenerator.LitPbr("Out_CedarFence", "WoodOak", new Color(0.76f, 0.56f, 0.38f), 0.28f, 0f, new Vector2(4f, 2f), 0.85f);
        Material foliageA = RealisticPbrGenerator.LitSolid("Out_FoliageA", new Color(0.22f, 0.42f, 0.19f), 0.26f);
        Material foliageB = RealisticPbrGenerator.LitSolid("Out_FoliageB", new Color(0.30f, 0.50f, 0.24f), 0.28f);
        Material foliageDark = RealisticPbrGenerator.LitSolid("Out_FoliageDark", new Color(0.15f, 0.31f, 0.14f), 0.24f);
        Material trunkMat = RealisticPbrGenerator.LitPbr("Out_Trunk", "WoodOak", new Color(0.45f, 0.33f, 0.22f), 0.18f, 0f, new Vector2(1f, 3f), 0.9f);
        Material crateMat = RealisticPbrGenerator.LitPbr("Out_Crate", "WoodOak", new Color(0.84f, 0.68f, 0.46f), 0.25f, 0f, new Vector2(2f, 2f), 0.8f);
        Material terracotta = RealisticPbrGenerator.LitPbr("Out_Terracotta", "Plaster", new Color(0.68f, 0.38f, 0.27f), 0.24f, 0f, new Vector2(2f, 2f), 0.7f);

        // 1. Expansive sunlit garden lawn ground plane (fills every angle/aspect ratio cleanly)
        GameObject lawn = Part(PrimitiveType.Cube, world, new Vector3(0f, FloorY - 0.26f, 6f), Vector3.zero, new Vector3(72f, 0.20f, 72f), grassMat);
        lawn.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        // 2. Architectural teak veranda deck wrapping left, right & front of the bathroom
        Part(PrimitiveType.Cube, world, new Vector3(-7.7f, FloorY - 0.11f, 2.8f), Vector3.zero, new Vector3(4.8f, 0.18f, 16.0f), deckMat);
        Part(PrimitiveType.Cube, world, new Vector3(7.7f, FloorY - 0.11f, 2.8f), Vector3.zero, new Vector3(4.8f, 0.18f, 16.0f), deckMat);
        Part(PrimitiveType.Cube, world, new Vector3(0f, FloorY - 0.11f, -6.5f), Vector3.zero, new Vector3(20.2f, 0.18f, 5.2f), concreteMat);

        // 3. Rear concrete Duck Collection Yard behind the panoramic window (z = 10.6..21.0)
        Part(PrimitiveType.Cube, world, new Vector3(0f, FloorY - 0.10f, 15.8f), Vector3.zero, new Vector3(20.4f, 0.20f, 10.8f), concreteMat);

        // 4. Exterior plaster wall cladding + architectural bronze cutaway top caps along bathroom walls
        Part(PrimitiveType.Cube, world, new Vector3(-5.42f, 0.35f, 3.25f), Vector3.zero, new Vector3(0.24f, 4.02f, 14.90f), extPlaster);
        Part(PrimitiveType.Cube, world, new Vector3(5.42f, 0.35f, 3.25f), Vector3.zero, new Vector3(0.24f, 4.02f, 14.90f), extPlaster);
        Part(PrimitiveType.Cube, world, new Vector3(-5.32f, 2.38f, 3.25f), Vector3.zero, new Vector3(0.46f, 0.10f, 15.00f), wallCapMat);
        Part(PrimitiveType.Cube, world, new Vector3(5.32f, 2.38f, 3.25f), Vector3.zero, new Vector3(0.46f, 0.10f, 15.00f), wallCapMat);
        // Low front architectural stone threshold curb
        Part(PrimitiveType.Cube, world, new Vector3(0f, FloorY + 0.04f, -4.12f), Vector3.zero, new Vector3(10.8f, 0.14f, 0.32f), stoneWallMat);

        // 5. Garden perimeter stone walls & cedar privacy fencing along outer patio edges
        Part(PrimitiveType.Cube, world, new Vector3(-10.1f, FloorY + 0.55f, 5.5f), Vector3.zero, new Vector3(0.32f, 1.30f, 29.0f), stoneWallMat);
        Part(PrimitiveType.Cube, world, new Vector3(10.1f, FloorY + 0.55f, 5.5f), Vector3.zero, new Vector3(0.32f, 1.30f, 29.0f), stoneWallMat);
        Part(PrimitiveType.Cube, world, new Vector3(-10.1f, FloorY + 1.55f, 5.5f), Vector3.zero, new Vector3(0.14f, 0.85f, 28.8f), cedarMat);
        Part(PrimitiveType.Cube, world, new Vector3(10.1f, FloorY + 1.55f, 5.5f), Vector3.zero, new Vector3(0.14f, 0.85f, 28.8f), cedarMat);
        // Rear yard retaining wall behind the Duck Mountain
        Part(PrimitiveType.Cube, world, new Vector3(0f, FloorY + 0.85f, 21.1f), Vector3.zero, new Vector3(20.6f, 1.90f, 0.45f), stoneWallMat);
        // Front garden stepping stones leading toward the bathroom entrance
        for (int i = 0; i < 4; i++)
            Part(PrimitiveType.Cube, world, new Vector3(-1.8f + i * 1.2f, FloorY - 0.01f, -5.8f - (i % 2) * 0.45f), Vector3.zero, new Vector3(0.95f, 0.06f, 0.65f), stoneWallMat);

        // 6. Left patio details: wooden spa bench + terracotta planters + cypress trees + bushes
        Transform bench = ChildOf(world, "PatioBench");
        bench.position = new Vector3(-7.4f, FloorY, 1.5f);
        Part(PrimitiveType.Cube, bench, new Vector3(0f, 0.46f, 0f), Vector3.zero, new Vector3(0.85f, 0.10f, 2.5f), cedarMat);
        Part(PrimitiveType.Cube, bench, new Vector3(0f, 0.22f, -1.0f), Vector3.zero, new Vector3(0.75f, 0.42f, 0.14f), wallCapMat);
        Part(PrimitiveType.Cube, bench, new Vector3(0f, 0.22f, 1.0f), Vector3.zero, new Vector3(0.75f, 0.42f, 0.14f), wallCapMat);

        // 7. Right patio details: architectural stone planter bed + decorative crates near rear yard
        Part(PrimitiveType.Cube, world, new Vector3(7.6f, FloorY + 0.28f, 2.2f), Vector3.zero, new Vector3(1.6f, 0.56f, 4.4f), stoneWallMat);
        AddBushCluster(world, new Vector3(7.6f, FloorY + 0.68f, 1.0f), 0.72f, foliageA, foliageDark);
        AddBushCluster(world, new Vector3(7.6f, FloorY + 0.72f, 2.3f), 0.82f, foliageB, foliageA);
        AddBushCluster(world, new Vector3(7.6f, FloorY + 0.68f, 3.6f), 0.70f, foliageDark, foliageA);

        // Wooden duck delivery crates stacked in the rear concrete collection yard flanking the mountain
        Part(PrimitiveType.Cube, world, new Vector3(-7.4f, FloorY + 0.50f, 13.0f), new Vector3(0f, 12f, 0f), new Vector3(1.3f, 1.0f, 1.3f), crateMat);
        Part(PrimitiveType.Cube, world, new Vector3(-7.3f, FloorY + 1.42f, 13.1f), new Vector3(0f, -8f, 0f), new Vector3(1.1f, 0.85f, 1.1f), crateMat);
        Part(PrimitiveType.Cube, world, new Vector3(7.5f, FloorY + 0.50f, 13.4f), new Vector3(0f, -16f, 0f), new Vector3(1.4f, 1.0f, 1.2f), crateMat);
        Part(PrimitiveType.Cube, world, new Vector3(7.9f, FloorY + 0.42f, 11.7f), new Vector3(0f, 22f, 0f), new Vector3(1.0f, 0.84f, 1.0f), crateMat);

        // 8. Lush botanical cypress/olive trees & bushes framing left, right, front & rear garden
        AddTree(world, new Vector3(-8.2f, FloorY, -3.2f), 1.15f, trunkMat, foliageA, foliageDark, terracotta);
        AddTree(world, new Vector3(-8.4f, FloorY, 6.8f), 1.30f, trunkMat, foliageB, foliageA, terracotta);
        AddTree(world, new Vector3(8.2f, FloorY, -3.0f), 1.10f, trunkMat, foliageA, foliageB, terracotta);
        AddTree(world, new Vector3(8.5f, FloorY, 7.2f), 1.35f, trunkMat, foliageDark, foliageA, terracotta);
        AddTree(world, new Vector3(-8.2f, FloorY, 17.5f), 1.55f, trunkMat, foliageA, foliageDark, null);
        AddTree(world, new Vector3(8.4f, FloorY, 17.8f), 1.50f, trunkMat, foliageB, foliageDark, null);

        AddBushCluster(world, new Vector3(-6.4f, FloorY + 0.35f, -5.4f), 0.88f, foliageB, foliageDark);
        AddBushCluster(world, new Vector3(6.4f, FloorY + 0.35f, -5.4f), 0.92f, foliageA, foliageDark);
        AddBushCluster(world, new Vector3(-9.0f, FloorY + 0.42f, 3.8f), 1.05f, foliageDark, foliageB);
        AddBushCluster(world, new Vector3(9.0f, FloorY + 0.42f, -0.5f), 0.95f, foliageA, foliageDark);
        AddBushCluster(world, new Vector3(-12.2f, FloorY + 0.65f, 2.0f), 1.55f, foliageA, foliageDark);
        AddBushCluster(world, new Vector3(12.2f, FloorY + 0.65f, 3.0f), 1.60f, foliageB, foliageDark);
        AddBushCluster(world, new Vector3(-11.8f, FloorY + 0.65f, 10.5f), 1.65f, foliageDark, foliageA);
        AddBushCluster(world, new Vector3(11.8f, FloorY + 0.65f, 11.0f), 1.65f, foliageA, foliageB);
    }

    static void AddTree(Transform parent, Vector3 basePos, float scale, Material trunkMat, Material leafA, Material leafB, Material potMat)
    {
        Transform t = new GameObject("GardenTree").transform;
        t.SetParent(parent, false);
        t.position = basePos;
        t.localScale = Vector3.one * scale;
        float y = 0f;
        if (potMat != null)
        {
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.32f, 0f), Vector3.zero, new Vector3(0.76f, 0.32f, 0.76f), potMat);
            y = 0.45f;
        }
        Part(PrimitiveType.Cylinder, t, new Vector3(0f, y + 0.65f, 0f), Vector3.zero, new Vector3(0.18f, 0.65f, 0.18f), trunkMat);
        Part(PrimitiveType.Sphere, t, new Vector3(0f, y + 1.55f, 0f), Vector3.zero, new Vector3(1.15f, 1.35f, 1.15f), leafA);
        Part(PrimitiveType.Sphere, t, new Vector3(0.32f, y + 1.30f, 0.20f), Vector3.zero, new Vector3(0.82f, 0.85f, 0.82f), leafB);
        Part(PrimitiveType.Sphere, t, new Vector3(-0.30f, y + 1.42f, -0.22f), Vector3.zero, new Vector3(0.78f, 0.88f, 0.78f), leafB);
        Part(PrimitiveType.Sphere, t, new Vector3(0.05f, y + 2.05f, -0.05f), Vector3.zero, new Vector3(0.70f, 0.76f, 0.70f), leafA);
    }

    static void AddBushCluster(Transform parent, Vector3 pos, float scale, Material leafA, Material leafB)
    {
        Transform b = new GameObject("GardenBush").transform;
        b.SetParent(parent, false);
        b.position = pos;
        b.localScale = Vector3.one * scale;
        Part(PrimitiveType.Sphere, b, Vector3.zero, Vector3.zero, new Vector3(1.1f, 0.75f, 1.0f), leafA);
        Part(PrimitiveType.Sphere, b, new Vector3(0.42f, -0.06f, 0.25f), Vector3.zero, new Vector3(0.78f, 0.62f, 0.76f), leafB);
        Part(PrimitiveType.Sphere, b, new Vector3(-0.38f, -0.08f, -0.20f), Vector3.zero, new Vector3(0.80f, 0.60f, 0.74f), leafB);
    }

    static DuckMountain BuildDuckMountain(Transform factory, GoalTracker goal, Object duckPrefab)
    {
        Transform root = FreshChild(factory, "DuckMountain");
        root.position = new Vector3(0f, FloorY, 13.8f);

        // Custom GPU-instanced realistic wet-mud + yellow rubber duck peek-through shader
        Material mudMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MountainDuckMud.mat");
        Shader instShader = Shader.Find("DuckWash/MuddyDuckInstanced");
        if (mudMat == null)
        {
            mudMat = new Material(instShader != null ? instShader : Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mudMat, "Assets/Materials/MountainDuckMud.mat");
        }
        else if (instShader != null && mudMat.shader != instShader)
        {
            mudMat.shader = instShader;
        }
        mudMat.SetColor("_BaseColor", new Color(0.96f, 0.79f, 0.16f, 0.55f));
        mudMat.SetColor("_MudColor", new Color(0.32f, 0.22f, 0.13f, 1f));
        mudMat.SetColor("_DarkMudColor", new Color(0.17f, 0.11f, 0.06f, 1f));
        mudMat.SetFloat("_MudAmount", 0.62f);
        mudMat.SetFloat("_Smoothness", 0.45f);
        mudMat.enableInstancing = true;
        EditorUtility.SetDirty(mudMat);

        // Normal-mapped wet mud terrain core underneath the 420 multi-tone instanced ducks
        Material coreMat = RealisticPbrGenerator.LitPbr("MountainCoreMud", "MudTerrain", Color.white, 0.34f, 0f, new Vector2(4f, 3f), 1.2f);

        Transform coreGroup = ChildOf(root, "MoundCore");
        // Compact inner shadow core tucked snugly INSIDE the 580-duck shell so only tightly packed muddy ducks show on the surface
        GameObject mainLobe = Part(PrimitiveType.Sphere, coreGroup, new Vector3(0f, 0.20f, 0.72f), Vector3.zero, new Vector3(6.9f, 5.2f, 3.6f), coreMat);
        GameObject leftLobe = Part(PrimitiveType.Sphere, coreGroup, new Vector3(-2.3f, 0.05f, 0.55f), Vector3.zero, new Vector3(4.2f, 3.6f, 3.0f), coreMat);
        GameObject rightLobe = Part(PrimitiveType.Sphere, coreGroup, new Vector3(2.4f, 0.05f, 0.55f), Vector3.zero, new Vector3(4.2f, 3.6f, 3.0f), coreMat);
        mainLobe.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        leftLobe.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        rightLobe.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        var mountain = root.gameObject.AddComponent<DuckMountain>();
        var so = new SerializedObject(mountain);
        so.FindProperty("goal").objectReferenceValue = goal;
        so.FindProperty("duckPrefab").objectReferenceValue = duckPrefab;
        so.FindProperty("instancedMudMaterial").objectReferenceValue = mudMat;
        so.FindProperty("moundCore").objectReferenceValue = coreGroup;
        so.FindProperty("moundExtents").vector3Value = new Vector3(5.2f, 4.4f, 3.0f);
        so.ApplyModifiedPropertiesWithoutUndo();
        return mountain;
    }
}
