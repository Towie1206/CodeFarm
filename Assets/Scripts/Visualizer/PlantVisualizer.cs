// ═══════════════════════════════════════════════════════════════
// PlantVisualizer.cs  –  Hiển thị plant prefab lấy từ PlantVisualCatalog.
// Unity primitives chỉ còn là fallback an toàn khi catalog chưa được author.
// ═══════════════════════════════════════════════════════════════
// Cây được cố ý làm lớn và dày khi nhìn từ camera gameplay. Nông trại
// hiển thị nhiều ô cùng lúc nên cây gọn trong một tile sẽ trở nên quá nhỏ.
// Bề ngang được phép tràn nhẹ qua ô bên cạnh để silhouette vẫn đọc rõ.
// ═══════════════════════════════════════════════════════════════
using UnityEngine;

public static class PlantVisualizer
{
    private const string AssetPresentationName = "AssetPresentation";
    private const string CatalogResourceName = "PlantVisualCatalog";
    // ── Chỉnh 2 số này để đổi size TẤT CẢ cây cùng lúc ──────────────
    private const float WIDTH_SCALE = 2.0f;
    private const float HEIGHT_SCALE = 2.0f;

    // Khoảng đệm nhỏ trên mặt tile - tránh z-fighting (2 mặt phẳng
    // trùng nhau gây nhấp nháy hình ảnh), không phải chỗ chỉnh size.
    private const float GROUND_OFFSET = 0.02f;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static Material _sharedMaterial;
    private static MaterialPropertyBlock _colorBlock;
    private static PlantVisualCatalog _catalog;
    private static bool _catalogLoaded;

    // ── Tạo hình khi cây được trồng ────────────────────────────────
    public static GameObject CreateVisual(EntityType type, Transform parent)
    {
        var root = new GameObject("PlantVisual_" + type);
        root.transform.SetParent(parent, false);
        PlaceRootOnTileSurface(root.transform, parent);

        if (!TryBuildAssetVisual(type, root))
        {
            // Safe fallback for projects/scenes opened before the generated
            // catalog has been authored.
            switch (type)
            {
                case EntityType.Grass: BuildGrass(root); break;
                case EntityType.Bush: BuildBush(root); break;
                case EntityType.Tree: BuildTree(root); break;
                case EntityType.Carrot: BuildCarrot(root); break;
                case EntityType.Sunflower: BuildSunflower(root); break;
                case EntityType.Pumpkin: BuildPumpkin(root); break;
                case EntityType.Cactus: BuildCactus(root); break;
            }
        }
        return root;
    }

    // ── Cập nhật theo trạng thái - gọi mỗi frame từ GridManager.Update() ──
    public static void UpdateVisual(GameObject visual, PlantBase plant)
    {
        if (visual == null || plant == null) return;

        float growScale = Mathf.Lerp(0.5f, 1f, plant.GrowProgress);
        Transform assetPresentation = visual.transform.Find(AssetPresentationName);
        if (assetPresentation != null)
        {
            Vector3 stateScale = Vector3.one;
            switch (plant)
            {
                case SunflowerPlant sunflower:
                    float petalScale = Mathf.Lerp(0.84f, 1.16f, sunflower.Petals / 15f);
                    stateScale = new Vector3(petalScale, Mathf.Lerp(0.94f, 1.04f,
                        sunflower.Petals / 15f), petalScale);
                    break;
                case CactusPlant cactus:
                    float cactusScale = Mathf.Lerp(0.72f, 1.24f, cactus.Size / 9f);
                    stateScale = Vector3.one * cactusScale;
                    break;
                case PumpkinPlant pumpkin:
                    SetAssetTint(assetPresentation, pumpkin.IsDead
                        ? new Color(0.32f, 0.18f, 0.10f)
                        : (Color?)null);
                    break;
            }

            visual.transform.localScale = stateScale * growScale;
            return;
        }

        // Primitive fallback keeps the original continuous growth behavior.
        visual.transform.localScale = Vector3.one * growScale;

        switch (plant)
        {
            case SunflowerPlant sf:
                {
                    var head = visual.transform.Find("SunflowerHead");
                    if (head != null)
                    {
                        float petalScale = Mathf.Lerp(0.6f, 1.3f, sf.Petals / 15f);
                        float topOfStem = GROUND_OFFSET + SunflowerStemHeight * HEIGHT_SCALE;
                        ApplySphereTransform(head,
                            SunflowerHeadWidth * WIDTH_SCALE * petalScale,
                            SunflowerHeadHeight * HEIGHT_SCALE * petalScale,
                            topOfStem);
                    }
                    break;
                }
            case CactusPlant cc:
                {
                    var body = visual.transform.Find("CactusBody");
                    if (body != null)
                    {
                        float sizeScale = Mathf.Lerp(0.6f, 1.4f, cc.Size / 9f);
                        ApplyCylinderTransform(body,
                            CactusDiameter * WIDTH_SCALE * sizeScale,
                            CactusHeight * HEIGHT_SCALE * sizeScale,
                            GROUND_OFFSET);
                    }
                    break;
                }
            case PumpkinPlant pp:
                {
                    var body = visual.transform.Find("PumpkinBody");
                    if (body != null && pp.IsDead)
                    {
                        var r = body.GetComponent<Renderer>();
                        if (r != null) SetRendererColor(r, new Color(0.32f, 0.18f, 0.10f));
                    }
                    break;
                }
        }
    }

    // ─────────────────────────────────────────────────────────────
    #region Build shapes - từng loại cây
    // Mỗi hàm dùng CylinderAt()/SphereAt(). Bề ngang cố tình lớn hơn tile ở
    // một số loại cây để nông trại không bị thưa và cây không biến thành chấm.

    private static void BuildGrass(GameObject root)
    {
        float diameter = 0.11f * WIDTH_SCALE;
        float height = 0.20f * HEIGHT_SCALE;

        // 35 bụi cỏ rải quanh gần hết ô đất để giữ mật độ từ camera xa.
        int count = 35;
        for (int i = 0; i < count; i++)
        {
            float angle = i * (360f / count) + Random.Range(-15f, 15f);
            var blade = CylinderAt(root.transform, diameter, height, GROUND_OFFSET,
                new Color(0.35f, 0.72f, 0.28f));
            blade.transform.localPosition += new Vector3(
                Random.Range(-4f, 3f), 0, Random.Range(-4f, 3.5f));
            blade.transform.localRotation = Quaternion.Euler(
                Random.Range(-8f, 8f), angle, Random.Range(-8f, 8f));
        }
    }

    private static void BuildBush(GameObject root)
    {
        float width = 0.62f * WIDTH_SCALE;
        float height = 0.34f * HEIGHT_SCALE;
        SphereAt(root.transform, width, height, GROUND_OFFSET,
            new Color(0.22f, 0.52f, 0.18f));
    }

    private static void BuildTree(GameObject root)
    {
        float trunkD = 0.35f * WIDTH_SCALE;
        float trunkH = 0.25f * HEIGHT_SCALE;
        CylinderAt(root.transform, trunkD, trunkH, GROUND_OFFSET,
            new Color(0.42f, 0.27f, 0.12f));

        float topOfTrunk = GROUND_OFFSET + trunkH;
        float foliageW = 1.5f * WIDTH_SCALE;
        float foliageH = 0.32f * HEIGHT_SCALE;
        SphereAt(root.transform, foliageW, foliageH, topOfTrunk,
            new Color(0.14f, 0.42f, 0.15f));
    }

    private static void BuildCarrot(GameObject root)
    {
        // 9 cụm cà rốt rải rộng để luống cây nhìn dày từ camera gameplay.
        Vector2[] offsets =
        {
            new Vector2(0f, 0f),
            new Vector2(1.8f, 0f),
            new Vector2(-1.8f, 0f),
            new Vector2(0f, 2.6f),
            new Vector2(1.8f, 2.6f),
            new Vector2(-1.8f, 2.6f),
            new Vector2(0f, -2.6f),
            new Vector2(1.8f, -2.6f),
            new Vector2(-1.8f, -2.6f),
        };

        float bodyD = 0.52f * WIDTH_SCALE;
        float bodyH = 0.26f * HEIGHT_SCALE;

        foreach (var off in offsets)
        {
            var carrotRoot = new GameObject("CarrotUnit");
            carrotRoot.transform.SetParent(root.transform, false);
            carrotRoot.transform.localPosition = new Vector3(off.x, 0, off.y);

            CylinderAt(carrotRoot.transform, bodyD, bodyH, GROUND_OFFSET,
                new Color(1f, 0.50f, 0f));

            float topOfBody = GROUND_OFFSET + bodyH;
            for (int i = 0; i < 3; i++)
            {
                var leaf = CylinderAt(carrotRoot.transform,
                    0.1f * WIDTH_SCALE, 0.15f * HEIGHT_SCALE, topOfBody,
                    new Color(0.20f, 0.60f, 0.20f));
                leaf.transform.localPosition += new Vector3(
                    Random.Range(-0.06f, 0.06f), 0, Random.Range(-0.06f, 0.06f));
            }
        }
    }

    // Các số của Sunflower cần dùng lại trong UpdateVisual() (khi Petals
    // đổi) nên tách thành hằng số riêng thay vì viết trực tiếp trong hàm.
    private const float SunflowerStemHeight = 0.24f;
    private const float SunflowerHeadWidth = 0.96f;
    private const float SunflowerHeadHeight = 0.14f;

    private static void BuildSunflower(GameObject root)
    {
        float stemD = 0.06f * WIDTH_SCALE;
        float stemH = SunflowerStemHeight * HEIGHT_SCALE;
        CylinderAt(root.transform, stemD, stemH, GROUND_OFFSET,
            new Color(0.20f, 0.50f, 0.16f));

        float topOfStem = GROUND_OFFSET + stemH;
        var head = SphereAt(root.transform,
            SunflowerHeadWidth * WIDTH_SCALE, SunflowerHeadHeight * HEIGHT_SCALE,
            topOfStem, new Color(1f, 0.86f, 0.10f));
        head.name = "SunflowerHead";   // UpdateVisual() tìm theo tên này
    }

    // Tương tự Cactus - tách hằng số để UpdateVisual() dùng lại đúng công thức.
    private const float CactusDiameter = 0.96f;
    private const float CactusHeight = 0.50f;

    private static void BuildCactus(GameObject root)
    {
        var body = CylinderAt(root.transform,
            CactusDiameter * WIDTH_SCALE, CactusHeight * HEIGHT_SCALE,
            GROUND_OFFSET, new Color(0.14f, 0.55f, 0.36f));
        body.name = "CactusBody";      // UpdateVisual() tìm theo tên này
    }

    private static void BuildPumpkin(GameObject root)
    {
        float width = 3.28f * WIDTH_SCALE;
        float height = 0.37f * HEIGHT_SCALE;
        var body = SphereAt(root.transform, width, height, GROUND_OFFSET,
            new Color(0.95f, 0.50f, 0.05f));
        float foliageW = .5f * WIDTH_SCALE;
        float foliageH = 0.09f * HEIGHT_SCALE;
        SphereAt(root.transform, foliageW, foliageH, GROUND_OFFSET + .7f,
            new Color(0.14f, 0.42f, 0.15f));
        body.name = "PumpkinBody";      // UpdateVisual() tìm theo tên này
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Helper - tính hình học ĐÚNG, tự neo đáy vào mặt đất

    // Unity Cylinder mặc định: cao 2 đơn vị, đường kính 1 đơn vị, tâm ở
    // GIỮA (không phải ở đáy). Vì vậy: scale Y = height/2 (nửa chiều cao
    // thật), và vị trí tâm phải = baseY + scaleY để ĐÁY hình chạm đúng baseY.
    private static void ApplyCylinderTransform(Transform t, float diameter, float height, float baseY)
    {
        float sy = height / 2f;
        t.localScale = new Vector3(diameter, sy, diameter);
        t.localPosition = new Vector3(0, baseY + sy, 0);
    }

    // Unity Sphere mặc định: đường kính 1 đơn vị theo mọi trục, tâm ở
    // GIỮA. heightDiameter có thể khác widthDiameter để làm dẹt (đầu hoa,
    // bí ngô). Vị trí tâm = baseY + heightDiameter/2 để ĐÁY chạm baseY.
    private static void ApplySphereTransform(Transform t, float widthDiameter, float heightDiameter, float baseY)
    {
        t.localScale = new Vector3(widthDiameter, heightDiameter, widthDiameter);
        t.localPosition = new Vector3(0, baseY + heightDiameter / 2f, 0);
    }

    private static GameObject CylinderAt(Transform parent, float diameter, float height, float baseY, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.transform.SetParent(parent, false);
        ApplyCylinderTransform(go.transform, diameter, height, baseY);
        Finalize(go, color);
        return go;
    }

    private static GameObject SphereAt(Transform parent, float widthDiameter, float heightDiameter, float baseY, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.SetParent(parent, false);
        ApplySphereTransform(go.transform, widthDiameter, heightDiameter, baseY);
        Finalize(go, color);
        return go;
    }

    private static void Finalize(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();

        if (renderer != null)
        {
            renderer.sharedMaterial = SharedMaterial;
            SetRendererColor(renderer, color);
        }

        var col = go.GetComponent<Collider>();
        if (col != null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) Object.DestroyImmediate(col);
            else
#endif
                Object.Destroy(col);
        }
    }

    private static void PlaceRootOnTileSurface(Transform root, Transform tile)
    {
        float surfaceY = tile.position.y;
        Renderer tileRenderer = tile.GetComponent<Renderer>();
        if (tileRenderer != null) surfaceY = tileRenderer.bounds.max.y;
        root.position = new Vector3(tile.position.x, surfaceY + 0.01f, tile.position.z);
    }

    private static bool TryBuildAssetVisual(EntityType type, GameObject root)
    {
        if (!_catalogLoaded)
        {
            _catalog = Resources.Load<PlantVisualCatalog>(CatalogResourceName);
            _catalogLoaded = true;
        }
        if (_catalog == null || !_catalog.TryGet(type, out PlantVisualCatalog.Entry entry))
            return false;

        GameObject presentation = new GameObject(AssetPresentationName);
        presentation.transform.SetParent(root.transform, false);

        int count = Mathf.Clamp(entry.instanceCount, 1, 9);
        for (int i = 0; i < count; i++)
        {
            GameObject placement = new GameObject(
                entry.prefab.name + (count > 1 ? $"_{i + 1:00}" : string.Empty));
            placement.transform.SetParent(presentation.transform, false);

            GameObject orientation = new GameObject("Orientation");
            orientation.transform.SetParent(placement.transform, false);

            GameObject instance = Object.Instantiate(entry.prefab, orientation.transform);
            instance.name = "Model";
            // Preserve the authored/imported root transform. Several FBX files
            // use a root-axis conversion; overwriting it makes otherwise
            // upright child meshes (such as the Pumpkin stem) lie sideways.
            instance.transform.localPosition = entry.prefab.transform.localPosition;
            instance.transform.localRotation = entry.prefab.transform.localRotation;
            instance.transform.localScale = entry.prefab.transform.localScale;

            RemoveRuntimeSceneComponents(instance);

            float yaw = entry.randomizeYaw ? DeterministicYaw(root.transform.parent, type, i) : 0f;
            orientation.transform.localRotation = Quaternion.AngleAxis(yaw, Vector3.up) *
                                                  Quaternion.Euler(entry.rotationEuler);
            RemoveRuntimeColliders(instance);

            Vector2 scatter = entry.useGridLayout
                ? GridOffset(i, count, entry.scatterRadius)
                : ScatterOffset(i, count, entry.scatterRadius, yaw);
            // Keep rotation on the model and non-uniform world scaling on an
            // unrotated wrapper. Otherwise a 90-degree FBX correction swaps
            // the intended width/height axes and stretches the plant.
            NormalizeAndPlace(placement, root.transform, entry.instanceWidth,
                entry.instanceHeight, entry.groundSinkRatio, scatter);
        }

        return presentation.GetComponentsInChildren<Renderer>(true).Length > 0;
    }

    private static void NormalizeAndPlace(GameObject instance, Transform root,
        float targetWidth, float targetHeight, float groundSinkRatio, Vector2 worldOffset)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Bounds bounds = CombinedBounds(renderers);
        float sourceWidth = Mathf.Max(bounds.size.x, bounds.size.z);
        float horizontalScale = targetWidth / Mathf.Max(0.0001f, sourceWidth);
        float verticalScale = targetHeight / Mathf.Max(0.0001f, bounds.size.y);
        Vector3 original = instance.transform.localScale;
        instance.transform.localScale = new Vector3(
            original.x * horizontalScale,
            original.y * verticalScale,
            original.z * horizontalScale);

        bounds = CombinedBounds(renderers);
        Vector3 targetCenter = root.position + new Vector3(worldOffset.x, 0f, worldOffset.y);
        float groundSink = bounds.size.y * Mathf.Clamp01(groundSinkRatio);
        instance.transform.position += new Vector3(
            targetCenter.x - bounds.center.x,
            root.position.y - bounds.min.y - groundSink,
            targetCenter.z - bounds.center.z);
    }

    private static Bounds CombinedBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static Vector2 ScatterOffset(int index, int count, float radius, float yaw)
    {
        if (count <= 1 || radius <= 0f) return Vector2.zero;
        float angle = (45f + index * 360f / count + yaw * 0.17f) * Mathf.Deg2Rad;
        float ring = radius * (index % 3 == 0 ? 0.82f : 1f);
        return new Vector2(Mathf.Cos(angle) * ring, Mathf.Sin(angle) * ring);
    }

    private static Vector2 GridOffset(int index, int count, float halfExtent)
    {
        if (count <= 1 || halfExtent <= 0f) return Vector2.zero;
        int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
        int rows = Mathf.CeilToInt(count / (float)columns);
        int row = index / columns;
        int column = index % columns;
        float x = columns <= 1 ? 0f : Mathf.Lerp(-halfExtent, halfExtent,
            column / (float)(columns - 1));
        float z = rows <= 1 ? 0f : Mathf.Lerp(-halfExtent, halfExtent,
            row / (float)(rows - 1));
        return new Vector2(x, z);
    }

    private static float DeterministicYaw(Transform tile, EntityType type, int index)
    {
        Vector3 position = tile != null ? tile.position : Vector3.zero;
        int hash = Mathf.RoundToInt(position.x * 73856093f) ^
                   Mathf.RoundToInt(position.z * 19349663f) ^
                   ((int)type * 83492791) ^ (index * 265443576);
        return (hash & 1023) * (360f / 1024f);
    }

    private static void RemoveRuntimeColliders(GameObject instance)
    {
        Collider[] colliders = instance.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++) SafeDestroy(colliders[i]);
    }

    private static void RemoveRuntimeSceneComponents(GameObject instance)
    {
        // Third-party plant models occasionally ship with their DCC preview
        // rig. Disable immediately so even a stale generated prefab can never
        // render or listen for one frame, then remove the component safely.
        Camera[] cameras = instance.GetComponentsInChildren<Camera>(true);
        for (int i = 0; i < cameras.Length; i++)
        {
            cameras[i].enabled = false;
            SafeDestroy(cameras[i]);
        }

        Light[] lights = instance.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            lights[i].enabled = false;
            SafeDestroy(lights[i]);
        }

        AudioListener[] listeners = instance.GetComponentsInChildren<AudioListener>(true);
        for (int i = 0; i < listeners.Length; i++)
        {
            listeners[i].enabled = false;
            SafeDestroy(listeners[i]);
        }
    }

    private static void SetAssetTint(Transform presentation, Color? tint)
    {
        Renderer[] renderers = presentation.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (tint.HasValue) SetRendererColor(renderers[i], tint.Value);
            else renderers[i].SetPropertyBlock(null);
        }
    }

    private static void SafeDestroy(Object target)
    {
        if (target == null) return;
#if UNITY_EDITOR
        if (!Application.isPlaying) Object.DestroyImmediate(target);
        else
#endif
            Object.Destroy(target);
    }

    private static Material SharedMaterial
    {
        get
        {
            if (_sharedMaterial != null) return _sharedMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _sharedMaterial = new Material(shader)
            {
                name = "CodeFarm Shared Plant Material",
                hideFlags = HideFlags.HideAndDontSave,
            };
            return _sharedMaterial;
        }
    }

    private static void SetRendererColor(Renderer renderer, Color color)
    {
        if (renderer == null) return;
        if (_colorBlock == null) _colorBlock = new MaterialPropertyBlock();
        _colorBlock.Clear();
        _colorBlock.SetColor(BaseColorId, color);
        _colorBlock.SetColor(ColorId, color);
        renderer.SetPropertyBlock(_colorBlock);
    }

    #endregion
}
